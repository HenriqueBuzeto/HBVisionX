using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using OticaSaas.Api.Common;
using OticaSaas.Api.Constants;
using OticaSaas.Api.Security;
using OticaSaas.Api.WhatsApp;
using OticaSaas.Api.AI;
using OticaSaas.Api.Options;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Api.Services;
using OticaSaas.Infrastructure.Persistence.Repositories;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules._Shared;
using OticaSaas.Application.Modules.CustomerTags.Handlers;
using OticaSaas.Application.Modules.CustomerTags.Validators;
using OticaSaas.Application.Modules.CustomerTags.Commands;
using OticaSaas.Application.Modules.CustomerTags.Queries;
using OticaSaas.Application.Modules.CustomerTags.DTOs;
using FluentValidation;
using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Options;
using Npgsql;
using OticaSaas.Api.Billing;
using OticaSaas.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole();
    builder.Logging.AddDebug();
}

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
dataSourceBuilder.EnableDynamicJson();
var dataSource = dataSourceBuilder.Build();
builder.Services.AddSingleton(dataSource);

builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Information);

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(
        dataSource,
        o =>
        {
            o.MigrationsHistoryTable("__ef_migrations_history");
            o.MigrationsAssembly("OticaSaas.Infrastructure");
        });
    options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));

    if (builder.Environment.IsDevelopment())
    {
        options.LogTo(Console.WriteLine, new[] { DbLoggerCategory.Database.Command.Name }, LogLevel.Information);
    }
});

builder.Services.AddSingleton<JwtTokenService>();

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<SignupRateLimiter>();
builder.Services.AddSingleton<CrmRateLimiter>();
builder.Services.AddSingleton<IWelcomeEmailSender, NoopWelcomeEmailSender>();

// Application Layer DI
builder.Services.AddScoped<ICurrentTenant, CurrentTenant>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ICommandDispatcher, CommandDispatcher>();
builder.Services.AddScoped<IQueryDispatcher, QueryDispatcher>();
builder.Services.AddScoped<CustomerTagRepository>();

// FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<CreateCustomerTagValidator>(ServiceLifetime.Scoped);

// CustomerTags Handlers
builder.Services.AddScoped<ICommandHandler<CreateCustomerTagCommand, Result<Guid>>, CreateCustomerTagCommandHandler>();
builder.Services.AddScoped<ICommandHandler<UpdateCustomerTagCommand, Result>, UpdateCustomerTagCommandHandler>();
builder.Services.AddScoped<ICommandHandler<DeleteCustomerTagCommand, Result>, DeleteCustomerTagCommandHandler>();
builder.Services.AddScoped<IQueryHandler<GetCustomerTagByIdQuery, Result<CustomerTagDto>>, GetCustomerTagByIdQueryHandler>();
builder.Services.AddScoped<IQueryHandler<ListCustomerTagsQuery, Result<PagedResult<CustomerTagDto>>>, ListCustomerTagsQueryHandler>();

builder.Services.AddHttpContextAccessor();
// LEGACY_RBAC - Desativado em 26/05/2026
// builder.Services.AddScoped<PermissionEvaluator>();
builder.Services.AddScoped<BranchScopeResolver>();
// LEGACY_RBAC - Desativado em 26/05/2026
// builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
// builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
// builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, PermissionAuthorizationResultHandler>();
builder.Services.AddScoped<AuditWriter>();
// LEGACY_RBAC - Mantido para compatibilidade (não quebrar build)
builder.Services.AddScoped<IPermissionService, PermissionService>();

builder.Services.Configure<OticaSaas.Api.Fiscal.FiscalProviderOptions>(
    builder.Configuration.GetSection(OticaSaas.Api.Fiscal.FiscalProviderOptions.SectionName));

builder.Services.Configure<PaymentProviderOptions>(
    builder.Configuration.GetSection(PaymentProviderOptions.SectionName));

