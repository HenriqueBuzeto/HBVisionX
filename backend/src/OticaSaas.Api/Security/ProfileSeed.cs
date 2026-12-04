using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Security;

public static class ProfileSeed
{
    public static readonly (string Name, string Description, int HierarchyLevel, string[] InitialPermissions)[] GroupTemplates =
    [
        ("Diretor Executivo", "Autoridade Institucional Integral dentro do Tenant (Acesso Total)", 100,
            PermissionCatalogSeed.AllPermissions.Select(p => p.Code).ToArray()),
        
        ("Gerente de Loja", "Gestão operacional integral da filial, metas, alçadas comerciais, ordens de serviço, estoque e equipe", 80,
            PermissionCatalogSeed.AllPermissions.Select(p => p.Code).ToArray()),

        ("Supervisor", "Supervisão de atendimento de loja, suporte ao PDV, contagens e inspeções de OS", 60,
            [
                Permissions.Dashboard.View,
                Permissions.Dashboard.KpiSalesCountView, Permissions.Dashboard.KpiRevenueView, Permissions.Dashboard.KpiAverageTicketView, Permissions.Dashboard.KpiCanceledCountView, Permissions.Dashboard.KpiReceivedTodayView, Permissions.Dashboard.KpiLowStockView, Permissions.Dashboard.KpiCriticalStockView, Permissions.Dashboard.ChartSalesTrendView, Permissions.Dashboard.WidgetBirthdaysView,
                Permissions.Customers.View, Permissions.Customers.Create, Permissions.Customers.Edit, Permissions.Customers.FinancialView, Permissions.Customers.AppointmentsView, Permissions.Customers.TagsManage, Permissions.Customers.AgreementsView, Permissions.Customers.GroupsView,
                Permissions.Sales.View, Permissions.Sales.Create, Permissions.Sales.Complete, Permissions.Sales.DiscountApply, Permissions.Sales.DiscountOverride, Permissions.Sales.SellerChange, Permissions.Sales.PriceOverride, Permissions.Sales.Print, Permissions.Sales.GoalsView,
                Permissions.Cash.Access, Permissions.Cash.SessionView, Permissions.Cash.SessionOpen, Permissions.Cash.SessionClose, Permissions.Cash.BalanceView, Permissions.Cash.WithdrawCreate, Permissions.Cash.SupplyCreate, Permissions.Cash.ReportsView,
                Permissions.OS.View, Permissions.OS.Create, Permissions.OS.Edit, Permissions.OS.LabManage, Permissions.OS.InspectionExecute, Permissions.OS.Deliver, Permissions.OS.Cancel, Permissions.OS.Print,
                Permissions.Quotes.View, Permissions.Quotes.Create, Permissions.Quotes.Edit, Permissions.Quotes.Delete,
                Permissions.Returns.View, Permissions.Returns.Create, Permissions.Returns.Process,
                Permissions.Stock.View, Permissions.Stock.AdjustmentCreate, Permissions.Stock.TransferCreate, Permissions.Stock.TransferReceive, Permissions.Stock.InventoryView, Permissions.Stock.InventoryStart, Permissions.Stock.InventoryCount, Permissions.Stock.InventorySubmit, Permissions.Stock.AlertsView,
                Permissions.Purchases.View, Permissions.Suppliers.View,
                Permissions.Reports.SalesView, Permissions.Reports.StockView, Permissions.Reports.OsView, Permissions.Reports.CommissionsView,
                Permissions.Products.View, Permissions.Products.Create, Permissions.Products.Edit, Permissions.Products.CategoriesManage, Permissions.Products.FramesView, Permissions.Products.LensesView, Permissions.Pricing.TablesView,
                Permissions.Doctors.View, Permissions.Doctors.Manage, Permissions.Laboratories.View, Permissions.Laboratories.Manage, Permissions.Commissions.View
            ]),

        ("Vendedor / Consultor Óptico", "Atendimento de clientes, emissão de vendas no PDV, orçamentos e ordens de serviço", 40,
            [
                Permissions.Dashboard.View,
                Permissions.Dashboard.KpiSalesCountView, Permissions.Dashboard.KpiRevenueView, Permissions.Dashboard.KpiAverageTicketView, Permissions.Dashboard.WidgetBirthdaysView,
                Permissions.Customers.View, Permissions.Customers.Create, Permissions.Customers.Edit, Permissions.Customers.AppointmentsView, Permissions.Customers.TagsManage, Permissions.Customers.AgreementsView, Permissions.Customers.GroupsView,
                Permissions.Sales.View, Permissions.Sales.Create, Permissions.Sales.Complete, Permissions.Sales.DiscountApply, Permissions.Sales.Print, Permissions.Sales.GoalsView,
                Permissions.Cash.Access, Permissions.Cash.SessionView,
                Permissions.OS.View, Permissions.OS.Create, Permissions.OS.Edit, Permissions.OS.Deliver, Permissions.OS.Print,
                Permissions.Quotes.View, Permissions.Quotes.Create, Permissions.Quotes.Edit,
                Permissions.Returns.View, Permissions.Returns.Create,
                Permissions.Stock.View, Permissions.Stock.AlertsView,
                Permissions.Products.View, Permissions.Products.FramesView, Permissions.Products.LensesView, Permissions.Pricing.TablesView,
                Permissions.Doctors.View, Permissions.Laboratories.View
            ]),

        ("Operador de Caixa", "Operação de frente de caixa, recebimentos de parcelas, emissão fiscal e fechamento de turno", 40,
            [
                Permissions.Dashboard.View,
                Permissions.Dashboard.KpiSalesCountView, Permissions.Dashboard.KpiRevenueView, Permissions.Dashboard.KpiReceivedTodayView, Permissions.Dashboard.KpiCashBalanceView,
                Permissions.Customers.View, Permissions.Customers.FinancialView,
                Permissions.Sales.View, Permissions.Sales.Create, Permissions.Sales.Complete, Permissions.Sales.Print,
                Permissions.Cash.Access, Permissions.Cash.SessionView, Permissions.Cash.SessionOpen, Permissions.Cash.SessionClose, Permissions.Cash.WithdrawCreate, Permissions.Cash.SupplyCreate, Permissions.Cash.ReportsView,
                Permissions.OS.View, Permissions.OS.Deliver, Permissions.OS.Print,
                Permissions.Finance.DashboardView, Permissions.Finance.ReceivablesView, Permissions.Finance.ReceivablesSettle,
                Permissions.Fiscal.DocumentsView, Permissions.Fiscal.DocumentIssue, Permissions.Fiscal.XmlDownload,
                Permissions.Products.View, Permissions.Products.FramesView, Permissions.Products.LensesView
            ]),

        ("Financeiro Operacional", "Gestão de contas a pagar, a receber de clientes e conciliações de rotina", 50,
            [
                Permissions.Dashboard.View, Permissions.Dashboard.Export,
                Permissions.Dashboard.KpiRevenueView, Permissions.Dashboard.KpiReceivedTodayView, Permissions.Dashboard.KpiCashBalanceView, Permissions.Dashboard.KpiExpectedBalanceView, Permissions.Dashboard.KpiDelinquencyAmountView, Permissions.Dashboard.KpiDelinquentCountView, Permissions.Dashboard.ChartCashFlowView,
                Permissions.Customers.View, Permissions.Customers.FinancialView, Permissions.Customers.CreditLimitEdit, Permissions.Customers.Block,
                Permissions.Sales.View, Permissions.Sales.Print,
                Permissions.Cash.Access, Permissions.Cash.SessionView, Permissions.Cash.BalanceView, Permissions.Cash.ReportsView,
                Permissions.Finance.DashboardView, Permissions.Finance.ReceivablesView, Permissions.Finance.ReceivablesSettle, Permissions.Finance.ReceivablesReverse, Permissions.Finance.ReceivablesRenegotiate,
                Permissions.Finance.PayablesView, Permissions.Finance.PayablesCreate, Permissions.Finance.PayablesSettle, Permissions.Finance.PayablesReverse,
                Permissions.Finance.ReconciliationManage,
                Permissions.Reports.FinancialView, Permissions.Reports.FinancialExport, Permissions.Reports.CommissionsView,
                Permissions.Commissions.View, Permissions.Commissions.Settle
            ]),

        ("Controladoria & Planejamento", "Análise de DRE gerencial, fluxo de caixa consolidado, fechamento e margens de lucro", 75,
            [
                Permissions.Dashboard.View, Permissions.Dashboard.Export,
                Permissions.Dashboard.KpiStockValueView, Permissions.Dashboard.KpiRevenueView, Permissions.Dashboard.ChartSalesTrendView, Permissions.Dashboard.ChartCashFlowView,
                Permissions.Finance.DashboardView, Permissions.Finance.ReceivablesView, Permissions.Finance.PayablesView,
                Permissions.Finance.DreView, Permissions.Finance.CashflowView, Permissions.Finance.ReconciliationManage, Permissions.Finance.PeriodCloseManage,
                Permissions.Reports.FinancialView, Permissions.Reports.FinancialExport, Permissions.Reports.ProfitView, Permissions.Reports.CommissionsView, Permissions.Reports.StockView, Permissions.Reports.SalesView,
                Permissions.Stock.View, Permissions.Stock.CostView, Permissions.Sales.View, Permissions.Sales.CostView, Permissions.OS.View, Permissions.OS.CostView,
                Permissions.Pricing.TablesView, Permissions.Pricing.TablesManage, Permissions.Pricing.Manage
            ]),

        ("Estoque & Expedição", "Controle de saldo físico, contagens, conferências de inventário e transferências", 40,
            [
                Permissions.Dashboard.View,
                Permissions.Dashboard.KpiLowStockView, Permissions.Dashboard.KpiCriticalStockView, Permissions.Dashboard.KpiNoTurnoverView, Permissions.Dashboard.KpiStockValueView,
                Permissions.Stock.View, Permissions.Stock.AdjustmentCreate, Permissions.Stock.TransferCreate, Permissions.Stock.TransferReceive, Permissions.Stock.InventoryView, Permissions.Stock.InventoryStart, Permissions.Stock.InventoryCount, Permissions.Stock.InventorySubmit, Permissions.Stock.AlertsView,
                Permissions.Purchases.View, Permissions.Purchases.NfeImport,
                Permissions.Reports.StockView,
                Permissions.Products.View, Permissions.Products.Create, Permissions.Products.Edit, Permissions.Products.CategoriesManage, Permissions.Products.FramesView, Permissions.Products.LensesView
            ]),

        ("Compras & Suprimentos", "Negociação com fornecedores, cotações de reposição e importação de XMLs", 50,
            [
                Permissions.Dashboard.View,
                Permissions.Dashboard.KpiLowStockView, Permissions.Dashboard.KpiCriticalStockView,
                Permissions.Purchases.View, Permissions.Purchases.Create, Permissions.Purchases.Approve, Permissions.Purchases.Cancel, Permissions.Purchases.NfeImport, Permissions.Purchases.ReconciliationManage,
                Permissions.Suppliers.View, Permissions.Suppliers.Manage,
                Permissions.Stock.View, Permissions.Stock.AlertsView,
                Permissions.Products.View, Permissions.Products.Create, Permissions.Products.Edit, Permissions.Products.CategoriesManage, Permissions.Products.FramesView, Permissions.Products.LensesView, Permissions.Pricing.TablesView
            ]),

        ("Fiscal & Escrituração", "Emissão, cancelamento, cartas de correção e download de notas fiscais (NFe/NFCe)", 60,
            [
                Permissions.Dashboard.View, Permissions.Dashboard.Export,
                Permissions.Customers.View,
                Permissions.Sales.View, Permissions.Sales.Print,
                Permissions.Purchases.View, Permissions.Purchases.NfeImport, Permissions.Suppliers.View,
                Permissions.Finance.DashboardView, Permissions.Finance.ReceivablesView, Permissions.Finance.PayablesView,
                Permissions.Fiscal.DocumentsView, Permissions.Fiscal.DocumentIssue, Permissions.Fiscal.DocumentCancel, Permissions.Fiscal.DocumentCce, Permissions.Fiscal.XmlDownload, Permissions.Fiscal.InutilizationManage, Permissions.Fiscal.SettingsManage,
                Permissions.Reports.SalesView, Permissions.Reports.SalesExport, Permissions.Reports.FinancialView
            ]),

        ("Administrativo Operacional", "Gestão de usuários, filiais e parâmetros operacionais do tenant", 70,
            [
                Permissions.Dashboard.View, Permissions.Dashboard.Export,
                Permissions.Dashboard.KpiSalesCountView, Permissions.Dashboard.KpiRevenueView, Permissions.Dashboard.KpiAverageTicketView, Permissions.Dashboard.KpiCanceledCountView, Permissions.Dashboard.KpiReceivedTodayView, Permissions.Dashboard.KpiActiveCustomersView, Permissions.Dashboard.ChartSalesTrendView,
                Permissions.Customers.View, Permissions.Customers.Create, Permissions.Customers.Edit, Permissions.Customers.Delete, Permissions.Customers.FinancialView, Permissions.Customers.Export, Permissions.Customers.TagsManage, Permissions.Customers.AgreementsView, Permissions.Customers.GroupsView, Permissions.Customers.AppointmentsView,
                Permissions.Sales.View, Permissions.Sales.Print, Permissions.Sales.GoalsView,
                Permissions.OS.View, Permissions.OS.Print,
                Permissions.Stock.View, Permissions.Stock.AlertsView,
                Permissions.Purchases.View, Permissions.Purchases.Create, Permissions.Purchases.NfeImport, Permissions.Suppliers.View, Permissions.Suppliers.Manage,
                Permissions.Finance.DashboardView, Permissions.Finance.ReceivablesView, Permissions.Finance.PayablesView, Permissions.Finance.PayablesCreate, Permissions.Finance.PayablesSettle,
                Permissions.Fiscal.DocumentsView, Permissions.Fiscal.XmlDownload,
                Permissions.Reports.SalesView, Permissions.Reports.SalesExport, Permissions.Reports.StockView, Permissions.Reports.OsView, Permissions.Reports.FinancialView,
                Permissions.Products.View, Permissions.Products.Create, Permissions.Products.Edit, Permissions.Products.Delete, Permissions.Products.CategoriesManage, Permissions.Products.FramesView, Permissions.Products.LensesView,
                Permissions.Pricing.TablesView,
                Permissions.Doctors.View, Permissions.Doctors.Manage, Permissions.Laboratories.View, Permissions.Laboratories.Manage,
                Permissions.Commissions.View,
                Permissions.Admin.Access, Permissions.Admin.UsersView, Permissions.Admin.UsersManage, Permissions.Admin.UsersDisable, Permissions.Admin.GroupsView, Permissions.Admin.PermissionsView, Permissions.Admin.AuditView, Permissions.Admin.CompanyManage, Permissions.Admin.BranchesManage
            ]),

        ("Governança & Segurança", "Gestão de grupos de acesso, permissões customizadas, integrações e backups do tenant", 90,
            [
                Permissions.Dashboard.View, Permissions.Dashboard.Export,
                Permissions.Admin.Access, Permissions.Admin.UsersView, Permissions.Admin.UsersManage, Permissions.Admin.UsersDisable, Permissions.Admin.GroupsView, Permissions.Admin.GroupsManage, Permissions.Admin.PermissionsView, Permissions.Admin.PermissionsManage, Permissions.Admin.AuditView, Permissions.Admin.CompanyManage, Permissions.Admin.BranchesManage, Permissions.Admin.IntegrationsManage, Permissions.Admin.BackupManage,
                Permissions.Fiscal.SettingsManage
            ])
    ];

