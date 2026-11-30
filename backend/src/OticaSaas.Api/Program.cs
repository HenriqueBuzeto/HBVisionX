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

// Registrar suporte a encodings legados (Windows-1252 / ISO-8859-1) no runtime .NET
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole();
    builder.Logging.AddDebug();
}

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// SEGURANÇA ESTRITA MULTI-TENANT: Fail Fast em Produção se chaves de Fallback/Demo de Tenant forem configuradas
if (builder.Environment.IsProduction())
{
    var invalidKeys = new[] { "DefaultTenantId", "FallbackTenantId", "DemoTenantId", "ForceTenantId" };
    foreach (var key in invalidKeys)
    {
        if (!string.IsNullOrEmpty(builder.Configuration[key]) || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
        {
            throw new InvalidOperationException($"CRITICAL SECURITY VIOLATION: Configuração '{key}' detectada no ambiente de Produção. Nenhum Tenant fallback/default é permitido.");
        }
    }
}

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
builder.Services.AddScoped<StaffMfaService>();

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<SignupRateLimiter>();
builder.Services.AddSingleton<CrmRateLimiter>();
builder.Services.AddSingleton<IWelcomeEmailSender, NoopWelcomeEmailSender>();

// Application Layer DI
builder.Services.AddScoped<ICurrentTenant, CurrentTenant>();
builder.Services.AddScoped<OticaSaas.Domain.Common.ICurrentTenantContext>(sp => sp.GetRequiredService<ICurrentTenant>());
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
builder.Services.AddScoped<IPermissionEngine, PermissionEngine>();
builder.Services.AddScoped<BranchScopeResolver>();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, EnterprisePermissionAuthorizationHandler>();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationMiddlewareResultHandler, PermissionAuthorizationResultHandler>();
builder.Services.AddScoped<AuditWriter>();
builder.Services.AddScoped<IManagementCeilingGuard, ManagementCeilingGuard>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<OticaSaas.Api.Security.Scopes.IBranchAccessService, OticaSaas.Api.Security.Scopes.BranchAccessService>();
builder.Services.AddScoped<OticaSaas.Api.Security.Scopes.SalesScopeResolver>();
builder.Services.AddScoped<OticaSaas.Api.Security.Scopes.CustomerScopeResolver>();
builder.Services.AddScoped<OticaSaas.Api.Security.Scopes.StockScopeResolver>();
builder.Services.AddScoped<OticaSaas.Api.Security.Scopes.FinancialScopeResolver>();
builder.Services.AddScoped<OticaSaas.Api.Security.Scopes.WorkOrderScopeResolver>();
builder.Services.AddScoped<OticaSaas.Api.Security.Policies.IPolicyEngine, OticaSaas.Api.Security.Policies.PolicyEngine>();


// Registrando o MediatR
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(OticaSaas.Application.Features.Stock.Commands.Adjustments.CreateStockAdjustmentCommand).Assembly));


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
builder.Services.AddScoped<OticaSaas.Infrastructure.Persistence.Repositories.SalesRepository>();
builder.Services.AddScoped<OticaSaas.Application.Modules.Sales.Services.ISaleCompletionService, OticaSaas.Api.Services.SaleCompletionService>();
builder.Services.AddScoped<OticaSaas.Api.Services.SaleService>();
builder.Services.AddScoped<OticaSaas.Api.Services.SalesMaintenanceService>();
builder.Services.AddScoped<OticaSaas.Api.Services.AuditLogService>();
builder.Services.AddScoped<OticaSaas.Api.Services.CommissionService>();
builder.Services.AddScoped<OticaSaas.Api.Services.CrmService>();
builder.Services.AddScoped<OticaSaas.Application.Services.CustomerConsentService>();

// Quotes
builder.Services.AddScoped<OticaSaas.Domain.Services.IQuoteStatusEvaluator, OticaSaas.Domain.Services.QuoteStatusEvaluator>();
builder.Services.AddScoped<OticaSaas.Domain.Services.QuoteMathCalculator>();