builder.Services.AddHttpClient("fiscal.focus", http =>
{
    http.Timeout = TimeSpan.FromSeconds(HttpConstants.DefaultTimeoutSeconds);
});

builder.Services.AddHttpClient("payments.asaas", http =>
{
    http.Timeout = TimeSpan.FromSeconds(HttpConstants.DefaultTimeoutSeconds);
});

// WhatsApp providers
builder.Services.Configure<WhatsAppProviderOptions>(
    builder.Configuration.GetSection("WhatsApp"));

builder.Services.AddHttpClient("whatsapp.meta", http =>
{
    http.Timeout = TimeSpan.FromSeconds(HttpConstants.DefaultTimeoutSeconds);
});
builder.Services.AddHttpClient("whatsapp.zapi", http =>
{
    http.Timeout = TimeSpan.FromSeconds(HttpConstants.DefaultTimeoutSeconds);
});
builder.Services.AddHttpClient("whatsapp.evolution", http =>
{
    http.Timeout = TimeSpan.FromSeconds(HttpConstants.DefaultTimeoutSeconds);
});

// AI Service integration
builder.Services.Configure<AiServiceOptions>(
    builder.Configuration.GetSection("AI"));

builder.Services.AddHttpClient("ai.service", http =>
{
    http.Timeout = TimeSpan.FromSeconds(HttpConstants.DefaultTimeoutSeconds);
});
builder.Services.AddScoped<IAiCrmClient, AiCrmClient>();

builder.Services.AddScoped<WhatsAppProviderResolver>();
builder.Services.Configure<WhatsAppProviderOptions>(builder.Configuration.GetSection(WhatsAppProviderOptions.SectionName));
builder.Services.AddScoped<MetaProvider>();
builder.Services.AddScoped<ZApiProvider>();
builder.Services.AddScoped<EvolutionProvider>(sp => new EvolutionProvider(
    sp.GetRequiredService<IHttpClientFactory>().CreateClient(),
    builder.Configuration["WhatsApp:Evolution:ApiKey"] ?? string.Empty,
    builder.Configuration["WhatsApp:Evolution:InstanceId"] ?? string.Empty
));

builder.Services.AddScoped<OticaSaas.Api.Fiscal.FiscalProviderResolver>();
builder.Services.AddScoped<PaymentProviderResolver>();
builder.Services.Configure<FiscalJobsOptions>(builder.Configuration.GetSection(FiscalJobsOptions.SectionName));

// Registrar FiscalJobWorker apenas se habilitado
var fiscalJobsOptions = builder.Configuration.GetSection(FiscalJobsOptions.SectionName).Get<FiscalJobsOptions>();
if (fiscalJobsOptions?.Enabled != false)
{
    builder.Services.AddHostedService<OticaSaas.Api.Services.FiscalJobWorker>();
}

// builder.Services.AddHostedService<OticaSaas.Api.Services.BillingJobWorker>();
// builder.Services.AddHostedService<OticaSaas.Api.Services.CrmAutomationWorker>();
builder.Services.AddScoped<OticaSaas.Api.Fiscal.FiscalPreflightValidator>();
builder.Services.AddScoped<OticaSaas.Api.Fiscal.FiscalNumberingService>();
builder.Services.AddScoped<OticaSaas.Api.Fiscal.FocusNFeGateway>();
builder.Services.AddScoped<OticaSaas.Api.Fiscal.FiscalFileEnsurer>();

