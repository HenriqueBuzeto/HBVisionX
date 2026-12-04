using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Common;

namespace OticaSaas.Infrastructure.Persistence;

public class AppDbContext : DbContext, IDiscountResolverDbContext
{
    private readonly IEncryptionService? _encryptionService;
    private readonly ICurrentTenantContext? _currentTenant;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        IEncryptionService? encryptionService = null,
        ICurrentTenantContext? currentTenant = null) : base(options)
    {
        _encryptionService = encryptionService;
        _currentTenant = currentTenant;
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
    public DbSet<UserBranchAccess> UserBranchAccesses => Set<UserBranchAccess>();
    public DbSet<SecurityPolicy> SecurityPolicies => Set<SecurityPolicy>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<PermissionChangeLog> PermissionChangeLogs => Set<PermissionChangeLog>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<BackupHistory> BackupHistories => Set<BackupHistory>();
    public DbSet<SchemaSemanticDictionary> SchemaSemanticDictionaries => Set<SchemaSemanticDictionary>();
    public DbSet<MigrationProject> MigrationProjects => Set<MigrationProject>();
    public DbSet<MigrationQuarantineRecord> MigrationQuarantineRecords => Set<MigrationQuarantineRecord>();
    public DbSet<MigrationRollbackPoint> MigrationRollbackPoints => Set<MigrationRollbackPoint>();
    public DbSet<SystemFeatureFlag> SystemFeatureFlags => Set<SystemFeatureFlag>();
    public DbSet<FeatureFlagAuditLog> FeatureFlagAuditLogs => Set<FeatureFlagAuditLog>();
    public DbSet<SystemErrorEvent> SystemErrorEvents => Set<SystemErrorEvent>();
    public DbSet<OperationalScoreSnapshot> OperationalScoreSnapshots => Set<OperationalScoreSnapshot>();

    public DbSet<Insurance> Insurances => Set<Insurance>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerTag> CustomerTags => Set<CustomerTag>();
    public DbSet<Profession> Professions => Set<Profession>();
    public DbSet<Origin> Origins => Set<Origin>();
    public DbSet<CustomerConsent> CustomerConsents => Set<CustomerConsent>();
    public DbSet<CustomerPortalAccount> CustomerPortalAccounts => Set<CustomerPortalAccount>();
    public DbSet<CustomerPortalRefreshToken> CustomerPortalRefreshTokens => Set<CustomerPortalRefreshToken>();
    public DbSet<WarrantyCertificate> WarrantyCertificates => Set<WarrantyCertificate>();
    public DbSet<CustomerDependent> CustomerDependents => Set<CustomerDependent>();
    public DbSet<CustomerAppointment> CustomerAppointments => Set<CustomerAppointment>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
    public DbSet<CustomerSupportConversation> CustomerSupportConversations => Set<CustomerSupportConversation>();
    public DbSet<CustomerSupportMessage> CustomerSupportMessages => Set<CustomerSupportMessage>();
    public DbSet<CommunicationTemplate> CommunicationTemplates => Set<CommunicationTemplate>();
    public DbSet<CommunicationMessage> CommunicationMessages => Set<CommunicationMessage>();
    public DbSet<CommunicationPreference> CommunicationPreferences => Set<CommunicationPreference>();
    public DbSet<CommunicationOutboxEvent> CommunicationOutboxEvents => Set<CommunicationOutboxEvent>();
    public DbSet<TenantCommunicationSettings> TenantCommunicationSettings => Set<TenantCommunicationSettings>();
    public DbSet<CommunicationDeadLetter> CommunicationDeadLetters => Set<CommunicationDeadLetter>();
    public DbSet<ProviderHealthStatus> ProviderHealthStatuses => Set<ProviderHealthStatus>();
    public DbSet<DownloadAuditLog> DownloadAuditLogs => Set<DownloadAuditLog>();
    public DbSet<LinkTracking> LinkTrackings => Set<LinkTracking>();
    public DbSet<MessageAnalytics> MessageAnalytics => Set<MessageAnalytics>();
    public DbSet<CampaignApproval> CampaignApprovals => Set<CampaignApproval>();
    public DbSet<SystemMetricLog> SystemMetricLogs => Set<SystemMetricLog>();
    public DbSet<ObservabilitySettings> ObservabilitySettings => Set<ObservabilitySettings>();
    public DbSet<SecuritySettings> SecuritySettings => Set<SecuritySettings>();
    public DbSet<SecurityAuditEvent> SecurityAuditEvents => Set<SecurityAuditEvent>();
    public DbSet<PilotFeatureFlag> PilotFeatureFlags => Set<PilotFeatureFlag>();
    public DbSet<ChaosSimulationLog> ChaosSimulationLogs => Set<ChaosSimulationLog>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<SubscriptionAddOn> SubscriptionAddOns => Set<SubscriptionAddOn>();
    public DbSet<TenantSubscription> TenantSubscriptions => Set<TenantSubscription>();
    public DbSet<TenantSubscriptionAddOn> TenantSubscriptionAddOns => Set<TenantSubscriptionAddOn>();
    public DbSet<SubscriptionInvoice> SubscriptionInvoices => Set<SubscriptionInvoice>();
    public DbSet<PlatformCustomerGroup> PlatformCustomerGroups => Set<PlatformCustomerGroup>();
    public DbSet<PlatformLegalEntity> PlatformLegalEntities => Set<PlatformLegalEntity>();
    public DbSet<SaasContract> SaasContracts => Set<SaasContract>();
    public DbSet<BranchSubscription> BranchSubscriptions => Set<BranchSubscription>();
    public DbSet<SubscriptionScheduledChange> SubscriptionScheduledChanges => Set<SubscriptionScheduledChange>();
    public DbSet<PlatformCoupon> PlatformCoupons => Set<PlatformCoupon>();
    public DbSet<PartnerRepresentative> PartnerRepresentatives => Set<PartnerRepresentative>();
    public DbSet<RepresentativeCommissionLog> RepresentativeCommissionLogs => Set<RepresentativeCommissionLog>();
    public DbSet<MarketplaceCatalogItem> MarketplaceCatalogItems => Set<MarketplaceCatalogItem>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<WebhookSubscription> WebhookSubscriptions => Set<WebhookSubscription>();
    public DbSet<WebhookDeliveryLog> WebhookDeliveryLogs => Set<WebhookDeliveryLog>();
    public DbSet<MarketplaceApp> MarketplaceApps => Set<MarketplaceApp>();
    public DbSet<InstalledMarketplaceApp> InstalledMarketplaceApps => Set<InstalledMarketplaceApp>();
    public DbSet<CustomerGroup> CustomerGroups => Set<CustomerGroup>();
    public DbSet<CustomerGroupMemberLink> CustomerGroupMemberLinks => Set<CustomerGroupMemberLink>();
    public DbSet<Convention> Conventions => Set<Convention>();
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
    public DbSet<Frame> Frames => Set<Frame>();
    public DbSet<Lens> Lenses => Set<Lens>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<OpticalWorkOrder> OpticalWorkOrders => Set<OpticalWorkOrder>();
    public DbSet<OpticalWorkOrderItem> OpticalWorkOrderItems => Set<OpticalWorkOrderItem>();
    public DbSet<OpticalWorkOrderStatusHistory> OpticalWorkOrderStatusHistories => Set<OpticalWorkOrderStatusHistory>();
    public DbSet<OpticalWorkOrderTimeline> OpticalWorkOrderTimelines => Set<OpticalWorkOrderTimeline>();

    // New OS (Fase 4)
    public DbSet<OpticalServiceOrder> OpticalServiceOrders => Set<OpticalServiceOrder>();
    public DbSet<ServiceOrderItem> ServiceOrderItems => Set<ServiceOrderItem>();
    public DbSet<ServiceOrderLensSpecification> ServiceOrderLenses => Set<ServiceOrderLensSpecification>();
    public DbSet<ServiceOrderLabTracking> ServiceOrderLabTrackings => Set<ServiceOrderLabTracking>();
    public DbSet<ServiceOrderInspection> ServiceOrderInspections => Set<ServiceOrderInspection>();
    public DbSet<ServiceOrderRemake> ServiceOrderRemakes => Set<ServiceOrderRemake>();
    public DbSet<ServiceOrderEventLog> ServiceOrderEventLogs => Set<ServiceOrderEventLog>();
    public DbSet<OpticalServiceOrderSequence> OpticalServiceOrderSequences => Set<OpticalServiceOrderSequence>();

    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<ProductBrand> ProductBrands => Set<ProductBrand>();
    public DbSet<ProductBrandSupplier> ProductBrandSuppliers => Set<ProductBrandSupplier>();
    public DbSet<ProductModel> ProductModels => Set<ProductModel>();
    public DbSet<ProductCollection> ProductCollections => Set<ProductCollection>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ProductBarcode> ProductBarcodes => Set<ProductBarcode>();
    public DbSet<ProductFiscalProfile> ProductFiscalProfiles => Set<ProductFiscalProfile>();
    public DbSet<ProductSupplier> ProductSuppliers => Set<ProductSupplier>();

    // Atributos de Armação & Lentes
    public DbSet<FrameMaterial> FrameMaterials => Set<FrameMaterial>();
    public DbSet<CatalogColor> CatalogColors => Set<CatalogColor>();
    public DbSet<FrameShape> FrameShapes => Set<FrameShape>();
    public DbSet<CatalogGender> CatalogGenders => Set<CatalogGender>();
    public DbSet<FrameMountType> FrameMountTypes => Set<FrameMountType>();
    public DbSet<FrameMaterialAssignment> FrameMaterialAssignments => Set<FrameMaterialAssignment>();

    public DbSet<LensManufacturer> LensManufacturers => Set<LensManufacturer>();
    public DbSet<LensLine> LensLines => Set<LensLine>();
    public DbSet<LensDesign> LensDesigns => Set<LensDesign>();
    public DbSet<LensMaterial> LensMaterials => Set<LensMaterial>();
    public DbSet<LensRefractiveIndex> LensRefractiveIndexes => Set<LensRefractiveIndex>();
    public DbSet<LensTreatment> LensTreatments => Set<LensTreatment>();
    public DbSet<LensTreatmentAssignment> LensTreatmentAssignments => Set<LensTreatmentAssignment>();

    public DbSet<SaleItemAttributeSnapshot> SaleItemAttributeSnapshots => Set<SaleItemAttributeSnapshot>();

    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<EntityAttachment> EntityAttachments => Set<EntityAttachment>();

    public DbSet<CashSession> CashSessions => Set<CashSession>();
    public DbSet<CashMovement> CashMovements => Set<CashMovement>();

    public DbSet<FinancialReceivablePayment> FinancialReceivablePayments => Set<FinancialReceivablePayment>();
    public DbSet<FinancialReceivablePaymentReversal> FinancialReceivablePaymentReversals => Set<FinancialReceivablePaymentReversal>();
    public DbSet<FinancialPayablePayment> FinancialPayablePayments => Set<FinancialPayablePayment>();
    public DbSet<FinancialPayablePaymentReversal> FinancialPayablePaymentReversals => Set<FinancialPayablePaymentReversal>();

    public DbSet<CashRegister> CashRegisters => Set<CashRegister>();

    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteItem> QuoteItems => Set<QuoteItem>();
    public DbSet<QuoteEventLog> QuoteEventLogs => Set<QuoteEventLog>();
    public DbSet<QuoteSequence> QuoteSequences => Set<QuoteSequence>();

    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderItem> SalesOrderItems => Set<SalesOrderItem>();
    public DbSet<SalesOrderEventLog> SalesOrderEventLogs => Set<SalesOrderEventLog>();
    public DbSet<SalesOrderSequence> SalesOrderSequences => Set<SalesOrderSequence>();

    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();

    public DbSet<SalePayment> SalePayments => Set<SalePayment>();
    public DbSet<SaleStatusHistory> SaleStatusHistories => Set<SaleStatusHistory>();

    public DbSet<SaleIdempotency> SaleIdempotencies => Set<SaleIdempotency>();

    public DbSet<StockBalance> StockBalances => Set<StockBalance>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();
    public DbSet<StockReservation> StockReservations => Set<StockReservation>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<StockTransferItem> StockTransferItems => Set<StockTransferItem>();
    public DbSet<StockTransferDiscrepancy> StockTransferDiscrepancies => Set<StockTransferDiscrepancy>();

    // Fase 2: Condicional Óptica & Consignação Mercantil
    public DbSet<OpticalConditional> OpticalConditionals => Set<OpticalConditional>();
    public DbSet<OpticalConditionalItem> OpticalConditionalItems => Set<OpticalConditionalItem>();
    public DbSet<OpticalConditionalEvent> OpticalConditionalEvents => Set<OpticalConditionalEvent>();

    public DbSet<ConsignmentAgreement> ConsignmentAgreements => Set<ConsignmentAgreement>();
    public DbSet<ConsignmentAgreementItem> ConsignmentAgreementItems => Set<ConsignmentAgreementItem>();
    public DbSet<ConsignmentEvent> ConsignmentEvents => Set<ConsignmentEvent>();

    // Fase 3: Estoque Mínimo e Reposição Inteligente
    public DbSet<ReplenishmentPolicy> ReplenishmentPolicies => Set<ReplenishmentPolicy>();
    public DbSet<ReplenishmentDecision> ReplenishmentDecisions => Set<ReplenishmentDecision>();
    
    public DbSet<CustomerOpticalPrescription> CustomerOpticalPrescriptions => Set<CustomerOpticalPrescription>();

    public DbSet<Domain.Entities.Inventory.StockInventory> StockInventories => Set<Domain.Entities.Inventory.StockInventory>();
    public DbSet<Domain.Entities.Inventory.StockInventoryScope> StockInventoryScopes => Set<Domain.Entities.Inventory.StockInventoryScope>();
    public DbSet<Domain.Entities.Inventory.StockInventoryItem> StockInventoryItems => Set<Domain.Entities.Inventory.StockInventoryItem>();
    public DbSet<Domain.Entities.Inventory.StockInventoryCount> StockInventoryCounts => Set<Domain.Entities.Inventory.StockInventoryCount>();
    public DbSet<Domain.Entities.Inventory.StockInventoryStatusHistory> StockInventoryStatusHistories => Set<Domain.Entities.Inventory.StockInventoryStatusHistory>();

    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<PurchaseApprovalPolicy> PurchaseApprovalPolicies => Set<PurchaseApprovalPolicy>();
    public DbSet<PurchaseOrderApproval> PurchaseOrderApprovals => Set<PurchaseOrderApproval>();
    public DbSet<PurchaseOrderSequence> PurchaseOrderSequences => Set<PurchaseOrderSequence>();
    public DbSet<PurchaseOrderStatusHistory> PurchaseOrderStatusHistories => Set<PurchaseOrderStatusHistory>();
    public DbSet<SupplierInvoice> SupplierInvoices => Set<SupplierInvoice>();
    public DbSet<SupplierInvoiceItem> SupplierInvoiceItems => Set<SupplierInvoiceItem>();
    public DbSet<SupplierInvoiceItemTax> SupplierInvoiceItemTaxes => Set<SupplierInvoiceItemTax>();
    public DbSet<SupplierInvoiceXmlFile> SupplierInvoiceXmlFiles => Set<SupplierInvoiceXmlFile>();
    public DbSet<SupplierInvoiceImportJob> SupplierInvoiceImportJobs => Set<SupplierInvoiceImportJob>();
    public DbSet<SupplierCandidate> SupplierCandidates => Set<SupplierCandidate>();
    public DbSet<SupplierInvoiceProductMapping> SupplierInvoiceProductMappings => Set<SupplierInvoiceProductMapping>();
    public DbSet<SupplierInvoiceDivergence> SupplierInvoiceDivergences => Set<SupplierInvoiceDivergence>();
    public DbSet<SupplierInvoiceEvent> SupplierInvoiceEvents => Set<SupplierInvoiceEvent>();
    public DbSet<SupplierInvoiceStatusHistory> SupplierInvoiceStatusHistories => Set<SupplierInvoiceStatusHistory>();
    public DbSet<StockImportDiscrepancy> StockImportDiscrepancies => Set<StockImportDiscrepancy>();

    // Stage 2: Entrada de Mercadorias DbSets
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<StockLocationBalance> StockLocationBalances => Set<StockLocationBalance>();
    public DbSet<PurchaseReceipt> PurchaseReceipts => Set<PurchaseReceipt>();
    public DbSet<PurchaseReceiptItem> PurchaseReceiptItems => Set<PurchaseReceiptItem>();
    public DbSet<PurchaseReceiptSequence> PurchaseReceiptSequences => Set<PurchaseReceiptSequence>();
    public DbSet<PurchaseReceiptItemDisposition> PurchaseReceiptItemDispositions => Set<PurchaseReceiptItemDisposition>();

    public DbSet<PurchaseReconciliation> PurchaseReconciliations => Set<PurchaseReconciliation>();
    public DbSet<PurchaseReconciliationReceipt> PurchaseReconciliationReceipts => Set<PurchaseReconciliationReceipt>();
    public DbSet<PurchaseReconciliationPurchaseOrder> PurchaseReconciliationPurchaseOrders => Set<PurchaseReconciliationPurchaseOrder>();
    public DbSet<PurchaseReconciliationItem> PurchaseReconciliationItems => Set<PurchaseReconciliationItem>();
    public DbSet<PurchaseReconciliationItemReceipt> PurchaseReconciliationItemReceipts => Set<PurchaseReconciliationItemReceipt>();
    public DbSet<PurchaseReconciliationDivergence> PurchaseReconciliationDivergences => Set<PurchaseReconciliationDivergence>();
    public DbSet<PurchaseReconciliationHistory> PurchaseReconciliationHistory => Set<PurchaseReconciliationHistory>();
    public DbSet<PurchaseCostAllocation> PurchaseCostAllocations => Set<PurchaseCostAllocation>();
    
    public DbSet<PurchaseFinancialPlan> PurchaseFinancialPlans => Set<PurchaseFinancialPlan>();
    public DbSet<PurchaseFinancialInstallment> PurchaseFinancialInstallments => Set<PurchaseFinancialInstallment>();
    public DbSet<PurchaseFinancialPlanHistory> PurchaseFinancialPlanHistory => Set<PurchaseFinancialPlanHistory>();

    public DbSet<PurchaseReceiptTolerancePolicy> PurchaseReceiptTolerancePolicies => Set<PurchaseReceiptTolerancePolicy>();
    public DbSet<PurchaseReceiptException> PurchaseReceiptExceptions => Set<PurchaseReceiptException>();
    public DbSet<PurchaseReceiptManualApproval> PurchaseReceiptManualApprovals => Set<PurchaseReceiptManualApproval>();
    public DbSet<PurchaseReceiptReversal> PurchaseReceiptReversals => Set<PurchaseReceiptReversal>();
    public DbSet<PurchaseReceiptStatusHistory> PurchaseReceiptStatusHistories => Set<PurchaseReceiptStatusHistory>();

    public DbSet<FinancialReceivable> FinancialReceivables => Set<FinancialReceivable>();
    public DbSet<FinancialReceivableSequence> FinancialReceivableSequences => Set<FinancialReceivableSequence>();
    public DbSet<FinancialPayable> FinancialPayables => Set<FinancialPayable>();
    public DbSet<FinancialAccount> FinancialAccounts => Set<FinancialAccount>();

    // Conciliação Bancária e de Adquirentes
    public DbSet<BankStatementImport> BankStatementImports => Set<BankStatementImport>();
    public DbSet<BankStatementItem> BankStatementItems => Set<BankStatementItem>();
    public DbSet<BankReconciliationGroup> BankReconciliationGroups => Set<BankReconciliationGroup>();
    public DbSet<BankReconciliationLink> BankReconciliationLinks => Set<BankReconciliationLink>();

    public DbSet<CardSettlementExpected> CardSettlementsExpected => Set<CardSettlementExpected>();
    public DbSet<AcquirerStatementImport> AcquirerStatementImports => Set<AcquirerStatementImport>();
    public DbSet<AcquirerStatementItem> AcquirerStatementItems => Set<AcquirerStatementItem>();
    public DbSet<AcquirerReconciliationGroup> AcquirerReconciliationGroups => Set<AcquirerReconciliationGroup>();
    public DbSet<AcquirerReconciliationLink> AcquirerReconciliationLinks => Set<AcquirerReconciliationLink>();

    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<ReceivablePayment> ReceivablePayments => Set<ReceivablePayment>();
    public DbSet<ReceivablePaymentAllocation> ReceivablePaymentAllocations => Set<ReceivablePaymentAllocation>();
    public DbSet<ReceivablePaymentReversal> ReceivablePaymentReversals => Set<ReceivablePaymentReversal>();

    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<SubscriptionPayment> SubscriptionPayments => Set<SubscriptionPayment>();
    public DbSet<PaymentProviderCustomer> PaymentProviderCustomers => Set<PaymentProviderCustomer>();
    public DbSet<PaymentWebhookEvent> PaymentWebhookEvents => Set<PaymentWebhookEvent>();
    public DbSet<ReportExportAudit> ReportExportAudits => Set<ReportExportAudit>();
    public DbSet<ReportSchedule> ReportSchedules => Set<ReportSchedule>();
    public DbSet<ReportScheduleExecution> ReportScheduleExecutions => Set<ReportScheduleExecution>();
    public DbSet<FinancialPeriodClose> FinancialPeriodCloses => Set<FinancialPeriodClose>();
    public DbSet<FinancialPeriodValidationItem> FinancialPeriodValidationItems => Set<FinancialPeriodValidationItem>();
    public DbSet<FinancialPeriodSnapshot> FinancialPeriodSnapshots => Set<FinancialPeriodSnapshot>();
    public DbSet<FinancialPeriodLog> FinancialPeriodLogs => Set<FinancialPeriodLog>();
    public DbSet<FinancialApprovalPolicy> FinancialApprovalPolicies => Set<FinancialApprovalPolicy>();
    public DbSet<FinancialApprovalRequest> FinancialApprovalRequests => Set<FinancialApprovalRequest>();
    public DbSet<FinancialApprovalStep> FinancialApprovalSteps => Set<FinancialApprovalStep>();
    public DbSet<FinancialApprovalAuditLog> FinancialApprovalAuditLogs => Set<FinancialApprovalAuditLog>();

    public DbSet<CompanyProfile> CompanyProfiles => Set<CompanyProfile>();
    public DbSet<CompanyAddress> CompanyAddresses => Set<CompanyAddress>();
    public DbSet<CompanyLegalResponsible> CompanyLegalResponsibles => Set<CompanyLegalResponsible>();

    // Internal Admin SaaS RBAC & Audit Entities
    public DbSet<InternalAdminUser> InternalAdminUsers => Set<InternalAdminUser>();
    public DbSet<InternalAdminRole> InternalAdminRoles => Set<InternalAdminRole>();
    public DbSet<InternalAdminPermission> InternalAdminPermissions => Set<InternalAdminPermission>();
    public DbSet<InternalAdminUserPermission> InternalAdminUserPermissions => Set<InternalAdminUserPermission>();
    public DbSet<InternalAdminAuditLog> InternalAdminAuditLogs => Set<InternalAdminAuditLog>();
    
    // SaaS Financial & Trust Release Entities
    public DbSet<TrustRelease> TrustReleases => Set<TrustRelease>();
    public DbSet<TenantFinancialLedger> TenantFinancialLedgers => Set<TenantFinancialLedger>();
    public DbSet<TenantFinancialAlert> TenantFinancialAlerts => Set<TenantFinancialAlert>();
    public DbSet<TenantBillingSettings> TenantBillingSettings => Set<TenantBillingSettings>();
    public DbSet<TenantInternalNote> TenantInternalNotes => Set<TenantInternalNote>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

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
    public DbSet<DataMigrationEntityMap> DataMigrationEntityMaps => Set<DataMigrationEntityMap>();
    public DbSet<MigrationJobStateHistory> MigrationJobStateHistories => Set<MigrationJobStateHistory>();
    public DbSet<MigrationApproval> MigrationApprovals => Set<MigrationApproval>();
    public DbSet<MigrationAuditEvent> MigrationAuditEvents => Set<MigrationAuditEvent>();
    public DbSet<MigrationApprovalInvalidation> MigrationApprovalInvalidations => Set<MigrationApprovalInvalidation>();
    public DbSet<MigrationRollbackConflict> MigrationRollbackConflicts => Set<MigrationRollbackConflict>();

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
    public DbSet<FiscalTransmissionLog> FiscalTransmissionLogs => Set<FiscalTransmissionLog>();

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

    public DbSet<FinancialBudget> FinancialBudgets => Set<FinancialBudget>();
    public DbSet<FinancialBudgetRevision> FinancialBudgetRevisions => Set<FinancialBudgetRevision>();
    public DbSet<FinancialBudgetLine> FinancialBudgetLines => Set<FinancialBudgetLine>();
    public DbSet<BudgetAlertPolicy> BudgetAlertPolicies => Set<BudgetAlertPolicy>();
    public DbSet<BudgetAlertLog> BudgetAlertLogs => Set<BudgetAlertLog>();

    public DbSet<FinancialForecastScenario> FinancialForecastScenarios => Set<FinancialForecastScenario>();
    public DbSet<FinancialForecastRevision> FinancialForecastRevisions => Set<FinancialForecastRevision>();
    public DbSet<ForecastDriverParameter> ForecastDriverParameters => Set<ForecastDriverParameter>();
    public DbSet<ForecastProjectedLine> ForecastProjectedLines => Set<ForecastProjectedLine>();

    public DbSet<TreasuryPositionSnapshot> TreasuryPositionSnapshots => Set<TreasuryPositionSnapshot>();
    public DbSet<TreasuryLiquidityPolicy> TreasuryLiquidityPolicies => Set<TreasuryLiquidityPolicy>();
    public DbSet<TreasuryLiquidityProjection> TreasuryLiquidityProjections => Set<TreasuryLiquidityProjection>();
    public DbSet<TreasuryTransferRecommendation> TreasuryTransferRecommendations => Set<TreasuryTransferRecommendation>();
    public DbSet<TreasuryStressScenario> TreasuryStressScenarios => Set<TreasuryStressScenario>();

    public DbSet<CustomerCreditProfile> CustomerCreditProfiles => Set<CustomerCreditProfile>();
    public DbSet<CustomerCreditPolicy> CustomerCreditPolicies => Set<CustomerCreditPolicy>();
    public DbSet<CustomerCreditLimitRevision> CustomerCreditLimitRevisions => Set<CustomerCreditLimitRevision>();
    public DbSet<CustomerCreditScoreLog> CustomerCreditScoreLogs => Set<CustomerCreditScoreLog>();
    public DbSet<CustomerCreditReservation> CustomerCreditReservations => Set<CustomerCreditReservation>();

    public DbSet<CollectionPolicy> CollectionPolicies => Set<CollectionPolicy>();
    public DbSet<CollectionRule> CollectionRules => Set<CollectionRule>();
    public DbSet<CollectionActionDefinition> CollectionActionDefinitions => Set<CollectionActionDefinition>();
    public DbSet<CollectionCase> CollectionCases => Set<CollectionCase>();
    public DbSet<CollectionCaseReceivable> CollectionCaseReceivables => Set<CollectionCaseReceivable>();
    public DbSet<CollectionAction> CollectionActions => Set<CollectionAction>();
    public DbSet<CollectionDeliveryAttempt> CollectionDeliveryAttempts => Set<CollectionDeliveryAttempt>();
    public DbSet<PaymentPromise> PaymentPromises => Set<PaymentPromise>();
    public DbSet<PaymentPromiseReceivable> PaymentPromiseReceivables => Set<PaymentPromiseReceivable>();
    public DbSet<DebtRenegotiationAgreement> DebtRenegotiationAgreements => Set<DebtRenegotiationAgreement>();
    public DbSet<DebtRenegotiationOriginalReceivable> DebtRenegotiationOriginalReceivables => Set<DebtRenegotiationOriginalReceivable>();
    public DbSet<DebtRenegotiationInstallment> DebtRenegotiationInstallments => Set<DebtRenegotiationInstallment>();

    public DbSet<CustomerClvProfile> CustomerClvProfiles => Set<CustomerClvProfile>();
    public DbSet<CustomerClvSnapshot> CustomerClvSnapshots => Set<CustomerClvSnapshot>();
    public DbSet<CustomerSegmentationPolicy> CustomerSegmentationPolicies => Set<CustomerSegmentationPolicy>();
    public DbSet<RfmSegmentRule> RfmSegmentRules => Set<RfmSegmentRule>();
    public DbSet<CustomerLifecycleOpportunity> CustomerLifecycleOpportunities => Set<CustomerLifecycleOpportunity>();
    public DbSet<LoyaltyRewardPolicy> LoyaltyRewardPolicies => Set<LoyaltyRewardPolicy>();

    public DbSet<CommercialPricingPolicy> CommercialPricingPolicies => Set<CommercialPricingPolicy>();
    public DbSet<CommercialPricingPolicyRevision> CommercialPricingPolicyRevisions => Set<CommercialPricingPolicyRevision>();
    public DbSet<ProductPricingRule> ProductPricingRules => Set<ProductPricingRule>();
    public DbSet<PricingDecisionSnapshot> PricingDecisionSnapshots => Set<PricingDecisionSnapshot>();
    public DbSet<PricingCostBasisSnapshot> PricingCostBasisSnapshots => Set<PricingCostBasisSnapshot>();
    public DbSet<SaleProfitabilitySnapshot> SaleProfitabilitySnapshots => Set<SaleProfitabilitySnapshot>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory" || Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            configurationBuilder
                .Properties<System.Text.Json.JsonDocument>()
                .HaveConversion<JsonDocumentToStringConverter>();
        }
    }

    private class JsonDocumentToStringConverter : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<System.Text.Json.JsonDocument, string>
    {
        public JsonDocumentToStringConverter()
            : base(
                v => v.RootElement.GetRawText(),
                v => System.Text.Json.JsonDocument.Parse(v, default),
                new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ConverterMappingHints(valueGeneratorFactory: (p, t) => null))
        {
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new Infrastructure.Persistence.Configurations.Inventory.StockInventoryConfiguration());
        modelBuilder.ApplyConfiguration(new Infrastructure.Persistence.Configurations.Inventory.StockInventoryScopeConfiguration());
        modelBuilder.ApplyConfiguration(new Infrastructure.Persistence.Configurations.Inventory.StockInventoryItemConfiguration());
        modelBuilder.ApplyConfiguration(new Infrastructure.Persistence.Configurations.Inventory.StockInventoryCountConfiguration());
        modelBuilder.ApplyConfiguration(new Infrastructure.Persistence.Configurations.Inventory.StockInventoryStatusHistoryConfiguration());
        
        modelBuilder.Entity<DataMigrationEntityMap>(entity =>
        {
            entity.HasIndex(e => new { e.TenantId, e.SourceSystem, e.SourceTable, e.SourceId }).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.MigrationJobId });
            entity.HasIndex(e => new { e.TenantId, e.TargetEntityType, e.TargetEntityId });
        });

        modelBuilder.Entity<FinancialPeriodClose>(entity =>
        {
            entity.HasIndex(p => new { p.TenantId, p.BranchId, p.Year, p.Month }).IsUnique();
        });

        modelBuilder.Entity<FinancialBudget>(entity =>
        {
            entity.Property(b => b.Version).IsConcurrencyToken();
            entity.HasIndex(b => new { b.TenantId, b.BranchId, b.FiscalYear }).IsUnique();
        });

        modelBuilder.Entity<TenantFinancialLedger>(entity =>
        {
            entity.HasIndex(l => new { l.ReferenceId, l.TransactionType })
                .HasDatabaseName("ix_tenant_financial_ledgers_reference_tx_type");
        });

        modelBuilder.Entity<FinancialBudgetRevision>(entity =>
        {
            entity.Property(r => r.Version).IsConcurrencyToken();
            entity.HasIndex(r => new { r.TenantId, r.BudgetId, r.RevisionNumber }).IsUnique();
        });

        modelBuilder.Entity<FinancialBudgetLine>(entity =>
        {
            entity.HasIndex(l => new { l.TenantId, l.RevisionId, l.Month, l.AccountId, l.CostCenterId });
        });

        modelBuilder.Entity<BudgetAlertPolicy>(entity =>
        {
            entity.HasIndex(p => new { p.TenantId, p.BudgetId });
        });

        modelBuilder.HasPostgresExtension("pgcrypto");

        if (_encryptionService != null)
        {
            var converter = new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<string?, string?>(
                v => _encryptionService.Encrypt(v),
                v => _encryptionService.Decrypt(v)
            );

            modelBuilder.Entity<Customer>(entity =>
            {
                entity.Property(c => c.Cpf).HasConversion(converter);
                entity.Property(c => c.Email).HasConversion(converter);
                entity.Property(c => c.Phone).HasConversion(converter);
                entity.Property(c => c.Notes).HasConversion(converter);
            });
        }
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasIndex(p => new { p.TenantId, p.Sku }).IsUnique();
            entity.ToTable(t => t.HasCheckConstraint("CK_Product_ProductType", "product_type IN ('frame', 'lens', 'contact_lens', 'accessory', 'service', 'assembled_glasses')"));
        });

        modelBuilder.Entity<Frame>(entity =>
        {
            entity.HasKey(f => f.ProductId);
            entity.HasOne(f => f.Product)
                .WithOne()
                .HasForeignKey<Frame>(f => f.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(f => new { f.TenantId, f.ManufacturerCode });

            entity.Property(f => f.EyeSize).HasPrecision(6, 2);
            entity.Property(f => f.Bridge).HasPrecision(6, 2);
            entity.Property(f => f.Temple).HasPrecision(6, 2);
            entity.Property(f => f.MeasureB).HasPrecision(6, 2);
            entity.Property(f => f.Ed).HasPrecision(6, 2);

            entity.HasOne(f => f.ShapeEntity).WithMany().HasForeignKey(f => f.ShapeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(f => f.GenderEntity).WithMany().HasForeignKey(f => f.GenderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(f => f.MountType).WithMany().HasForeignKey(f => f.MountTypeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(f => f.PrimaryColor).WithMany().HasForeignKey(f => f.PrimaryColorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Lens>(entity =>
        {
            entity.HasKey(l => l.ProductId);
            entity.HasOne(l => l.Product)
                .WithOne()
                .HasForeignKey<Lens>(l => l.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(l => l.ManufacturerEntity).WithMany().HasForeignKey(l => l.ManufacturerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(l => l.LineEntity).WithMany().HasForeignKey(l => l.LineId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(l => l.DesignEntity).WithMany().HasForeignKey(l => l.DesignId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(l => l.MaterialEntity).WithMany().HasForeignKey(l => l.MaterialId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(l => l.RefractiveIndex).WithMany().HasForeignKey(l => l.RefractiveIndexId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Prescription>(entity =>
        {
            entity.HasOne(p => p.Customer).WithMany().HasForeignKey(p => p.CustomerId);
            entity.HasOne(p => p.Doctor).WithMany().HasForeignKey(p => p.DoctorId);
        });

        modelBuilder.Entity<OpticalWorkOrder>(entity =>
        {
            entity.HasOne(o => o.Customer).WithMany().HasForeignKey(o => o.CustomerId);
            entity.HasOne(o => o.Prescription).WithMany().HasForeignKey(o => o.PrescriptionId).IsRequired(false).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(o => o.Sale).WithMany().HasForeignKey(o => o.SaleId);
            entity.HasOne(o => o.Laboratory).WithMany().HasForeignKey(o => o.LaboratoryId);
            entity.HasOne(o => o.AssembledProduct).WithMany().HasForeignKey(o => o.AssembledProductId);
            entity.HasIndex(o => o.TrackingCode).IsUnique();
        });

        modelBuilder.Entity<OpticalWorkOrderItem>(entity =>
        {
            entity.HasOne(i => i.OpticalWorkOrder).WithMany(o => o.Items).HasForeignKey(i => i.OpticalWorkOrderId);
            entity.HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId);
        });

        modelBuilder.Entity<OpticalWorkOrderStatusHistory>(entity =>
        {
            entity.HasOne(h => h.OpticalWorkOrder).WithMany().HasForeignKey(h => h.OpticalWorkOrderId);
        });

        modelBuilder.Entity<OpticalWorkOrderTimeline>(entity =>
        {
            entity.HasOne(t => t.OpticalWorkOrder).WithMany().HasForeignKey(t => t.OpticalWorkOrderId);
            entity.HasIndex(t => t.TenantId);
            entity.HasIndex(t => t.BranchId);
        });

        modelBuilder.Entity<CustomerPortalAccount>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            entity.HasIndex(x => new { x.TenantId, x.Email }).IsUnique();
            entity.HasIndex(x => x.PersonalQrCode).IsUnique();
        });

        modelBuilder.Entity<CustomerPortalRefreshToken>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.CustomerPortalAccount).WithMany().HasForeignKey(x => x.CustomerPortalAccountId);
            entity.HasIndex(x => x.TokenHash).IsUnique();
        });

        modelBuilder.Entity<WarrantyCertificate>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            entity.HasOne(x => x.Sale).WithMany().HasForeignKey(x => x.SaleId);
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<CustomerDependent>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.ResponsibleCustomer).WithMany().HasForeignKey(x => x.ResponsibleCustomerId);
            entity.HasOne(x => x.DependentCustomer).WithMany().HasForeignKey(x => x.DependentCustomerId);
            entity.HasIndex(x => new { x.TenantId, x.DependentCustomerId }).IsUnique();
        });

        modelBuilder.Entity<CommunicationTemplate>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasIndex(x => new { x.TenantId, x.EventType });
        });

        modelBuilder.Entity<CommunicationMessage>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            entity.HasIndex(x => new { x.TenantId, x.Status });
            entity.HasIndex(x => x.CorrelationId);
        });

        modelBuilder.Entity<CommunicationPreference>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            entity.HasIndex(x => new { x.TenantId, x.CustomerId }).IsUnique();
        });

        modelBuilder.Entity<CommunicationOutboxEvent>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasIndex(x => new { x.TenantId, x.Status });
        });

        modelBuilder.Entity<TenantCommunicationSettings>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasIndex(x => x.TenantId).IsUnique();
        });

        modelBuilder.Entity<CustomerAppointment>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            entity.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId);
            entity.HasOne(x => x.Doctor).WithMany().HasForeignKey(x => x.DoctorId);
            entity.HasIndex(x => new { x.TenantId, x.BranchId, x.ScheduledAt });
        });

        modelBuilder.Entity<PushSubscription>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.CustomerPortalAccount).WithMany().HasForeignKey(x => x.CustomerPortalAccountId);
            entity.HasIndex(x => new { x.TenantId, x.Endpoint }).IsUnique();
        });

        modelBuilder.Entity<CustomerSupportConversation>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            entity.HasOne(x => x.AssignedUser).WithMany().HasForeignKey(x => x.AssignedUserId);
            entity.HasIndex(x => new { x.TenantId, x.CustomerId });
        });

        modelBuilder.Entity<CustomerSupportMessage>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.Conversation).WithMany().HasForeignKey(x => x.ConversationId);
            entity.HasIndex(x => x.ConversationId);
        });

        modelBuilder.Entity<CommunicationDeadLetter>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.CommunicationMessage).WithMany().HasForeignKey(x => x.CommunicationMessageId);
            entity.HasIndex(x => new { x.TenantId, x.Status });
        });

        modelBuilder.Entity<ProviderHealthStatus>(entity =>
        {
            entity.HasIndex(x => x.ProviderName).IsUnique();
        });

        modelBuilder.Entity<DownloadAuditLog>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            entity.HasIndex(x => x.TenantId);
        });

        modelBuilder.Entity<LinkTracking>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.CommunicationMessage).WithMany().HasForeignKey(x => x.CommunicationMessageId);
            entity.HasIndex(x => x.TrackingToken).IsUnique();
        });

        modelBuilder.Entity<MessageAnalytics>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasIndex(x => new { x.TenantId, x.RecordedDate });
        });

        modelBuilder.Entity<CampaignApproval>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasIndex(x => new { x.TenantId, x.Status });
        });

        modelBuilder.Entity<SystemMetricLog>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasIndex(x => new { x.TenantId, x.MetricName });
        });

        modelBuilder.Entity<ObservabilitySettings>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasIndex(x => x.TenantId).IsUnique();
        });

        modelBuilder.Entity<SecuritySettings>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasIndex(x => x.TenantId).IsUnique();
        });

        modelBuilder.Entity<SecurityAuditEvent>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasIndex(x => new { x.TenantId, x.EventName });
        });

        modelBuilder.Entity<PilotFeatureFlag>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.EnabledForTenant);
            entity.HasIndex(x => new { x.EnabledForTenant, x.FeatureKey });
        });

        modelBuilder.Entity<InternalAdminUserPermission>(entity =>
        {
            entity.HasOne(x => x.InternalAdminUser)
                .WithMany(x => x.UserPermissions)
                .HasForeignKey(x => x.InternalAdminUserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(x => new { x.InternalAdminUserId, x.PermissionKey }).IsUnique();
        });

        modelBuilder.Entity<ChaosSimulationLog>(entity =>
        {
            entity.HasIndex(x => x.SimulatedComponent);
        });

        modelBuilder.Entity<TenantSubscription>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.SubscriptionPlan).WithMany().HasForeignKey(x => x.SubscriptionPlanId);
            entity.HasIndex(x => x.TenantId).IsUnique();
        });

        modelBuilder.Entity<TenantSubscriptionAddOn>(entity =>
        {
            entity.HasOne(x => x.TenantSubscription).WithMany().HasForeignKey(x => x.TenantSubscriptionId);
            entity.HasOne(x => x.SubscriptionAddOn).WithMany().HasForeignKey(x => x.SubscriptionAddOnId);
        });

        modelBuilder.Entity<SubscriptionInvoice>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasIndex(x => new { x.TenantId, x.Status });
            
            entity.Property(x => x.InvoiceNumber).HasMaxLength(100);
            entity.Property(x => x.BillingCycle).HasMaxLength(50);
            entity.Property(x => x.PixQrCode).HasColumnType("text");
        });

        modelBuilder.Entity<RepresentativeCommissionLog>(entity =>
        {
            entity.HasOne(x => x.PartnerRepresentative).WithMany().HasForeignKey(x => x.PartnerRepresentativeId);
            entity.HasOne(x => x.SubscriptionInvoice).WithMany().HasForeignKey(x => x.SubscriptionInvoiceId);
        });

        modelBuilder.Entity<ApiKey>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasIndex(x => x.KeyHash).IsUnique();
        });

        modelBuilder.Entity<WebhookSubscription>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasIndex(x => x.TenantId);
        });

        modelBuilder.Entity<WebhookDeliveryLog>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.WebhookSubscription).WithMany().HasForeignKey(x => x.WebhookSubscriptionId);
            entity.HasIndex(x => new { x.TenantId, x.IsSuccess });
        });

        modelBuilder.Entity<InstalledMarketplaceApp>(entity =>
        {
            entity.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId);
            entity.HasOne(x => x.MarketplaceApp).WithMany().HasForeignKey(x => x.MarketplaceAppId);
        });

        // Stage 2 model configurations
        modelBuilder.Entity<StockLocationBalance>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint("ck_stock_location_balance_physical_qty", "physical_qty >= 0"));
            entity.ToTable(t => t.HasCheckConstraint("ck_stock_location_balance_blocked_qty", "blocked_qty >= 0"));
            entity.ToTable(t => t.HasCheckConstraint("ck_stock_location_balance_blocked_physical", "blocked_qty <= physical_qty"));

            entity.HasIndex(x => new { x.TenantId, x.BranchId, x.WarehouseId, x.ProductId, x.ProductVariantId })
                .IsUnique()
                .HasFilter("product_variant_id IS NOT NULL");

            entity.HasIndex(x => new { x.TenantId, x.BranchId, x.WarehouseId, x.ProductId })
                .IsUnique()
                .HasFilter("product_variant_id IS NULL");
        });

        modelBuilder.Entity<PurchaseReceiptSequence>(entity =>
        {
            entity.HasKey(s => new { s.TenantId, s.BranchId, s.Year });
        });

        modelBuilder.Entity<PurchaseReceipt>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint("ck_purchase_receipt_volumes_count", "volumes_count >= 0"));
            
            entity.HasOne(r => r.SupplierInvoice)
                .WithMany()
                .HasForeignKey(r => r.SupplierInvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PurchaseReceiptItem>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint("ck_purchase_receipt_item_physically_received", "quantity_physically_received >= 0"));
            entity.ToTable(t => t.HasCheckConstraint("ck_purchase_receipt_item_in_stock_unit", "quantity_in_stock_unit >= 0"));
            entity.ToTable(t => t.HasCheckConstraint("ck_purchase_receipt_item_conversion_factor", "conversion_factor > 0"));
        });

        modelBuilder.Entity<PurchaseReceiptTolerancePolicy>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint("ck_purchase_receipt_tolerance_policy_tolerance_value", "tolerance_value >= 0"));
        });

        modelBuilder.Entity<FinancialBudgetRevision>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.BudgetId })
                .HasFilter("is_active = true")
                .IsUnique();
        });

        modelBuilder.Entity<FinancialForecastScenario>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.BranchId, x.FiscalYear, x.Code }).IsUnique();
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<FinancialForecastRevision>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.ScenarioId, x.RevisionNumber }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.ScenarioId })
                .HasFilter("is_active = true")
                .IsUnique();
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<TreasuryPositionSnapshot>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.BranchId, x.CutoffAt });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<TreasuryLiquidityPolicy>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.BranchId, x.BankAccountId, x.Scope });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<TreasuryLiquidityProjection>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.BranchId, x.ProjectionDate, x.Horizon });
        });

        modelBuilder.Entity<TreasuryTransferRecommendation>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.SourceAccountId, x.DestinationAccountId, x.Status });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<TreasuryStressScenario>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.Code });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<CustomerCreditProfile>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.CustomerId }).IsUnique();
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<CustomerCreditPolicy>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.BranchId, x.PolicyVersion });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<CustomerCreditLimitRevision>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.CustomerId, x.EffectiveAt });
        });

        modelBuilder.Entity<CustomerCreditScoreLog>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.CustomerId, x.EvaluatedAt });
        });

        modelBuilder.Entity<CustomerCreditReservation>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.CustomerId, x.Status });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<CollectionPolicy>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.BranchId, x.PolicyVersion });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<CollectionCase>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.CustomerId, x.Status });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<CollectionAction>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.CollectionCaseId, x.Status });
        });

        modelBuilder.Entity<PaymentPromise>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.CustomerId, x.Status });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<DebtRenegotiationAgreement>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.CustomerId, x.Status });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<CustomerClvProfile>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.CustomerId }).IsUnique();
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<CustomerClvSnapshot>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.CustomerId, x.CalculatedAt });
        });

        modelBuilder.Entity<CustomerLifecycleOpportunity>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.IdempotencyKey }).IsUnique();
            entity.HasIndex(x => new { x.TenantId, x.CustomerId, x.Status });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<LoyaltyRewardPolicy>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.PolicyName });
        });

        modelBuilder.Entity<CommercialPricingPolicy>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.BranchId, x.Priority });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<CommercialPricingPolicyRevision>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.PolicyId, x.RevisionVersion });
        });

        modelBuilder.Entity<PricingDecisionSnapshot>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.InputHash });
            entity.HasIndex(x => new { x.TenantId, x.CustomerId, x.EvaluatedAt });
            entity.Property(x => x.Version).IsConcurrencyToken();
        });



        modelBuilder.Entity<SaleProfitabilitySnapshot>(entity =>
        {
            entity.HasIndex(x => new { x.TenantId, x.SaleId }).IsUnique();
        });

        modelBuilder.ApplyConfiguration(new Infrastructure.Persistence.Configurations.PlatformCustomerGroupConfiguration());
        modelBuilder.ApplyConfiguration(new Infrastructure.Persistence.Configurations.PlatformLegalEntityConfiguration());
        modelBuilder.ApplyConfiguration(new Infrastructure.Persistence.Configurations.SaasContractConfiguration());
        modelBuilder.ApplyConfiguration(new Infrastructure.Persistence.Configurations.BranchSubscriptionConfiguration());
        modelBuilder.ApplyConfiguration(new Infrastructure.Persistence.Configurations.SubscriptionScheduledChangeConfiguration());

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
                if (entityType.IsOwned() && property.IsPrimaryKey())
                {
                    property.SetColumnName("id");
                    continue;
                }

                var storeObject = StoreObjectIdentifier.Table(entityType.GetTableName()!, entityType.GetSchema());
                var current = property.GetColumnName(storeObject);
                if (!string.IsNullOrWhiteSpace(current))
                {
                    property.SetColumnName(ToSnakeCase(current));
                }
            }

        }
    }
    

    // Returns & Exchanges
    public DbSet<Return> Returns => Set<Return>();
    public DbSet<ReturnItem> ReturnItems => Set<ReturnItem>();
    public DbSet<ReturnEventLog> ReturnEventLogs => Set<ReturnEventLog>();
    public DbSet<ReturnSequence> ReturnSequences => Set<ReturnSequence>();
    
    // New Commissions Module
    public DbSet<CommissionRule> CommissionRules => Set<CommissionRule>();
    public DbSet<CommissionEntry> CommissionEntries => Set<CommissionEntry>();
    public DbSet<CommissionAdjustment> CommissionAdjustments => Set<CommissionAdjustment>();
    public DbSet<CommissionSettlement> CommissionSettlements => Set<CommissionSettlement>();
    
    // New Sales Goals Module
    public DbSet<SalesGoal> SalesGoals => Set<SalesGoal>();
    public DbSet<SalesGoalEventLog> SalesGoalEventLogs => Set<SalesGoalEventLog>();
    
    // New Conventions Module
    public DbSet<ConventionRule> ConventionRules => Set<ConventionRule>();
    public DbSet<ConventionMember> ConventionMembers => Set<ConventionMember>();
    public DbSet<ConventionUsage> ConventionUsages => Set<ConventionUsage>();
    public DbSet<ConventionEventLog> ConventionEventLogs => Set<ConventionEventLog>();

    // New Gift Cards Module
    public DbSet<GiftCard> GiftCards => Set<GiftCard>();
    public DbSet<GiftCardTransaction> GiftCardTransactions => Set<GiftCardTransaction>();

    public override int SaveChanges()
    {
        PreventAuditChanges();
        EnforceTenantWriteGuard();
        UpdateCustomerHashes();
        return base.SaveChanges();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        PreventAuditChanges();
        EnforceTenantWriteGuard();
        UpdateCustomerHashes();
        return await base.SaveChangesAsync(cancellationToken);
    }

    private void EnforceTenantWriteGuard()
    {
        if (_currentTenant == null || !_currentTenant.IsAuthenticated || !_currentTenant.TenantId.HasValue || _currentTenant.TenantId.Value == Guid.Empty)
        {
            return;
        }

        var activeTenantId = _currentTenant.TenantId.Value;

        var entries = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified || e.State == EntityState.Deleted);
        foreach (var entry in entries)
        {
            if (entry.Entity is not ITenantScopedEntity tenantScoped) continue;

            var originalTenantId = entry.State == EntityState.Added
                ? tenantScoped.TenantId
                : (Guid)entry.Property(nameof(ITenantScopedEntity.TenantId)).OriginalValue!;

            if (tenantScoped.TenantId != activeTenantId || originalTenantId != activeTenantId)
            {
                throw new InvalidOperationException($"TENANT_WRITE_VIOLATION: Entidade '{entry.Entity.GetType().Name}' fora do tenant ativo.");
            }
        }
    }

    private void PreventAuditChanges()
    {
        var blockedEntries = ChangeTracker.Entries<AuditEvent>()
            .Where(e => e.State == EntityState.Modified || e.State == EntityState.Deleted);

        if (blockedEntries.Any())
        {
            throw new InvalidOperationException("Auditoria imutável: logs de auditoria não podem ser modificados ou deletados.");
        }

        var blockedMigrationAudits = ChangeTracker.Entries()
            .Where(e => (e.Entity is MigrationAuditEvent || e.Entity is MigrationJobStateHistory || e.Entity is MigrationApproval || e.Entity is MigrationApprovalInvalidation) &&
                        (e.State == EntityState.Modified || e.State == EntityState.Deleted));

        if (blockedMigrationAudits.Any())
        {
            throw new InvalidOperationException("Auditoria imutável: logs e aprovações de migração não podem ser modificados ou deletados.");
        }

        var blockedGiftCardLedger = ChangeTracker.Entries<GiftCardTransaction>()
            .Where(e => e.State == EntityState.Modified || e.State == EntityState.Deleted);

        if (blockedGiftCardLedger.Any())
        {
            throw new InvalidOperationException("Razão imutável: transações financeiras de vale-presente (gift_card_transactions) não podem ser alteradas ou excluídas.");
        }
    }

    private void UpdateCustomerHashes()
    {
        if (_encryptionService == null) return;

        var entries = ChangeTracker.Entries<Customer>()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            var customer = entry.Entity;
            customer.CpfHash = _encryptionService.HashNormalized(customer.Cpf);
            customer.EmailNormalizedHash = _encryptionService.HashNormalized(customer.Email);
            customer.PhoneNormalizedHash = _encryptionService.HashNormalized(customer.Phone);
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

