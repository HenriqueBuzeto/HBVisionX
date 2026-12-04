using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Services;
using OticaSaas.Infrastructure.Persistence;

using OticaSaas.Application.Services.Admin;

namespace OticaSaas.Api.Controllers.AdminSaas;

[ApiController]
[Route("admin-saas/ceo")]
[InternalAdminAuthorize]
public sealed class AdminCeoControlPlaneController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly SupervisorApprovalService _supervisorService;

    public AdminCeoControlPlaneController(AppDbContext dbContext, SupervisorApprovalService supervisorService)
    {
        _dbContext = dbContext;
        _supervisorService = supervisorService;
    }

    /// <summary>
    /// Dashboard Executivo CEO com métricas 100% calculadas do banco de dados:
    /// MRR contratado, MRR ativo, receita recebida, valor em aberto, inadimplência e distribuição de planos.
    /// </summary>
    [HttpGet("dashboard-metrics")]
    [InternalAdminAuthorize("admin.dashboard.view")]
    public async Task<IActionResult> GetCeoMetrics(CancellationToken cancellationToken)
    {
        // 1. Assinaturas e MRR (com proteção resiliente de catálogo)
        List<BranchSubscription> branchSubscriptions;
        try
        {
            branchSubscriptions = await _dbContext.BranchSubscriptions
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == "42P01" || ex.SqlState == "42703")
        {
            // Se a tabela ou colunas ainda estiverem sendo normalizadas pelo guard, inicializa vazia
            branchSubscriptions = new List<BranchSubscription>();
        }

        var totalBranchLicenses = branchSubscriptions.Count;
        var activeBranchLicenses = branchSubscriptions.Count(s => s.Status == "active");
        var delinquentBranchLicenses = branchSubscriptions.Count(s => s.Status == "past_due" || s.Status == "overdue");

        var contractedMrr = branchSubscriptions.Sum(s => s.BaseMonthlyPrice);
        var activeMrr = branchSubscriptions.Where(s => s.Status == "active").Sum(s => s.FinalMonthlyPrice);
        var commercialDiscountsTotal = branchSubscriptions.Sum(s => s.BaseMonthlyPrice - s.FinalMonthlyPrice);

        var basicCount = branchSubscriptions.Count(s => s.PlanCode == CommercialPlanCatalog.PlanBasic);
        var proCount = branchSubscriptions.Count(s => s.PlanCode == CommercialPlanCatalog.PlanPro);

        // 2. Faturamento e Cobranças Reais
        var currentMonthPrefix = DateTime.UtcNow.ToString("yyyy-MM");
        List<SubscriptionInvoice> invoices;
        try
        {
            invoices = await _dbContext.SubscriptionInvoices
                .AsNoTracking()
                .ToListAsync(cancellationToken);
        }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == "42P01" || ex.SqlState == "42703")
        {
            invoices = new List<SubscriptionInvoice>();
        }

        var totalInvoiced = invoices.Sum(i => i.Amount);
        var totalReceived = invoices.Where(i => i.Status == "paid" && i.SettlementClassification != "full_complimentary").Sum(i => i.Amount);
        var totalComplimentaryBonuses = invoices.Where(i => i.SettlementClassification == "full_complimentary" || i.Provider == "internal_complimentary").Sum(i => i.BaseAmount);
        var complimentaryInvoicesCount = invoices.Count(i => i.SettlementClassification == "full_complimentary" || i.Provider == "internal_complimentary");
        var totalOpen = invoices.Where(i => i.Status == "open").Sum(i => i.Amount);
        var totalOverdue = invoices.Where(i => i.Status == "overdue" || (i.Status == "open" && i.DueDate < DateOnly.FromDateTime(DateTime.UtcNow))).Sum(i => i.Amount);

        // 3. Empresas e Redes
        var totalTenants = await _dbContext.Tenants.CountAsync(cancellationToken);
        var activeTenants = await _dbContext.Tenants.CountAsync(t => t.Status == "active", cancellationToken);
        var suspendedTenants = await _dbContext.Tenants.CountAsync(t => t.Status == "blocked" || t.Status == "suspended", cancellationToken);
        
        int customerGroupsCount = 0;
        try
        {
            customerGroupsCount = await _dbContext.PlatformCustomerGroups.CountAsync(cancellationToken);
        }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == "42P01")
        {
            customerGroupsCount = 0;
        }

        int legalEntitiesCount = 0;
        try
        {
            legalEntitiesCount = await _dbContext.PlatformLegalEntities.CountAsync(cancellationToken);
        }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == "42P01")
        {
            legalEntitiesCount = 0;
        }

        // 4. Liberações em Modo Confiança ativas
        int activeTrustReleases = 0;
        try
        {
            activeTrustReleases = await _dbContext.TrustReleases
                .CountAsync(t => t.Status == "active" && t.EndDate > DateTimeOffset.UtcNow, cancellationToken);
        }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == "42P01")
        {
            activeTrustReleases = 0;
        }

        // 5. Inadimplência percentual
        decimal delinquencyRate = totalInvoiced > 0 ? Math.Round((totalOverdue / totalInvoiced) * 100, 2) : 0m;

        return Ok(new
        {
            kpis = new
            {
                contractedMrr,
                activeMrr,
                totalReceived,
                totalComplimentaryBonuses,
                complimentaryInvoicesCount,
                totalOpen,
                totalOverdue,
                commercialDiscountsTotal,
                delinquencyRate,
                totalTenants,
                activeTenants,
                suspendedTenants,
                activeTrustReleases,
                totalBranchLicenses,
                activeBranchLicenses,
                delinquentBranchLicenses,
                basicCount,
                proCount,
                customerGroupsCount,
                legalEntitiesCount
            },
            catalog = new
            {
                basicPrice = CommercialPlanCatalog.GetBasePrice(CommercialPlanCatalog.PlanBasic),
                proPrice = CommercialPlanCatalog.GetBasePrice(CommercialPlanCatalog.PlanPro)
            }
        });
    }

    /// <summary>
    /// Consulta consolidada da Ficha 360° de uma Empresa / Rede.
    /// Retorna Dados Cadastrais, Matriz e Filiais, Assinaturas, Contratos, Faturas e Auditoria.
    /// </summary>
    [HttpGet("companies/{tenantId:guid}/360")]
    [InternalAdminAuthorize("admin.tenants.view")]
    public async Task<IActionResult> GetCompany360(Guid tenantId, CancellationToken cancellationToken)
    {
        var tenant = await _dbContext.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        if (tenant == null)
        {
            return NotFound(new { message = "Empresa não encontrada." });
        }

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId)
            .OrderBy(b => b.Code)
            .ToListAsync(cancellationToken);

        var subscriptions = await _dbContext.BranchSubscriptions
            .Include(s => s.LegalEntity)
            .Include(s => s.ScheduledChanges)
            .Where(s => s.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        // Auto-heal e Validador de Governança: garante que o Preço Base e descontos da assinatura reflitam o contrato
        bool subChanged = false;
        foreach (var sub in subscriptions)
        {
            var canonicalPrice = CommercialPlanCatalog.GetBasePrice(sub.PlanCode);
            if (sub.BaseMonthlyPrice != canonicalPrice)
            {
                sub.BaseMonthlyPrice = canonicalPrice;
                decimal mult = (100.00m - sub.DiscountPercentage) / 100.00m;
                sub.FinalMonthlyPrice = Math.Round(sub.BaseMonthlyPrice * mult, 2, MidpointRounding.AwayFromZero);
                sub.UpdatedAt = DateTimeOffset.UtcNow;
                subChanged = true;
            }

            // Se o desconto não tiver razão/cupom legítimo aprovado e gerou finalAmount = 0 indevidamente, zera desconto
            if (sub.DiscountPercentage >= 100.00m && string.IsNullOrWhiteSpace(sub.AppliedCouponCode) && !sub.CommercialDiscountApprovedBy.HasValue)
            {
                sub.DiscountPercentage = 0.00m;
                sub.FinalMonthlyPrice = sub.BaseMonthlyPrice;
                sub.UpdatedAt = DateTimeOffset.UtcNow;
                subChanged = true;
            }
        }
        if (subChanged)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var contracts = await _dbContext.SaasContracts
            .AsNoTracking()
            .Include(c => c.LegalEntity)
            .Where(c => c.TenantId == tenantId)
            .OrderByDescending(c => c.StartDate)
            .ToListAsync(cancellationToken);

        var invoices = await _dbContext.SubscriptionInvoices
            .Where(i => i.TenantId == tenantId)
            .OrderBy(i => i.DueDate)
            .Take(50)
            .ToListAsync(cancellationToken);

        var primarySub = subscriptions.FirstOrDefault();
        var primaryContract = contracts.FirstOrDefault();
        var validBillingDays = new[] { 1, 5, 10, 15, 20, 25 };
        var billingDay = primaryContract != null && validBillingDays.Contains(primaryContract.BillingDay)
            ? primaryContract.BillingDay
            : 10;

        var expectedBasePrice = primarySub != null ? CommercialPlanCatalog.GetBasePrice(primarySub.PlanCode) : 499.00m;

        // Validador estrito de sanidade do banco: qualquer fatura com valor base corrompido, dia fora de [1,5,10,15,20,25] ou divergente do plano do contrato é expurgada do banco
        var corruptedInvoices = invoices.Where(i => i.BaseAmount < 50.00m 
            || i.BaseAmount != expectedBasePrice 
            || !validBillingDays.Contains(i.DueDate.Day)
            || (i.Status == "paid" && i.Amount == 0.00m && primarySub != null && primarySub.DiscountPercentage < 100.00m)).ToList();

        if (corruptedInvoices.Count > 0)
        {
            _dbContext.SubscriptionInvoices.RemoveRange(corruptedInvoices);
            await _dbContext.SaveChangesAsync(cancellationToken);
            invoices = invoices.Except(corruptedInvoices).ToList();
        }

        // Se o cliente não tiver faturas persistidas, projeta e persiste o cronograma oficial de 6 mensalidades
        if (invoices.Count == 0 && subscriptions.Count > 0 && primarySub != null)
        {
            var basePrice = CommercialPlanCatalog.GetBasePrice(primarySub.PlanCode);
            var discountPct = primarySub.DiscountPercentage;
            var discountAmount = Math.Round(basePrice * (discountPct / 100.00m), 2, MidpointRounding.AwayFromZero);
            var finalAmount = Math.Max(0.00m, basePrice - discountAmount);

            // Próximo vencimento oficial respeitando o dia escolhido (1, 5, 10, 15, 20, 25) e mínimo de 30 dias de trial
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var baseDate = primarySub.NextBillingDate != default && validBillingDays.Contains(primarySub.NextBillingDate.Day)
                ? primarySub.NextBillingDate
                : DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30));

            // Garante que o dia de baseDate seja exatamente o billingDay oficial
            var targetYear = baseDate.Year;
            var targetMonth = baseDate.Month;
            if (billingDay < baseDate.Day)
            {
                targetMonth++;
                if (targetMonth > 12) { targetMonth = 1; targetYear++; }
            }
            var daysInTargetMonth = DateTime.DaysInMonth(targetYear, targetMonth);
            baseDate = new DateOnly(targetYear, targetMonth, Math.Min(billingDay, daysInTargetMonth));

            // Atualiza o NextBillingDate da assinatura se estiver descalibrado
            if (primarySub.NextBillingDate != baseDate)
            {
                primarySub.NextBillingDate = baseDate;
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            var generatedInvoices = new List<SubscriptionInvoice>();

            for (int monthIdx = 0; monthIdx < 6; monthIdx++)
            {
                var cycleDate = baseDate.AddMonths(monthIdx);
                var daysInMonth = DateTime.DaysInMonth(cycleDate.Year, cycleDate.Month);
                var actualDay = Math.Min(billingDay, daysInMonth);
                var dueDate = new DateOnly(cycleDate.Year, cycleDate.Month, actualDay);

                // Boleto fica disponível para download quando estiver chegando na data (até 15 dias antes)
                bool boletoAvailable = dueDate <= today.AddDays(15);
                var invNumber = $"FAT-{dueDate:yyyyMM}-{tenant.CnpjRoot ?? "000"}-{monthIdx + 1:D2}";

                var newInv = new SubscriptionInvoice
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    SubscriptionId = primarySub.Id,
                    BranchSubscriptionId = primarySub.Id,
                    BranchId = primarySub.BranchId,
                    LegalEntityId = primarySub.LegalEntityId,
                    InvoiceNumber = invNumber,
                    Competence = $"{dueDate:yyyy-MM}",
                    IssueDate = dueDate.AddDays(-10),
                    DueDate = dueDate,
                    BaseAmount = basePrice,
                    DiscountPercentage = discountPct,
                    DiscountAmount = discountAmount,
                    Amount = finalAmount,
                    FinalAmount = finalAmount,
                    Status = discountPct == 100.00m ? "paid" : "open",
                    PaidAt = discountPct == 100.00m ? DateTimeOffset.UtcNow : null,
                    Provider = discountPct == 100.00m ? "internal_complimentary" : "asaas",
                    SettlementClassification = discountPct == 100.00m ? "full_complimentary" : "standard_payment",
                    BoletoUrl = boletoAvailable && finalAmount > 0 ? $"/api/finance/invoices/{invNumber}/boleto" : null,
                    PaymentLinkUrl = boletoAvailable && finalAmount > 0 ? $"/api/finance/invoices/{invNumber}/checkout" : null,
                    PlanCodeSnapshot = primarySub.PlanCode,
                    LegalEntityCnpjSnapshot = primarySub.LegalEntity?.Cnpj ?? tenant.CnpjRoot,
                    LegalEntityRazaoSocialSnapshot = primarySub.LegalEntity?.RazaoSocial ?? tenant.Name,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };

                _dbContext.SubscriptionInvoices.Add(newInv);
                generatedInvoices.Add(newInv);
            }

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
                invoices = generatedInvoices;
            }
            catch
            {
                invoices = generatedInvoices;
            }
        }

        var auditLogs = await _dbContext.InternalAdminAuditLogs
            .AsNoTracking()
            .Where(a => a.TargetId == tenantId.ToString())
            .OrderByDescending(a => a.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        var activeTrustRelease = await _dbContext.TrustReleases
            .AsNoTracking()
            .Where(r => r.TenantId == tenantId && r.Status == "active")
            .OrderByDescending(r => r.EndDate)
            .FirstOrDefaultAsync(cancellationToken);

        var legalEntity = await _dbContext.PlatformLegalEntities
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.TenantId == tenantId, cancellationToken);

        // Busca o usuário responsável / administrador principal da empresa
        var responsibleUser = await _dbContext.Users
            .AsNoTracking()
            .Where(u => u.TenantId == tenantId && u.DeletedAt == null)
            .OrderByDescending(u => u.IsTenantDirector)
            .ThenBy(u => u.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var respName = $"{responsibleUser?.FirstName} {responsibleUser?.LastName}".Trim();
        if (string.IsNullOrWhiteSpace(respName)) respName = responsibleUser?.Name ?? primaryContract?.AcceptedByName ?? string.Empty;

        var respCpf = !string.IsNullOrWhiteSpace(responsibleUser?.Cpf) ? responsibleUser.Cpf : primaryContract?.AcceptedByCpf;
        var respPhone = !string.IsNullOrWhiteSpace(responsibleUser?.Phone) ? responsibleUser.Phone : legalEntity?.Telefone;
        var respEmail = !string.IsNullOrWhiteSpace(responsibleUser?.Email) ? responsibleUser.Email : tenant.BillingEmail;
        var respSecondaryEmail = responsibleUser?.SecondaryEmail ?? tenant.BillingEmail;

        // Próxima renovação sincronizada: dueDate da primeira fatura a vencer (ou menor dueDate disponível)
        var firstOpenInvoice = invoices.Where(i => i.Status == "open").OrderBy(i => i.DueDate).FirstOrDefault();
        var nextBillingDateOnly = firstOpenInvoice?.DueDate 
            ?? (subscriptions.Count > 0 ? subscriptions.Where(s => s.NextBillingDate != default).Select(s => s.NextBillingDate).DefaultIfEmpty().Min() : default);

        var nextBillingIso = nextBillingDateOnly != default 
            ? $"{nextBillingDateOnly:yyyy-MM-dd}" 
            : (tenant.NextBillingAt.HasValue ? $"{tenant.NextBillingAt.Value:yyyy-MM-dd}" : null);

        return Ok(new
        {
            company = new
            {
                tenant.Id,
                tenant.Name,
                RazaoSocial = legalEntity?.RazaoSocial ?? tenant.Name,
                NomeFantasia = legalEntity?.NomeFantasia ?? tenant.Name,
                Cnpj = legalEntity?.Cnpj ?? tenant.CnpjRoot ?? string.Empty,
                InscricaoEstadual = legalEntity?.InscricaoEstadual,
                Telefone = legalEntity?.Telefone ?? respPhone,
                tenant.Status,
                tenant.SubscriptionStatus,
                tenant.CnpjRoot,
                BillingEmail = tenant.BillingEmail ?? legalEntity?.EmailFinanceiro ?? respSecondaryEmail,
                tenant.DomainSlug,
                tenant.PlanCode,
                tenant.CreatedAt,
                NextBillingAt = nextBillingIso
            },
            responsible = new
            {
                Id = responsibleUser?.Id,
                Name = respName,
                FirstName = responsibleUser?.FirstName,
                LastName = responsibleUser?.LastName,
                Email = respEmail,
                SecondaryEmail = respSecondaryEmail,
                Phone = respPhone,
                Cpf = respCpf,
                JobTitle = responsibleUser?.JobTitle ?? "Responsável / Administrador"
            },
            branches = branches.Select(b => new
            {
                b.Id,
                b.Name,
                b.Code,
                b.Cnpj,
                IsActive = b.DeletedAt == null
            }),
            subscriptions = subscriptions.Select(s => new
            {
                s.Id,
                s.BranchId,
                s.PlanCode,
                s.Status,
                s.BaseMonthlyPrice,
                s.DiscountPercentage,
                s.FinalMonthlyPrice,
                s.NetworkStorePosition,
                s.NextBillingDate,
                LegalEntityCnpj = s.LegalEntity?.Cnpj,
                LegalEntityRazaoSocial = s.LegalEntity?.RazaoSocial,
                ScheduledChanges = s.ScheduledChanges.Select(sc => new
                {
                    sc.Id,
                    sc.FromPlanCode,
                    sc.ToPlanCode,
                    sc.EffectiveDate,
                    sc.Status
                })
            }),
            contracts = contracts.Select(c => new
            {
                c.Id,
                c.ContractNumber,
                c.Status,
                c.ApprovalStatus,
                c.ReviewedByName,
                c.ReviewedAt,
                c.Version,
                c.StartDate,
                c.EndDate,
                c.BillingDay,
                c.AcceptedAt,
                c.AcceptedByName,
                c.AcceptedByCpf,
                c.TermsHashSha256,
                ContractorCnpj = c.LegalEntity != null ? c.LegalEntity.Cnpj : string.Empty,
                ContractorRazaoSocial = c.LegalEntity != null ? c.LegalEntity.RazaoSocial : string.Empty
            }),
            invoices = invoices.Select(i => new
            {
                i.Id,
                i.InvoiceNumber,
                i.BranchId,
                i.BranchNameSnapshot,
                i.LegalEntityCnpjSnapshot,
                i.PlanCodeSnapshot,
                i.Competence,
                i.Amount,
                BaseAmount = i.BaseAmount,
                DiscountAmount = i.DiscountAmount,
                i.Status,
                i.DueDate,
                i.PaidAt,
                i.Provider,
                i.ProviderInvoiceId,
                i.PaymentLinkUrl,
                i.BoletoUrl,
                i.PixQrCode,
                i.PixCopyPaste
            }),
            activeTrustRelease = activeTrustRelease == null ? null : new
            {
                activeTrustRelease.Id,
                activeTrustRelease.Status,
                activeTrustRelease.Reason,
                ExpiresAt = activeTrustRelease.EndDate,
                GrantedAt = activeTrustRelease.StartDate
            },
            auditLogs = auditLogs.Select(a => new
            {
                a.Id,
                a.Action,
                a.Description,
                a.IpAddress,
                a.CreatedAt
            })
        });
    }

    /// <summary>
    /// Gestão de Contratos SaaS da plataforma: lista com vigência, versão, aceite e termos.
    /// </summary>
    [HttpGet("contracts")]
    [InternalAdminAuthorize("admin.tenants.view")]
    public async Task<IActionResult> ListContracts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 20;

        var query = _dbContext.SaasContracts
            .AsNoTracking()
            .Include(c => c.LegalEntity)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.ToLower();
            query = query.Where(c =>
                c.ContractNumber.ToLower().Contains(searchLower) ||
                (c.LegalEntity != null && (c.LegalEntity.RazaoSocial.ToLower().Contains(searchLower) || c.LegalEntity.Cnpj.Contains(search)))
            );
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(c => c.StartDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.Id,
                c.TenantId,
                c.ContractNumber,
                c.Status,
                c.ApprovalStatus,
                c.ReviewedAt,
                c.ReviewedByName,
                c.ReviewedByRole,
                c.ReviewNotes,
                c.Version,
                c.StartDate,
                c.EndDate,
                c.BillingDay,
                c.AcceptedAt,
                c.AcceptedByName,
                c.AcceptedByCpf,
                c.AcceptedByIp,
                c.TermsHashSha256,
                ContractorCnpj = c.LegalEntity != null ? c.LegalEntity.Cnpj : string.Empty,
                ContractorRazaoSocial = c.LegalEntity != null ? c.LegalEntity.RazaoSocial : string.Empty,
                ContractorNomeFantasia = c.LegalEntity != null ? c.LegalEntity.NomeFantasia : string.Empty
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            totalItems,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling((double)totalItems / pageSize)
        });
    }

    /// <summary>
    /// Consulta os termos integrais do Contrato para visualização/impressão com as assinaturas digitais.
    /// </summary>
    [HttpGet("contracts/{contractId:guid}/terms")]
    [InternalAdminAuthorize("admin.tenants.view")]
    public async Task<IActionResult> GetContractTerms(Guid contractId, CancellationToken cancellationToken)
    {
        var contract = await _dbContext.SaasContracts
            .AsNoTracking()
            .Include(c => c.LegalEntity)
            .FirstOrDefaultAsync(c => c.Id == contractId, cancellationToken);

        if (contract == null)
        {
            return NotFound(new { message = "Contrato não encontrado." });
        }

        return Ok(new
        {
            contract.Id,
            contract.ContractNumber,
            contract.Status,
            contract.ApprovalStatus,
            contract.BillingDay,
            contract.StartDate,
            contract.EndDate,
            contract.TermsContent,
            contract.AcceptedAt,
            contract.AcceptedByName,
            contract.AcceptedByCpf,
            contract.ReviewedAt,
            contract.ReviewedByName,
            contract.ReviewedByRole,
            contract.ReviewNotes,
            Contractor = new
            {
                contract.LegalEntity?.RazaoSocial,
                contract.LegalEntity?.NomeFantasia,
                contract.LegalEntity?.Cnpj,
                contract.LegalEntity?.EmailFinanceiro,
                contract.LegalEntity?.Telefone
            }
        });
    }

    /// <summary>
    /// Aceite / Aprovação operacional de acesso ao sistema pelo Suporte ou CEO.
    /// </summary>
    [HttpPost("contracts/{contractId:guid}/approve")]
    [InternalAdminAuthorize("admin.tenants.manage")]
    public async Task<IActionResult> ApproveContract(Guid contractId, [FromBody] ContractReviewRequest? request, CancellationToken cancellationToken)
    {
        var contract = await _dbContext.SaasContracts
            .Include(c => c.LegalEntity)
            .FirstOrDefaultAsync(c => c.Id == contractId, cancellationToken);

        if (contract == null)
        {
            return NotFound(new { message = "Contrato não encontrado." });
        }

        var reviewerEmail = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Email)?.Value ?? "suporte@hbvisionx.com";
        var reviewerName = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Name)?.Value 
            ?? (reviewerEmail.Contains("ceo", StringComparison.OrdinalIgnoreCase) || reviewerEmail.Contains("henrique", StringComparison.OrdinalIgnoreCase) ? "Henrique CEO" : "Suporte HBVision X");
        var reviewerRole = reviewerEmail.Contains("ceo", StringComparison.OrdinalIgnoreCase) || reviewerEmail.Contains("henrique", StringComparison.OrdinalIgnoreCase) ? "CEO" : "Suporte";

        contract.ApprovalStatus = "approved";
        contract.Status = "active";
        contract.ReviewedAt = DateTimeOffset.UtcNow;
        contract.ReviewedByName = reviewerName;
        contract.ReviewedByRole = reviewerRole;
        contract.ReviewNotes = request?.Notes ?? "Acesso digital aceito e liberado pela equipe HBVision X.";
        contract.UpdatedAt = DateTimeOffset.UtcNow;

        // Atualizar status do tenant
        var tenant = await _dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == contract.TenantId, cancellationToken);
        if (tenant != null)
        {
            tenant.Status = "active";
            tenant.SubscriptionStatus = "active";
            tenant.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Acesso aceito com sucesso!",
            approvalStatus = contract.ApprovalStatus,
            reviewedByName = contract.ReviewedByName,
            reviewedAt = contract.ReviewedAt
        });
    }

    /// <summary>
    /// Recusa de acesso ao sistema.
    /// </summary>
    [HttpPost("contracts/{contractId:guid}/reject")]
    [InternalAdminAuthorize("admin.tenants.manage")]
    public async Task<IActionResult> RejectContract(Guid contractId, [FromBody] ContractReviewRequest? request, CancellationToken cancellationToken)
    {
        var contract = await _dbContext.SaasContracts
            .Include(c => c.LegalEntity)
            .FirstOrDefaultAsync(c => c.Id == contractId, cancellationToken);

        if (contract == null)
        {
            return NotFound(new { message = "Contrato não encontrado." });
        }

        var reviewerEmail = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Email)?.Value ?? "suporte@hbvisionx.com";
        var reviewerName = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Name)?.Value 
            ?? (reviewerEmail.Contains("ceo", StringComparison.OrdinalIgnoreCase) || reviewerEmail.Contains("henrique", StringComparison.OrdinalIgnoreCase) ? "Henrique CEO" : "Suporte HBVision X");
        var reviewerRole = reviewerEmail.Contains("ceo", StringComparison.OrdinalIgnoreCase) || reviewerEmail.Contains("henrique", StringComparison.OrdinalIgnoreCase) ? "CEO" : "Suporte";

        contract.ApprovalStatus = "rejected";
        contract.Status = "suspended";
        contract.ReviewedAt = DateTimeOffset.UtcNow;
        contract.ReviewedByName = reviewerName;
        contract.ReviewedByRole = reviewerRole;
        contract.ReviewNotes = request?.Notes ?? "Acesso recusado pela equipe HBVision X.";
        contract.UpdatedAt = DateTimeOffset.UtcNow;

        var tenant = await _dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == contract.TenantId, cancellationToken);
        if (tenant != null)
        {
            tenant.Status = "suspended";
            tenant.SubscriptionStatus = "suspended";
            tenant.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Acesso recusado.",
            approvalStatus = contract.ApprovalStatus,
            reviewedByName = contract.ReviewedByName,
            reviewedAt = contract.ReviewedAt
        });
    }

    /// <summary>
    /// Consulta da trilha de auditoria administrativa interna (InternalAdminAuditLog).
    /// </summary>
    [HttpGet("audit-logs")]
    [InternalAdminAuthorize("admin.audit.view")]
    public async Task<IActionResult> ListAuditLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? action = null,
        [FromQuery] string? targetEntity = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 50;

        var query = _dbContext.InternalAdminAuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(a => a.Action.ToLower().Contains(action.ToLower()));
        }

        if (!string.IsNullOrWhiteSpace(targetEntity))
        {
            query = query.Where(a => a.TargetEntity.ToLower() == targetEntity.ToLower());
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new
            {
                a.Id,
                a.InternalAdminUserId,
                a.Action,
                a.TargetEntity,
                a.TargetId,
                a.Description,
                a.IpAddress,
                a.CreatedAt,
                a.OldValues,
                a.NewValues
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            totalItems,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling((double)totalItems / pageSize)
        });
    }

    /// <summary>
    /// Operação CEO: Agendar transição de plano (ex: Basic -> Pro) para a próxima renovação.
    /// Preserva o ciclo atual sem alteração retroativa da fatura vigente.
    /// </summary>
    [HttpPost("subscriptions/{subscriptionId:guid}/schedule-plan-change")]
    [InternalAdminAuthorize("admin.tenants.manage_status")]
    public async Task<IActionResult> SchedulePlanChange(
        Guid subscriptionId,
        [FromBody] CeoSchedulePlanChangeRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.TargetPlanCode))
        {
            return BadRequest(new { message = "Plano de destino é obrigatório." });
        }

        var sub = await _dbContext.BranchSubscriptions
            .Include(s => s.Branch)
            .FirstOrDefaultAsync(s => s.Id == subscriptionId, cancellationToken);

        if (sub == null)
        {
            return NotFound(new { message = "Assinatura da filial não encontrada." });
        }

        var scheduleResult = PlanTransitionEngine.ScheduleChange(
            subscription: sub,
            targetPlanCode: request.TargetPlanCode,
            requestDate: DateOnly.FromDateTime(DateTime.UtcNow),
            requestedByUserId: Guid.Empty,
            reason: request.Reason ?? "Alteração programada autorizada pelo CEO");

        if (!scheduleResult.Success)
        {
            return BadRequest(new { message = scheduleResult.Message });
        }

        _dbContext.SubscriptionScheduledChanges.Add(scheduleResult.ScheduledChange!);

        // Registro de Auditoria do CEO
        var audit = new InternalAdminAuditLog
        {
            Id = Guid.NewGuid(),
            Action = "CEO_PLAN_TRANSITION_SCHEDULED",
            TargetEntity = "BranchSubscription",
            TargetId = sub.Id.ToString(),
            Description = $"Mudança de plano para {request.TargetPlanCode} agendada para {scheduleResult.ScheduledChange!.EffectiveDate:dd/MM/yyyy}. Filial: {sub.Branch.Name}",
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
            UserAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "ControlPlane",
            CreatedAt = DateTimeOffset.UtcNow,
            OldValues = sub.PlanCode,
            NewValues = request.TargetPlanCode
        };
        _dbContext.InternalAdminAuditLogs.Add(audit);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = scheduleResult.Message,
            effectiveDate = scheduleResult.ScheduledChange!.EffectiveDate,
            newBasePrice = scheduleResult.ScheduledChange!.NewBasePrice
        });
    }

    /// <summary>
    /// Operação CEO: Ajustar condição comercial e desconto progressivo/contratual de uma licença de filial.
    /// <summary>
    /// Operação: Ajustar condição comercial e desconto personalizado (0% a 100%) de uma licença de filial,
    /// com controle de vigência (permanente, temporário, ciclos), verificação de alçada e aprovação real de supervisor.
    /// </summary>
    [HttpPost("subscriptions/{subscriptionId:guid}/commercial-discount")]
    [InternalAdminAuthorize("admin.finance.commercial_discount")]
    public async Task<IActionResult> UpdateCommercialDiscount(
        Guid subscriptionId,
        [FromBody] CeoUpdateDiscountRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || request.DiscountPercentage < 0 || request.DiscountPercentage > 100)
        {
            return BadRequest(new { message = "Percentual de desconto inválido (deve ser entre 0% e 100%)." });
        }

        var actorUserIdClaim = User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value 
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        Guid actorUserId = Guid.TryParse(actorUserIdClaim, out var parsedGuid) ? parsedGuid : Guid.Empty;

        // Verificação de Alçada de Desconto Granular:
        // Descontos acima de 20% exigem alçada de diretoria (admin.finance.custom_discount)
        if (request.DiscountPercentage > 20.00m)
        {
            var hasHighDiscountPerm = await _dbContext.InternalAdminUserPermissions
                .AnyAsync(p => p.InternalAdminUserId == actorUserId && 
                    (p.PermissionKey == "admin.finance.custom_discount" || p.PermissionKey == "admin.users.manage_permissions"), cancellationToken);

            if (!hasHighDiscountPerm)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = "Alçada insuficiente: Descontos comerciais acima de 20% exigem autorização especial da diretoria (admin.finance.custom_discount)."
                });
            }
        }

        Guid? approvedByUserId = actorUserId;

        // Se desconto for de 100% (gratuidade total), exige desafio de autenticação REAL do Supervisor:
        if (request.DiscountPercentage == 100.00m)
        {
            if (string.IsNullOrWhiteSpace(request.SupervisorEmail) || string.IsNullOrWhiteSpace(request.SupervisorPassword))
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = "Operação crítica: A concessão de 100% de desconto exige aprovação formal com credenciais de um supervisor autenticado.",
                    requiresSupervisorCredentials = true
                });
            }

            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
            var userAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "ControlPlane";

            var challengeResult = await _supervisorService.ChallengeAsync(
                email: request.SupervisorEmail,
                password: request.SupervisorPassword,
                actionName: "GRANT_100_PERCENT_DISCOUNT",
                description: $"Concessão de 100% de desconto para filial {subscriptionId}. Motivo: {request.Reason}",
                ipAddress: ipAddress,
                userAgent: userAgent,
                cancellationToken: cancellationToken
            );

            if (!challengeResult.Success || !challengeResult.SupervisorUserId.HasValue)
            {
                return StatusCode(StatusCodes.Status401Unauthorized, new
                {
                    message = challengeResult.ErrorMessage ?? "Falha na autenticação do supervisor aprovador."
                });
            }

            // Impedimento estrito de autoaprovação: Solicitante não pode ser o mesmo usuário do supervisor
            if (challengeResult.SupervisorUserId.Value == actorUserId)
            {
                return BadRequest(new
                {
                    message = "Violação de governança: Política de dupla autorização impede que o operador aprove a própria concessão de gratuidade."
                });
            }

            approvedByUserId = challengeResult.SupervisorUserId.Value;
        }

        var sub = await _dbContext.BranchSubscriptions
            .Include(s => s.Branch)
            .FirstOrDefaultAsync(s => s.Id == subscriptionId, cancellationToken);

        if (sub == null)
        {
            return NotFound(new { message = "Assinatura da filial não encontrada." });
        }

        var oldDiscount = sub.DiscountPercentage;
        var oldFinalPrice = sub.FinalMonthlyPrice;
        var oldType = sub.CommercialDiscountType;

        // Garante que o BaseMonthlyPrice está 100% canônico com o plano (299.00 ou 499.00)
        var canonicalBase = CommercialPlanCatalog.GetBasePrice(sub.PlanCode);
        sub.BaseMonthlyPrice = canonicalBase;

        sub.DiscountPercentage = request.DiscountPercentage;
        sub.CommercialDiscountType = string.IsNullOrWhiteSpace(request.DiscountType) ? "standard" : request.DiscountType.Trim().ToLowerInvariant();
        sub.CommercialDiscountExpiresAt = request.ExpiresAt;
        sub.CommercialDiscountRemainingCycles = request.RemainingCycles;
        sub.CommercialDiscountApprovedBy = approvedByUserId;
        sub.CommercialDiscountReason = request.Reason;

        decimal multiplier = (100.00m - request.DiscountPercentage) / 100.00m;
        sub.FinalMonthlyPrice = Math.Round(sub.BaseMonthlyPrice * multiplier, 2, MidpointRounding.AwayFromZero);
        sub.UpdatedAt = DateTimeOffset.UtcNow;
        sub.ConcurrencyToken++;

        // Atualiza faturas abertas no banco de dados para refletir imediatamente a nova condição comercial
        var openInvoices = await _dbContext.SubscriptionInvoices
            .Where(i => i.TenantId == sub.TenantId && i.Status == "open")
            .ToListAsync(cancellationToken);

        var discountAmt = Math.Round(sub.BaseMonthlyPrice * (sub.DiscountPercentage / 100.00m), 2, MidpointRounding.AwayFromZero);
        var finalAmt = Math.Max(0.00m, sub.BaseMonthlyPrice - discountAmt);

        foreach (var inv in openInvoices)
        {
            inv.BaseAmount = sub.BaseMonthlyPrice;
            inv.DiscountPercentage = sub.DiscountPercentage;
            inv.DiscountAmount = discountAmt;
            inv.Amount = finalAmt;
            inv.FinalAmount = finalAmt;
            if (finalAmt == 0.00m)
            {
                inv.Status = "paid";
                inv.PaidAt = DateTimeOffset.UtcNow;
                inv.Provider = "internal_complimentary";
                inv.SettlementClassification = "full_complimentary";
                inv.BoletoUrl = null;
                inv.PaymentLinkUrl = null;
            }
            inv.UpdatedAt = DateTimeOffset.UtcNow;
        }

        var audit = new InternalAdminAuditLog
        {
            Id = Guid.NewGuid(),
            Action = "CEO_COMMERCIAL_DISCOUNT_APPLIED",
            TargetEntity = "BranchSubscription",
            TargetId = sub.Id.ToString(),
            Description = $"Desconto comercial alterado de {oldDiscount}% para {request.DiscountPercentage}%. Tipo: {sub.CommercialDiscountType}. Preço final: R$ {sub.FinalMonthlyPrice:F2}. Aprovador: {approvedByUserId}. Motivo: {request.Reason}",
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
            UserAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "ControlPlane",
            CreatedAt = DateTimeOffset.UtcNow,
            OldValues = $"{oldDiscount}% (R$ {oldFinalPrice:F2}, tipo {oldType})",
            NewValues = $"{sub.DiscountPercentage}% (R$ {sub.FinalMonthlyPrice:F2}, tipo {sub.CommercialDiscountType})"
        };
        _dbContext.InternalAdminAuditLogs.Add(audit);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Condição comercial e desconto atualizados com sucesso.",
            baseMonthlyPrice = sub.BaseMonthlyPrice,
            discountPercentage = sub.DiscountPercentage,
            finalMonthlyPrice = sub.FinalMonthlyPrice,
            discountType = sub.CommercialDiscountType,
            expiresAt = sub.CommercialDiscountExpiresAt,
            remainingCycles = sub.CommercialDiscountRemainingCycles,
            approvedBy = approvedByUserId
        });
    }
}

public sealed class CeoSchedulePlanChangeRequest
{
    public string TargetPlanCode { get; set; } = string.Empty;
    public string? Reason { get; set; }
}

public sealed class CeoUpdateDiscountRequest
{
    public decimal DiscountPercentage { get; set; }
    public string DiscountType { get; set; } = "standard"; // standard, permanent, temporary, single_cycle
    public DateOnly? ExpiresAt { get; set; }
    public int? RemainingCycles { get; set; }
    public string? SupervisorEmail { get; set; }
    public string? SupervisorPassword { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed class ContractReviewRequest
{
    public string? Notes { get; set; }
}