builder.Services.AddScoped<OticaSaas.Api.Services.SaleDraftService>();
builder.Services.AddScoped<OticaSaas.Api.Services.SalePaymentService>();
builder.Services.AddScoped<OticaSaas.Api.Services.SaleCancellationService>();
builder.Services.AddScoped<OticaSaas.Api.Services.SaleCompletionService>();
builder.Services.AddScoped<OticaSaas.Api.Services.SaleService>();
builder.Services.AddScoped<OticaSaas.Api.Services.AuditLogService>();
builder.Services.AddScoped<OticaSaas.Api.Services.CommissionService>();
builder.Services.AddScoped<OticaSaas.Api.Services.CrmService>();
builder.Services.AddScoped<OticaSaas.Api.Services.TenantFeatureService>();
builder.Services.AddScoped<OticaSaas.Api.Services.CustomerConsentService>();
builder.Services.AddScoped<OticaSaas.Api.Services.SilenceWindowService>();
builder.Services.AddScoped<OticaSaas.Api.Services.TemplateValidationService>();
builder.Services.AddScoped<OticaSaas.Api.Services.CrmAuditLogService>();
builder.Services.AddScoped<OticaSaas.Api.Services.CustomerScoringService>();
builder.Services.AddScoped<OticaSaas.Api.Services.CrmAiInsightsService>();
builder.Services.AddScoped<OticaSaas.Api.Services.CrmSupervisorAgentService>();
builder.Services.AddScoped<OticaSaas.Api.Services.NextBestActionService>();
builder.Services.AddScoped<OticaSaas.Api.Services.WhatsAppWebhookService>();
builder.Services.AddScoped<OticaSaas.Api.Services.CampaignService>();
builder.Services.AddScoped<OticaSaas.Api.Services.CrmRoiService>();
builder.Services.AddScoped<OticaSaas.Api.Services.PlaybookService>();
builder.Services.AddSingleton<OticaSaas.Api.Services.WhatsApp.IWhatsAppProvider, OticaSaas.Api.Services.WhatsApp.StubWhatsAppProvider>();
// builder.Services.AddHostedService<OticaSaas.Api.Services.CrmAutomationWorker>();
builder.Services.AddScoped<IDiscountResolverDbContext>(sp => sp.GetRequiredService<AppDbContext>());
builder.Services.AddScoped<OticaSaas.Api.Services.DiscountResolverService>();

builder.Services.Configure<DemoDataOptions>(builder.Configuration.GetSection(DemoDataOptions.SectionName));
builder.Services.AddScoped<DemoDataService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowNextJS", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var signingKey = builder.Configuration["Jwt:SigningKey"] ?? "";
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(HttpConstants.JwtClockSkewSeconds),
            RoleClaimType = "role"
        };
        options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                return Task.CompletedTask;
            },
            OnMessageReceived = context =>
            {
                return Task.CompletedTask;
            },
            OnChallenge = context =>
            {
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("TenantId", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Name = "X-Tenant-Id",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Description = "Tenant Id"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "TenantId"
                }
            },
            new string[] {}
        }
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("HttpTiming");
    app.Use(async (context, next) =>
    {
        var sw = Stopwatch.StartNew();
        try
        {
            await next();
        }
        finally
        {
            sw.Stop();
            logger.LogInformation(
                "[http] {Method} {Path} -> {StatusCode} in {ElapsedMs}ms traceId={TraceId}",
                context.Request.Method,
                context.Request.Path.Value ?? "",
                context.Response.StatusCode,
                sw.ElapsedMilliseconds,
                context.TraceIdentifier);
        }
    });
}