// OS Phase 4
builder.Services.AddScoped<OticaSaas.Domain.Services.OS.IOpticalServiceOrderTransitionPolicy, OticaSaas.Domain.Services.OS.OpticalServiceOrderTransitionPolicy>();
builder.Services.AddScoped<OticaSaas.Domain.Services.OS.IOpticalServiceOrderNumberGenerator, OticaSaas.Infrastructure.Services.OS.OpticalServiceOrderNumberGenerator>();
builder.Services.AddScoped<OticaSaas.Application.OS.UseCases.IOpticalServiceOrderUseCases, OticaSaas.Application.OS.UseCases.OpticalServiceOrderUseCases>();

// Inventory & Purchases
builder.Services.AddScoped<OticaSaas.Application.Services.Inventory.IStockMovementService, OticaSaas.Application.Services.Inventory.StockMovementService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Inventory.IInventoryQueryService, OticaSaas.Application.Services.Inventory.InventoryQueryService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Inventory.StockIntegrityChecker>();
builder.Services.AddScoped<OticaSaas.Application.Services.Purchases.IPurchaseReceiptPostingService, OticaSaas.Application.Services.Purchases.PurchaseReceiptPostingService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Purchases.IPurchaseReceiptReversalService, OticaSaas.Application.Services.Purchases.PurchaseReceiptReversalService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Purchases.IPurchaseReceiptNumberGenerator, OticaSaas.Application.Services.Purchases.PurchaseReceiptNumberGenerator>();
builder.Services.AddScoped<OticaSaas.Application.Services.Purchases.IPurchaseReceiptToleranceService, OticaSaas.Application.Services.Purchases.PurchaseReceiptToleranceService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Purchases.IPurchaseReceiptManualApprovalService, OticaSaas.Application.Services.Purchases.PurchaseReceiptManualApprovalService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Purchases.IPurchaseReceiptScannerService, OticaSaas.Application.Services.Purchases.PurchaseReceiptScannerService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Purchases.IPurchaseReconciliationService, OticaSaas.Application.Services.Purchases.PurchaseReconciliationService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Purchases.IPurchaseReconciliationDivergenceEngine, OticaSaas.Application.Services.Purchases.PurchaseReconciliationDivergenceEngine>();
builder.Services.AddScoped<OticaSaas.Application.Services.Purchases.IPurchaseCostApportionmentEngine, OticaSaas.Application.Services.Purchases.PurchaseCostApportionmentEngine>();
builder.Services.AddScoped<OticaSaas.Api.Services.TenantFeatureService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Financial.CashFlowConsolidatedService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Financial.ExecutiveFinancialDashboardService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Financial.AccrualDreService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Financial.DreStatementService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Reconciliation.BankReconciliationService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Reconciliation.AcquirerReconciliationService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Reports.FinancialReportingHubService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Reports.ScheduledReportDistributionService>();
builder.Services.AddScoped<OticaSaas.Application.Services.FinancialPeriod.IFinancialPeriodLockGuard, OticaSaas.Application.Services.FinancialPeriod.FinancialPeriodLockGuard>();
builder.Services.AddScoped<OticaSaas.Application.Services.FinancialPeriod.FinancialPeriodCloseService>();
builder.Services.AddScoped<OticaSaas.Application.Services.FinancialApproval.Executors.IFinancialApprovalOperationExecutor, OticaSaas.Application.Services.FinancialApproval.Executors.ReopenFinancialPeriodApprovalExecutor>();
builder.Services.AddScoped<OticaSaas.Application.Services.FinancialApproval.Executors.IFinancialApprovalOperationExecutor, OticaSaas.Application.Services.FinancialApproval.Executors.RefundReceivableApprovalExecutor>();
builder.Services.AddScoped<OticaSaas.Application.Services.FinancialApproval.Executors.IFinancialApprovalOperationExecutor, OticaSaas.Application.Services.Budget.ActivateBudgetRevisionApprovalExecutor>();
builder.Services.AddScoped<OticaSaas.Application.Services.Budget.IBudgetActualSourceResolver, OticaSaas.Application.Services.Budget.BudgetActualSourceResolver>();
builder.Services.AddScoped<OticaSaas.Application.Services.Budget.FinancialBudgetEngineService>();
builder.Services.AddScoped<OticaSaas.Application.Services.Forecast.IForecastBaselineProvider, OticaSaas.Application.Services.Forecast.ForecastBaselineProvider>();
builder.Services.AddScoped<OticaSaas.Application.Services.Forecast.FinancialForecastEngineService>();
builder.Services.AddScoped<OticaSaas.Application.Services.FinancialApproval.FinancialApprovalEngineService>();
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
builder.Services.AddScoped<IDiscountResolverDbContext>(sp => sp.GetRequiredService<OticaSaas.Infrastructure.Persistence.AppDbContext>());
builder.Services.AddScoped<OticaSaas.Api.Services.DiscountResolverService>();
builder.Services.AddScoped<DemoDataService>();

