using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence;

public class AppDbContext : DbContext, IDiscountResolverDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<TenantFeatures> TenantFeatures => Set<TenantFeatures>();

    public DbSet<User> Users => Set<User>();
    public DbSet<SellerProfile> SellerProfiles => Set<SellerProfile>();
    public DbSet<Commission> Commissions => Set<Commission>();
    public DbSet<Profile> Profiles => Set<Profile>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<ProfilePermission> ProfilePermissions => Set<ProfilePermission>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    public DbSet<UserPermissionOverride> UserPermissionOverrides => Set<UserPermissionOverride>();
    public DbSet<UserScope> UserScopes => Set<UserScope>();
    public DbSet<SecurityPolicy> SecurityPolicies => Set<SecurityPolicy>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<PermissionChangeLog> PermissionChangeLogs => Set<PermissionChangeLog>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Insurance> Insurances => Set<Insurance>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerTag> CustomerTags => Set<CustomerTag>();
    public DbSet<CustomerConsent> CustomerConsents => Set<CustomerConsent>();
    public DbSet<CustomerGroup> CustomerGroups => Set<CustomerGroup>();
    public DbSet<CustomerGroupMemberLink> CustomerGroupMemberLinks => Set<CustomerGroupMemberLink>();
    public DbSet<CustomerAgreement> CustomerAgreements => Set<CustomerAgreement>();
    public DbSet<CustomerAgreementLink> CustomerAgreementLinks => Set<CustomerAgreementLink>();
    public DbSet<DiscountTable> DiscountTables => Set<DiscountTable>();
    public DbSet<DiscountTableRule> DiscountTableRules => Set<DiscountTableRule>();
    public DbSet<DiscountApprovalLog> DiscountApprovalLogs => Set<DiscountApprovalLog>();
    public DbSet<CustomerDiscountTableLink> CustomerDiscountTableLinks => Set<CustomerDiscountTableLink>();
    public DbSet<CustomerGroupDiscountTableLink> CustomerGroupDiscountTableLinks => Set<CustomerGroupDiscountTableLink>();
    public DbSet<AgreementDiscountTableLink> AgreementDiscountTableLinks => Set<AgreementDiscountTableLink>();
    public DbSet<CustomerBlock> CustomerBlocks => Set<CustomerBlock>();
    public DbSet<CustomerCreditLimit> CustomerCreditLimits => Set<CustomerCreditLimit>();
    public DbSet<CustomerChangeRequest> CustomerChangeRequests => Set<CustomerChangeRequest>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Laboratory> Laboratories => Set<Laboratory>();
    public DbSet<Doctor> Doctors => Set<Doctor>();

    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<ProductBrand> ProductBrands => Set<ProductBrand>();
    public DbSet<ProductCollection> ProductCollections => Set<ProductCollection>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductBarcode> ProductBarcodes => Set<ProductBarcode>();
    public DbSet<ProductFiscalProfile> ProductFiscalProfiles => Set<ProductFiscalProfile>();

    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<EntityAttachment> EntityAttachments => Set<EntityAttachment>();

    public DbSet<CashSession> CashSessions => Set<CashSession>();
    public DbSet<CashMovement> CashMovements => Set<CashMovement>();

    public DbSet<CashRegister> CashRegisters => Set<CashRegister>();

    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();

    public DbSet<SalePayment> SalePayments => Set<SalePayment>();
    public DbSet<SaleStatusHistory> SaleStatusHistories => Set<SaleStatusHistory>();

    public DbSet<SaleIdempotency> SaleIdempotencies => Set<SaleIdempotency>();

    public DbSet<StockBalance> StockBalances => Set<StockBalance>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();

    public DbSet<FinancialReceivable> FinancialReceivables => Set<FinancialReceivable>();
    public DbSet<FinancialPayable> FinancialPayables => Set<FinancialPayable>();

    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<SubscriptionInvoice> SubscriptionInvoices => Set<SubscriptionInvoice>();
    public DbSet<SubscriptionPayment> SubscriptionPayments => Set<SubscriptionPayment>();
    public DbSet<PaymentProviderCustomer> PaymentProviderCustomers => Set<PaymentProviderCustomer>();
    public DbSet<PaymentWebhookEvent> PaymentWebhookEvents => Set<PaymentWebhookEvent>();

    public DbSet<CompanyProfile> CompanyProfiles => Set<CompanyProfile>();
    public DbSet<CompanyAddress> CompanyAddresses => Set<CompanyAddress>();
    public DbSet<CompanyLegalResponsible> CompanyLegalResponsibles => Set<CompanyLegalResponsible>();

    public DbSet<MigrationJob> MigrationJobs => Set<MigrationJob>();
    public DbSet<MigrationSource> MigrationSources => Set<MigrationSource>();
    public DbSet<MigrationSourceTable> MigrationSourceTables => Set<MigrationSourceTable>();
    public DbSet<MigrationSourceColumn> MigrationSourceColumns => Set<MigrationSourceColumn>();
    public DbSet<MigrationTableMapping> MigrationTableMappings => Set<MigrationTableMapping>();
    public DbSet<MigrationColumnMapping> MigrationColumnMappings => Set<MigrationColumnMapping>();
    public DbSet<MigrationTemplate> MigrationTemplates => Set<MigrationTemplate>();
    public DbSet<MigrationTemplateTableMapping> MigrationTemplateTableMappings => Set<MigrationTemplateTableMapping>();
    public DbSet<MigrationTemplateColumnMapping> MigrationTemplateColumnMappings => Set<MigrationTemplateColumnMapping>();
    public DbSet<MigrationStagingBatch> MigrationStagingBatches => Set<MigrationStagingBatch>();
    public DbSet<MigrationStagingRow> MigrationStagingRows => Set<MigrationStagingRow>();
    public DbSet<MigrationError> MigrationErrors => Set<MigrationError>();
    public DbSet<MigrationAuditLog> MigrationAuditLogs => Set<MigrationAuditLog>();
    public DbSet<MigrationImportedEntity> MigrationImportedEntities => Set<MigrationImportedEntity>();

    public DbSet<SystemSchemaTable> SystemSchemaTables => Set<SystemSchemaTable>();
    public DbSet<SystemSchemaColumn> SystemSchemaColumns => Set<SystemSchemaColumn>();

    public DbSet<FiscalCompanySettings> FiscalCompanySettings => Set<FiscalCompanySettings>();
    public DbSet<DigitalCertificate> DigitalCertificates => Set<DigitalCertificate>();
    public DbSet<FiscalSeries> FiscalSeries => Set<FiscalSeries>();
    public DbSet<FiscalDocument> FiscalDocuments => Set<FiscalDocument>();
    public DbSet<FiscalDocumentItem> FiscalDocumentItems => Set<FiscalDocumentItem>();
    public DbSet<FiscalEvent> FiscalEvents => Set<FiscalEvent>();
    public DbSet<FiscalFile> FiscalFiles => Set<FiscalFile>();
    public DbSet<FiscalJob> FiscalJobs => Set<FiscalJob>();
    public DbSet<FiscalProviderSettings> FiscalProviderSettings => Set<FiscalProviderSettings>();
    public DbSet<FiscalProviderLog> FiscalProviderLogs => Set<FiscalProviderLog>();

    public DbSet<CrmWorkflow> CrmWorkflows => Set<CrmWorkflow>();
    public DbSet<CrmWorkflowStep> CrmWorkflowSteps => Set<CrmWorkflowStep>();
    public DbSet<CrmAutomation> CrmAutomations => Set<CrmAutomation>();
    public DbSet<CrmAutomationExecution> CrmAutomationExecutions => Set<CrmAutomationExecution>();
    public DbSet<CrmMessageTemplate> CrmMessageTemplates => Set<CrmMessageTemplate>();
    public DbSet<CrmCustomerSegment> CrmCustomerSegments => Set<CrmCustomerSegment>();
    public DbSet<CrmAuditLog> CrmAuditLogs => Set<CrmAuditLog>();
    public DbSet<CrmCustomerScores> CrmCustomerScores => Set<CrmCustomerScores>();
    public DbSet<CrmAiInsights> CrmAiInsights => Set<CrmAiInsights>();
    public DbSet<CrmConversation> CrmConversations => Set<CrmConversation>();
    public DbSet<CrmMessage> CrmMessages => Set<CrmMessage>();
    public DbSet<OticaSaas.Domain.Entities.CrmCampaign> CrmCampaigns { get; set; } = null!;
    public DbSet<OticaSaas.Domain.Entities.CrmCampaignTarget> CrmCampaignTargets { get; set; } = null!;
    public DbSet<OticaSaas.Domain.Entities.CrmCampaignExecution> CrmCampaignExecutions { get; set; } = null!;
    public DbSet<OticaSaas.Domain.Entities.CrmPlaybook> CrmPlaybooks { get; set; } = null!;
    public DbSet<OticaSaas.Domain.Entities.CrmPlaybookStep> CrmPlaybookSteps { get; set; } = null!;
    public DbSet<OticaSaas.Domain.Entities.CrmPlaybookEnrollment> CrmPlaybookEnrollments { get; set; } = null!;
    public DbSet<OticaSaas.Domain.Entities.CrmPlaybookStepExecution> CrmPlaybookStepExecutions { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("pgcrypto");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName();
            if (!string.IsNullOrWhiteSpace(tableName))
            {
                entityType.SetTableName(ToSnakeCase(tableName));
            }

            foreach (var property in entityType.GetProperties())
            {
                var storeObject = StoreObjectIdentifier.Table(entityType.GetTableName()!, entityType.GetSchema());
                var current = property.GetColumnName(storeObject);
                if (!string.IsNullOrWhiteSpace(current))
                {
                    property.SetColumnName(ToSnakeCase(current));
                }
            }
        }
    }

    private static string ToSnakeCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;

        var result = new System.Text.StringBuilder(value.Length + 8);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (char.IsUpper(c))
            {
                if (i > 0 && value[i - 1] != '_' && !char.IsUpper(value[i - 1]))
                {
                    result.Append('_');
                }
                result.Append(char.ToLowerInvariant(c));
            }
            else
            {
                result.Append(c);
            }
        }
        return result.ToString();
    }
}