await using (var scope = app.Services.CreateAsyncScope())
{
    if (app.Environment.IsDevelopment())
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Migrations");
        try
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (await db.Database.CanConnectAsync())
            {
                logger.LogInformation("Aplicando migrations...");
                await db.Database.MigrateAsync();
            }
            else
            {
                logger.LogWarning("Banco indisponível para migrations (CanConnectAsync=false).");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Falha ao aplicar migrations automaticamente.");
        }
    }

    var options = scope.ServiceProvider.GetRequiredService<IOptions<DemoDataOptions>>().Value;
    if (options.Enabled)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoSeed");
        try
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (await db.Database.CanConnectAsync())
            {
                logger.LogInformation("Demo seed: conectando em {Database} ({DataSource})", db.Database.GetDbConnection().Database, db.Database.GetDbConnection().DataSource);
                // Migrations are applied earlier on development startup.

                await db.Database.ExecuteSqlRawAsync(@"
ALTER TABLE IF EXISTS public.sales
    ADD COLUMN IF NOT EXISTS cash_session_id uuid NULL;

ALTER TABLE IF EXISTS public.customer_agreement_links
    ADD COLUMN IF NOT EXISTS is_primary boolean NOT NULL DEFAULT false;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'fk_sales_cash_sessions_cash_session_id'
    ) THEN
        ALTER TABLE public.sales
            ADD CONSTRAINT fk_sales_cash_sessions_cash_session_id
            FOREIGN KEY (cash_session_id)
            REFERENCES public.cash_sessions(id)
            ON DELETE SET NULL;
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS ix_sales_cash_session_id
    ON public.sales (cash_session_id);

ALTER TABLE IF EXISTS public.sale_items
    ADD COLUMN IF NOT EXISTS discount_approved_by_user_id uuid NULL;

UPDATE public.sales
SET status = 'draft'
WHERE status = 'completed'
  AND cash_session_id IS NULL;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'ck_sales_completed_requires_cash_session'
    ) THEN
        ALTER TABLE public.sales
            ADD CONSTRAINT ck_sales_completed_requires_cash_session
            CHECK (status <> 'completed' OR cash_session_id IS NOT NULL);
    END IF;
END $$;
");

                await db.Database.ExecuteSqlRawAsync(@"
ALTER TABLE IF EXISTS public.customers
    ALTER COLUMN cpf TYPE varchar(14);

UPDATE public.customers
SET cpf = regexp_replace(cpf, '\\D', '', 'g')
WHERE cpf IS NOT NULL;

UPDATE public.customers
SET cpf = NULL
WHERE cpf IS NOT NULL
  AND cpf !~ '^\\d{{11}}$'
  AND cpf !~ '^\\d{{14}}$';

DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'ck_customers_cpf_11_digits'
    ) THEN
        ALTER TABLE public.customers
            DROP CONSTRAINT ck_customers_cpf_11_digits;
    END IF;

    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'ck_customers_cpf_cnpj_digits'
    ) THEN
        ALTER TABLE public.customers
            ADD CONSTRAINT ck_customers_cpf_cnpj_digits
            CHECK (cpf IS NULL OR cpf ~ '^\\d{{11}}$' OR cpf ~ '^\\d{{14}}$');
    END IF;
END $$;
");
                var demo = scope.ServiceProvider.GetRequiredService<DemoDataService>();
                var result = await demo.EnsureSeededAsync(CancellationToken.None);
                logger.LogInformation(
                    "Demo seed concluído. Tenant={TenantName} ({TenantId}). Criados: customers={Customers}, products={Products}, sales={Sales}",
                    result.TenantName,
                    result.TenantId,
                    result.Created.Customers,
                    result.Created.Products,
                    result.Created.Sales);
            }
            else
            {
                logger.LogWarning("Demo seed: não foi possível conectar ao banco (Database.CanConnectAsync=false). Seed não executado.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erro ao executar seed automático de demo.");
        }
    }
}

app.Use(async (context, next) =>
{
    Console.WriteLine($"[Request Logging] {context.Request.Method} {context.Request.Path} {context.Request.QueryString}");
    Console.WriteLine($"[Request Logging] Headers: {string.Join(", ", context.Request.Headers.Select(h => $"{h.Key}={h.Value}"))}");
    Console.WriteLine($"[Request Logging] Remote IP: {context.Connection.RemoteIpAddress}");
    await next();
});
app.UseCors("AllowNextJS");
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();
app.UseAuthentication();
// app.UseMiddleware<PermissionMiddleware>();
// app.UseMiddleware<SubscriptionEnforcementMiddleware>();
app.UseAuthorization();
app.MapControllers();

app.Run();