// Added missing services for API startup
builder.Services.AddScoped<OticaSaas.Application.Common.Interfaces.ICurrentUserService, OticaSaas.Api.Services.CurrentUserService>();
builder.Services.AddScoped<OticaSaas.Application.Common.Interfaces.ISalesOrderNumberGenerator, OticaSaas.Application.Services.SalesOrders.SalesOrderNumberGenerator>();
builder.Services.AddScoped<OticaSaas.Application.Common.Interfaces.IFinancialReceivableNumberGenerator, OticaSaas.Application.Services.FinancialReceivableNumberGenerator>();
builder.Services.AddScoped<OticaSaas.Application.Services.Returns.IReturnNumberGenerator, OticaSaas.Application.Services.Returns.ReturnNumberGenerator>();
builder.Services.AddScoped<OticaSaas.Application.Common.Interfaces.IDateTime, OticaSaas.Api.Services.MachineDateTime>();

builder.Services.Configure<DemoDataOptions>(builder.Configuration.GetSection(DemoDataOptions.SectionName));
builder.Services.AddScoped<DemoDataService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowNextJS", policy =>
    {
        var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() 
            ?? new[] { "http://localhost:3000" };

        policy.WithOrigins(configuredOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var signingKey = builder.Configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(signingKey) || 
            ((builder.Environment.IsProduction() || builder.Environment.IsStaging()) && signingKey.Contains("PLEASE_CHANGE_ME")))
        {
            if (builder.Environment.IsProduction() || builder.Environment.IsStaging())
            {
                throw new InvalidOperationException("CRITICAL SECURITY VIOLATION: Chave de assinatura JWT (Jwt:SigningKey) não configurada ou usando valor de desenvolvimento inseguro em Staging/Produção.");
            }
            signingKey ??= "PLEASE_CHANGE_ME_DEV_SIGNING_KEY_32CHARS_MIN";
        }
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
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                if (principal == null) { context.Fail("Missing identity."); return; }
                // Customer and platform administrator identities use their own authorization boundaries.
                if (principal.HasClaim("admin","true") || principal.HasClaim("role","customer") ||
                    principal.HasClaim(System.Security.Claims.ClaimTypes.Role,"customer")) return;
                if (!Guid.TryParse(principal.FindFirst("tenant_id")?.Value,out var tenantId))
                { context.Fail("Missing tenant."); return; }
                var subject = principal.FindFirst("sub")?.Value ?? principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (!Guid.TryParse(subject,out var userId)) { context.Fail("Missing subject."); return; }
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u=>u.Id==userId && u.TenantId==tenantId && u.DeletedAt==null,context.HttpContext.RequestAborted);
                if (user == null || user.IsLocked || user.Status != "active" ||
                    (user.MfaEnabled && !principal.HasClaim("mfa_verified","true"))) context.Fail("Invalid staff session.");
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

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });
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
    if (app.Environment.IsDevelopment() && app.Configuration["SkipMigrations"] != "true")
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Migrations");
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (await db.Database.CanConnectAsync())
            {
                logger.LogInformation("Limpando histórico corrompido...");
                await db.Database.ExecuteSqlRawAsync(@"
                    DO $$
                    BEGIN
                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = '__ef_migrations_history') THEN
                            IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'stock_balances' AND column_name = 'physical_qty') THEN
                            DELETE FROM __ef_migrations_history WHERE ""MigrationId"" >= '20260810181928_AddStockMovementDeltas';
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'stock_reservations') THEN
                            INSERT INTO __ef_migrations_history (""MigrationId"", ""ProductVersion"")
                            VALUES ('20260811144150_FixCpfConstraint', '8.0.0') ON CONFLICT DO NOTHING;
                            
                            INSERT INTO __ef_migrations_history (""MigrationId"", ""ProductVersion"")
                            VALUES ('20260811193719_AddStockSprint2Entities', '8.0.0') ON CONFLICT DO NOTHING;
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'stock_inventories') THEN
                            INSERT INTO __ef_migrations_history (""MigrationId"", ""ProductVersion"")
                            VALUES ('20260812193208_AddLedgerSequence', '8.0.0') ON CONFLICT DO NOTHING;
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'user_branch_accesses') THEN
                            INSERT INTO __ef_migrations_history (""MigrationId"", ""ProductVersion"")
                            VALUES ('20260922134939_AddUserBranchAccessesTable', '8.0.0') ON CONFLICT DO NOTHING;
                        END IF;
                        END IF;
                    END $$;
                ");
                var appliedMigrations = (await db.Database.GetAppliedMigrationsAsync()).ToList();
                var pendingMigrations = (await db.Database.GetPendingMigrationsAsync()).ToList();
                logger.LogInformation("Migrations aplicadas ({Count}): {Migrations}", appliedMigrations.Count, string.Join(", ", appliedMigrations));
                logger.LogInformation("Migrations pendentes ({Count}): {Migrations}", pendingMigrations.Count, string.Join(", ", pendingMigrations));

                if (pendingMigrations.Any())
                {
                    logger.LogInformation("Aplicando {Count} migrations pendentes...", pendingMigrations.Count);
                    await db.Database.MigrateAsync();
                    logger.LogInformation("Migrations aplicadas com sucesso.");
                }
                else
                {
                    logger.LogInformation("Nenhuma migration pendente.");
                }
                try
                {
                    await db.Database.ExecuteSqlRawAsync(@"
                        ALTER TABLE products ADD COLUMN IF NOT EXISTS origin_system text NULL;
                        ALTER TABLE products ADD COLUMN IF NOT EXISTS origin_id text NULL;
                        ALTER TABLE products ADD COLUMN IF NOT EXISTS product_type text NULL;
                        ALTER TABLE products ADD COLUMN IF NOT EXISTS model_id uuid NULL;
                        ALTER TABLE products ADD COLUMN IF NOT EXISTS brand_id uuid NULL;
                        ALTER TABLE products ADD COLUMN IF NOT EXISTS collection_id uuid NULL;
                        ALTER TABLE products ADD COLUMN IF NOT EXISTS category_id uuid NULL;
                        CREATE INDEX IF NOT EXISTS ix_products_model_id ON products (model_id);

                        -- Master Data / Catálogo Avançado (Garante existência de product_models e entidades relacionadas)
                        CREATE TABLE IF NOT EXISTS product_models (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            brand_id uuid NOT NULL,
                            name text NOT NULL,
                            code text NOT NULL,
                            normalized_code text NOT NULL DEFAULT '',
                            description text NULL,
                            is_active boolean NOT NULL DEFAULT true,
                            version integer NOT NULL DEFAULT 1,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            updated_at timestamptz NOT NULL DEFAULT now(),
                            updated_by uuid NULL,
                            deleted_at timestamptz NULL
                        );
                        CREATE INDEX IF NOT EXISTS ix_product_models_tenant_brand ON product_models (tenant_id, brand_id);

                        CREATE TABLE IF NOT EXISTS frame_materials (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            name text NOT NULL,
                            normalized_name text NOT NULL DEFAULT '',
                            code text NULL,
                            is_active boolean NOT NULL DEFAULT true,
                            version integer NOT NULL DEFAULT 1,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            updated_at timestamptz NOT NULL DEFAULT now(),
                            updated_by uuid NULL,
                            deleted_at timestamptz NULL
                        );

                        CREATE TABLE IF NOT EXISTS catalog_colors (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            name text NOT NULL,
                            normalized_name text NOT NULL DEFAULT '',
                            hex_code text NULL,
                            is_active boolean NOT NULL DEFAULT true,
                            version integer NOT NULL DEFAULT 1,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            updated_at timestamptz NOT NULL DEFAULT now(),
                            updated_by uuid NULL,
                            deleted_at timestamptz NULL
                        );

                        CREATE TABLE IF NOT EXISTS frame_shapes (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            name text NOT NULL,
                            normalized_name text NOT NULL DEFAULT '',
                            code text NULL,
                            is_active boolean NOT NULL DEFAULT true,
                            version integer NOT NULL DEFAULT 1,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            updated_at timestamptz NOT NULL DEFAULT now(),
                            updated_by uuid NULL,
                            deleted_at timestamptz NULL
                        );

                        CREATE TABLE IF NOT EXISTS catalog_genders (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            name text NOT NULL,
                            code text NOT NULL,
                            is_active boolean NOT NULL DEFAULT true,
                            version integer NOT NULL DEFAULT 1,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            updated_at timestamptz NOT NULL DEFAULT now(),
                            updated_by uuid NULL,
                            deleted_at timestamptz NULL
                        );

                        CREATE TABLE IF NOT EXISTS frame_mount_types (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            name text NOT NULL,
                            normalized_name text NOT NULL DEFAULT '',
                            code text NULL,
                            is_active boolean NOT NULL DEFAULT true,
                            version integer NOT NULL DEFAULT 1,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            updated_at timestamptz NOT NULL DEFAULT now(),
                            updated_by uuid NULL,
                            deleted_at timestamptz NULL
                        );

                        CREATE TABLE IF NOT EXISTS frame_material_assignments (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            frame_id uuid NOT NULL,
                            material_id uuid NOT NULL,
                            is_main boolean NOT NULL DEFAULT true
                        );

                        CREATE TABLE IF NOT EXISTS lens_manufacturers (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            name text NOT NULL,
                            normalized_name text NOT NULL DEFAULT '',
                            code text NULL,
                            is_active boolean NOT NULL DEFAULT true,
                            version integer NOT NULL DEFAULT 1,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            updated_at timestamptz NOT NULL DEFAULT now(),
                            updated_by uuid NULL,
                            deleted_at timestamptz NULL
                        );

                        CREATE TABLE IF NOT EXISTS lens_lines (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            manufacturer_id uuid NOT NULL,
                            name text NOT NULL,
                            normalized_name text NOT NULL DEFAULT '',
                            code text NULL,
                            is_active boolean NOT NULL DEFAULT true,
                            version integer NOT NULL DEFAULT 1,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            updated_at timestamptz NOT NULL DEFAULT now(),
                            updated_by uuid NULL,
                            deleted_at timestamptz NULL
                        );

                        CREATE TABLE IF NOT EXISTS lens_designs (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            name text NOT NULL,
                            normalized_name text NOT NULL DEFAULT '',
                            code text NULL,
                            is_active boolean NOT NULL DEFAULT true,
                            version integer NOT NULL DEFAULT 1,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            updated_at timestamptz NOT NULL DEFAULT now(),
                            updated_by uuid NULL,
                            deleted_at timestamptz NULL
                        );

                        CREATE TABLE IF NOT EXISTS lens_materials (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            name text NOT NULL,
                            normalized_name text NOT NULL DEFAULT '',
                            default_index numeric(5,3) NULL,
                            abbe_value numeric(5,2) NULL,
                            is_active boolean NOT NULL DEFAULT true,
                            version integer NOT NULL DEFAULT 1,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            updated_at timestamptz NOT NULL DEFAULT now(),
                            updated_by uuid NULL,
                            deleted_at timestamptz NULL
                        );

                        CREATE TABLE IF NOT EXISTS lens_refractive_indexes (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            value numeric(5,3) NOT NULL,
                            label text NOT NULL,
                            sort_order integer NOT NULL DEFAULT 0,
                            is_active boolean NOT NULL DEFAULT true,
                            version integer NOT NULL DEFAULT 1,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            updated_at timestamptz NOT NULL DEFAULT now(),
                            updated_by uuid NULL,
                            deleted_at timestamptz NULL
                        );

                        CREATE TABLE IF NOT EXISTS lens_treatments (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            name text NOT NULL,
                            normalized_name text NOT NULL DEFAULT '',
                            category text NOT NULL DEFAULT 'ANTI_REFLECTIVE',
                            is_active boolean NOT NULL DEFAULT true,
                            version integer NOT NULL DEFAULT 1,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            updated_at timestamptz NOT NULL DEFAULT now(),
                            updated_by uuid NULL,
                            deleted_at timestamptz NULL
                        );

                        CREATE TABLE IF NOT EXISTS lens_treatment_assignments (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL,
                            lens_id uuid NOT NULL,
                            treatment_id uuid NOT NULL
                        );

                        ALTER TABLE sales ADD COLUMN IF NOT EXISTS customer_optical_prescription_id uuid NULL;
                        ALTER TABLE sales ADD COLUMN IF NOT EXISTS optical_data_status text NULL;
                        ALTER TABLE sales ADD COLUMN IF NOT EXISTS optical_service_required boolean NOT NULL DEFAULT false;

                        ALTER TABLE migration_jobs ADD COLUMN IF NOT EXISTS mode text NOT NULL DEFAULT 'APPEND_OR_MERGE';
                        ALTER TABLE migration_jobs ADD COLUMN IF NOT EXISTS source_file_name text NULL;
                        ALTER TABLE migration_jobs ADD COLUMN IF NOT EXISTS source_file_hash text NULL;
                        ALTER TABLE migration_jobs ADD COLUMN IF NOT EXISTS parser_version text NOT NULL DEFAULT 'v2.0.0';
                        ALTER TABLE migration_jobs ADD COLUMN IF NOT EXISTS migration_version text NOT NULL DEFAULT '2026.09.10';

                        CREATE TABLE IF NOT EXISTS data_migration_entity_maps (
                            id uuid PRIMARY KEY,
                            tenant_id uuid NOT NULL,
                            migration_job_id uuid NOT NULL,
                            source_system text NOT NULL,
                            source_table text NOT NULL,
                            source_id text NOT NULL,
                            source_hash text NULL,
                            target_entity_type text NOT NULL,
                            target_entity_id uuid NOT NULL,
                            imported_at timestamptz NOT NULL,
                            last_reimported_at timestamptz NULL,
                            legacy_raw_tax_id text NULL,
                            tax_id_validation_result text NULL,
                            is_created_by_migration boolean NOT NULL DEFAULT true
                        );
                        ALTER TABLE financial_receivables DROP CONSTRAINT IF EXISTS ck_financial_receivables_status;
                        ALTER TABLE financial_receivables ADD CONSTRAINT ck_financial_receivables_status CHECK (""status"" IN ('open', 'OPEN', 'partially_paid', 'PARTIALLY_PAID', 'paid', 'PAID', 'overdue', 'OVERDUE', 'canceled', 'CANCELED'));

                        ALTER TABLE financial_payables DROP CONSTRAINT IF EXISTS ck_financial_payables_status;
                        ALTER TABLE financial_payables ADD CONSTRAINT ck_financial_payables_status CHECK (""status"" IN ('open', 'OPEN', 'partially_paid', 'PARTIALLY_PAID', 'paid', 'PAID', 'overdue', 'OVERDUE', 'canceled', 'CANCELED'));

                        ALTER TABLE optical_work_orders ALTER COLUMN prescription_id DROP NOT NULL;

                        CREATE TABLE IF NOT EXISTS user_branch_accesses (
                            id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                            tenant_id uuid NOT NULL REFERENCES tenants(id) ON DELETE CASCADE,
                            user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                            branch_id uuid NOT NULL REFERENCES branches(id) ON DELETE CASCADE,
                            created_at timestamptz NOT NULL DEFAULT now(),
                            created_by uuid NULL,
                            CONSTRAINT uq_user_branch_access UNIQUE (tenant_id, user_id, branch_id)
                        );
                        CREATE INDEX IF NOT EXISTS ix_user_branch_accesses_tenant_user ON user_branch_accesses(tenant_id, user_id);

                        ALTER TABLE permissions DROP CONSTRAINT IF EXISTS ck_permissions_code_format;
                        ALTER TABLE permissions DROP CONSTRAINT IF EXISTS ck_permissions_permissions_code_format;
                        ALTER TABLE permissions ADD CONSTRAINT ck_permissions_code_format CHECK (""code"" ~ '^[a-z0-9_]+(\.[a-z0-9_]+)+$');
                    ");
                    logger.LogInformation("Schema guard executado com sucesso nas tabelas de produtos, vendas, contas a receber/pagar, ordens de serviço, acessos a filiais e motor de migração.");
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Aviso ao executar Schema Guard no banco de dados.");
                }

                try
                {
                    await PermissionCatalogSeed.SeedPermissionsAsync(db, logger, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Aviso ao executar PermissionCatalogSeed no banco de dados.");
                }
            }
            else
            {
                logger.LogWarning("Banco indisponível para migrations (CanConnectAsync=false).");
            }
    }

    var options = scope.ServiceProvider.GetRequiredService<IOptions<DemoDataOptions>>().Value;
    // SEED POLICY CANÔNICA:
    // 1. PRODUCTION: Demo seed é estritamente bloqueado (Hard Deny), mesmo se DemoData:Enabled = true.
    // 2. STAGING: Demo seed somente com OPT-IN explícito (ENABLE_DEMO_SEED=true ou DemoData:Enabled=true) e ambiente consciente.
    // 3. DEVELOPMENT: Permitido quando habilitado.
    if (app.Environment.IsProduction() && options.Enabled)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoSeed");
        logger.LogCritical("CRITICAL SECURITY VIOLATION: Tentativa de execução de Demo Seed em ambiente de PRODUÇÃO foi bloqueada (Hard Deny).");
    }
    else if (!app.Environment.IsProduction() && options.Enabled)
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
    ALTER COLUMN cpf TYPE text;

UPDATE public.customers
SET cpf = regexp_replace(cpf, '\\D', '', 'g')
WHERE cpf IS NOT NULL;

UPDATE public.customers
SET cpf = NULL
WHERE cpf IS NOT NULL
  AND cpf !~ '^\\d{{11}}$'
  AND cpf !~ '^\\d{{14}}$';

ALTER TABLE IF EXISTS public.customers
    ALTER COLUMN cpf TYPE varchar(14);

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

                // Executar Seed Canônico de Permissões
                await PermissionCatalogSeed.SeedPermissionsAsync(db, logger, CancellationToken.None);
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
app.UseMiddleware<TenantAccessValidationMiddleware>();
app.UseAuthorization();
app.MapControllers();

if (args.Contains("--migrate-stock-gate"))
{
    var applyArgIndex = Array.IndexOf(args, "--migrate-stock-gate") + 1;
    bool apply = applyArgIndex < args.Length && args[applyArgIndex] == "true";
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<OticaSaas.Application.Services.Inventory.StockMigrationGate>>();
    var gate = new OticaSaas.Application.Services.Inventory.StockMigrationGate(dbContext, logger);
    await gate.MigrateAsync(apply);
    return;
}
app.Run();