    /// <summary>
    /// Validação de catálogo de integridade dos profiles seeds:
    /// 1. Não permite curingas '*'
    /// 2. Garante que 100% das chaves existam no catálogo de permissões
    /// 3. Garante que as dependências canônicas estejam satisfeitas
    /// </summary>
    public static void ValidateSeedIntegrity(IEnumerable<Permission> catalogPermissions)
    {
        var catalogMap = catalogPermissions.ToDictionary(p => p.Code, p => p, StringComparer.OrdinalIgnoreCase);

        foreach (var (profileName, _, _, initialPermissions) in GroupTemplates)
        {
            var grantedSet = initialPermissions.ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var key in initialPermissions)
            {
                if (key.Contains('*'))
                {
                    throw new InvalidOperationException($"[ProfileSeed] Erro no perfil '{profileName}': Chave curinga '{key}' é proibida. Utilize chaves explícitas.");
                }

                if (!catalogMap.TryGetValue(key, out var perm))
                {
                    throw new InvalidOperationException($"[ProfileSeed] Erro no perfil '{profileName}': Chave '{key}' não existe no catálogo de permissões.");
                }

                if (!string.IsNullOrWhiteSpace(perm.Dependencies))
                {
                    var deps = perm.Dependencies.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    foreach (var dep in deps)
                    {
                        if (!grantedSet.Contains(dep))
                        {
                            throw new InvalidOperationException($"[ProfileSeed] Dependência quebrada no perfil '{profileName}': Permissão '{key}' requer '{dep}', que não foi incluída.");
                        }
                    }
                }
            }
        }
    }

    public static (string Name, string Description, int HierarchyLevel, string[] InitialPermissions)? ResolveTemplate(string? profileName)
    {
        if (string.IsNullOrWhiteSpace(profileName)) return null;
        var name = profileName.Trim().ToLowerInvariant();

        if (name.Contains("diretor"))
            return GroupTemplates.FirstOrDefault(t => t.Name.Contains("Diretor"));
        if (name.Contains("gerente"))
            return GroupTemplates.FirstOrDefault(t => t.Name.Contains("Gerente"));
        if (name.Contains("supervisor"))
            return GroupTemplates.FirstOrDefault(t => t.Name.Contains("Supervisor"));
        if (name.Contains("vendedor") || name.Contains("consultor"))
            return GroupTemplates.FirstOrDefault(t => t.Name.Contains("Vendedor"));
        if (name.Contains("caixa"))
            return GroupTemplates.FirstOrDefault(t => t.Name.Contains("Caixa"));
        if (name.Contains("administrativo") || name.Contains("admin"))
            return GroupTemplates.FirstOrDefault(t => t.Name.Contains("Administrativo"));
        if (name.Contains("fiscal"))
            return GroupTemplates.FirstOrDefault(t => t.Name.Contains("Fiscal"));
        if (name.Contains("financeiro"))
            return GroupTemplates.FirstOrDefault(t => t.Name.Contains("Financeiro"));
        if (name.Contains("controladoria"))
            return GroupTemplates.FirstOrDefault(t => t.Name.Contains("Controladoria"));
        if (name.Contains("estoque") || name.Contains("expedição") || name.Contains("expedicao"))
            return GroupTemplates.FirstOrDefault(t => t.Name.Contains("Estoque"));
        if (name.Contains("compras") || name.Contains("suprimentos"))
            return GroupTemplates.FirstOrDefault(t => t.Name.Contains("Compras"));
        if (name.Contains("governança") || name.Contains("governanca") || name.Contains("segurança") || name.Contains("seguranca"))
            return GroupTemplates.FirstOrDefault(t => t.Name.Contains("Governança"));

        return GroupTemplates.FirstOrDefault(t => t.Name.Equals(profileName, StringComparison.OrdinalIgnoreCase));
    }

    public static async Task SeedTenantProfilesAsync(AppDbContext db, Guid tenantId, ILogger logger, CancellationToken cancellationToken = default)
    {
        var allPermissions = await db.Permissions.ToListAsync(cancellationToken);
        var permByCode = allPermissions.ToDictionary(p => p.Code, StringComparer.OrdinalIgnoreCase);

        // Validação estrita antes da gravação
        ValidateSeedIntegrity(allPermissions);

        var existingProfiles = await db.Profiles
            .Include(p => p.ProfilePermissions)
            .Where(p => p.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var profileByName = existingProfiles.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);

        var addedCount = 0;
        foreach (var t in GroupTemplates)
        {
            if (!profileByName.TryGetValue(t.Name, out var profile))
            {
                // Verifica se existe algum com nome aproximado (ex: "Diretor" para "Diretor Executivo")
                var match = existingProfiles.FirstOrDefault(p => ResolveTemplate(p.Name)?.Name == t.Name);
                if (match == null)
                {
                    profile = new Profile
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        Name = t.Name,
                        Description = t.Description,
                        HierarchyLevel = t.HierarchyLevel,
                        Status = "active",
                        Type = "mixed",
                        IsSystem = true,
                        GroupRevision = 1,
                        Version = 1,
                        CreatedAt = DateTimeOffset.UtcNow,
                        UpdatedAt = DateTimeOffset.UtcNow
                    };
                    db.Profiles.Add(profile);
                    existingProfiles.Add(profile);
                }
            }
        }

        // Sincroniza as permissões padrão para TODOS os perfis existentes (seja nome curto ou longo)
        foreach (var profile in existingProfiles)
        {
            var template = ResolveTemplate(profile.Name);
            if (template.HasValue && template.Value.InitialPermissions != null && template.Value.InitialPermissions.Length > 0)
            {
                var currentPermIds = profile.ProfilePermissions.Select(pp => pp.PermissionId).ToHashSet();

                foreach (var permCode in template.Value.InitialPermissions)
                {
                    if (permByCode.TryGetValue(permCode, out var permEntity) && !currentPermIds.Contains(permEntity.Id))
                    {
                        db.ProfilePermissions.Add(new ProfilePermission
                        {
                            TenantId = tenantId,
                            ProfileId = profile.Id,
                            PermissionId = permEntity.Id,
                            AccessMode = "allow"
                        });
                        addedCount++;
                    }
                }
            }
        }

        if (addedCount > 0 || db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("[ProfileSeed] Seeded / synchronized profile permissions for tenant {TenantId} (changes: {Count})", tenantId, addedCount);
        }
    }

    public static async Task ResetProfileToTemplateDefaultsAsync(AppDbContext db, Guid tenantId, Guid profileId, ILogger logger, CancellationToken cancellationToken = default)
    {
        var profile = await db.Profiles
            .Include(p => p.ProfilePermissions)
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == profileId, cancellationToken);

        if (profile == null) return;

        var template = ResolveTemplate(profile.Name);
        if (!template.HasValue || template.Value.InitialPermissions == null || template.Value.InitialPermissions.Length == 0) return;

        var allPermissions = await db.Permissions.ToListAsync(cancellationToken);
        var permByCode = allPermissions.ToDictionary(p => p.Code, StringComparer.OrdinalIgnoreCase);

        db.ProfilePermissions.RemoveRange(profile.ProfilePermissions);

        foreach (var code in template.Value.InitialPermissions)
        {
            if (permByCode.TryGetValue(code, out var permEntity))
            {
                db.ProfilePermissions.Add(new ProfilePermission
                {
                    TenantId = tenantId,
                    ProfileId = profile.Id,
                    PermissionId = permEntity.Id,
                    AccessMode = "allow"
                });
            }
        }

        profile.GroupRevision++;
        profile.Version++;
        profile.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
    }
}
