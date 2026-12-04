namespace OticaSaas.Api.Security;

/// <summary>
/// Constantes canônicas fortemente tipadas para todas as 142 PermissionKeys do ERP Ótica SaaS.
/// </summary>
public static class Permissions
{
    public static class Dashboard
    {
        public const string View = "dashboard.view";
        public const string KpiSalesCountView = "dashboard.kpi.sales_count.view";
        public const string KpiRevenueView = "dashboard.kpi.revenue.view";
        public const string KpiAverageTicketView = "dashboard.kpi.average_ticket.view";
        public const string KpiCanceledCountView = "dashboard.kpi.canceled_count.view";
        public const string KpiCanceledAmountView = "dashboard.kpi.canceled_amount.view";
        public const string KpiReceivedTodayView = "dashboard.kpi.received_today.view";
        public const string KpiCashBalanceView = "dashboard.kpi.cash_balance.view";
        public const string KpiExpectedBalanceView = "dashboard.kpi.expected_balance.view";
        public const string KpiDelinquencyAmountView = "dashboard.kpi.delinquency_amount.view";
        public const string KpiDelinquentCountView = "dashboard.kpi.delinquent_count.view";
        public const string KpiLowStockView = "dashboard.kpi.low_stock.view";
        public const string KpiCriticalStockView = "dashboard.kpi.critical_stock.view";
        public const string KpiNoTurnoverView = "dashboard.kpi.no_turnover.view";
        public const string KpiStockValueView = "dashboard.kpi.stock_value.view";
        public const string KpiActiveCustomersView = "dashboard.kpi.active_customers.view";
        public const string KpiVipCustomersView = "dashboard.kpi.vip_customers.view";
        public const string ChartSalesTrendView = "dashboard.chart.sales_trend.view";
        public const string ChartCashFlowView = "dashboard.chart.cash_flow.view";
        public const string WidgetBirthdaysView = "dashboard.widget.birthdays.view";
        public const string Export = "dashboard.export";
    }

    public static class Customers
    {
        public const string View = "customers.view";
        public const string Create = "customers.create";
        public const string Edit = "customers.edit";
        public const string Delete = "customers.delete";
        public const string FinancialView = "customers.financial.view";
        public const string CreditLimitEdit = "customers.credit_limit.edit";
        public const string Block = "customers.block";
        public const string Export = "customers.export";
        public const string SensitiveDataView = "customers.sensitive_data.view";
        public const string TagsManage = "customers.tags.manage";
        public const string AgreementsView = "customers.agreements.view";
        public const string GroupsView = "customers.groups.view";
        public const string AppointmentsView = "customers.appointments.view";
    }

    public static class Sales
    {
        public const string View = "sales.view";
        public const string Create = "sales.create";
        public const string Complete = "sales.complete";
        public const string DiscountApply = "sales.discount.apply";
        public const string DiscountOverride = "sales.discount.override";
        public const string CostView = "sales.cost.view";
        public const string Cancel = "sales.cancel";
        public const string Reopen = "sales.reopen";
        public const string SellerChange = "sales.seller.change";
        public const string PriceOverride = "sales.price.override";
        public const string Print = "sales.print";
        public const string GoalsView = "sales.goals.view";
        public const string GoalsManage = "sales.goals.manage";
    }

    public static class Cash
    {
        public const string Access = "cash.access";
        public const string SessionView = "cash.session.view";
        public const string SessionOpen = "cash.session.open";
        public const string SessionClose = "cash.session.close";
        public const string SessionCloseOthers = "cash.session.close_others";
        public const string BalanceView = "cash.balance.view";
        public const string WithdrawCreate = "cash.withdraw.create";
        public const string SupplyCreate = "cash.supply.create";
        public const string MovementCancel = "cash.movement.cancel";
        public const string ReportsView = "cash.reports.view";
    }

    public static class OS
    {
        public const string View = "os.view";
        public const string Create = "os.create";
        public const string Edit = "os.edit";
        public const string LabManage = "os.lab.manage";
        public const string InspectionExecute = "os.inspection.execute";
        public const string Deliver = "os.deliver";
        public const string Cancel = "os.cancel";
        public const string CostView = "os.cost.view";
        public const string Print = "os.print";
    }

    public static class Quotes
    {
        public const string View = "quotes.view";
        public const string Create = "quotes.create";
        public const string Edit = "quotes.edit";
        public const string Delete = "quotes.delete";
    }

    public static class Returns
    {
        public const string View = "returns.view";
        public const string Create = "returns.create";
        public const string Process = "returns.process";
        public const string Cancel = "returns.cancel";
    }

    public static class Stock
    {
        public const string View = "stock.view";
        public const string CostView = "stock.cost.view";
        public const string AdjustmentCreate = "stock.adjustment.create";
        public const string AdjustmentApprove = "stock.adjustment.approve";
        public const string TransferCreate = "stock.transfer.create";
        public const string TransferReceive = "stock.transfer.receive";
        public const string InventoryView = "stock.inventory.view";
        public const string InventoryStart = "stock.inventory.start";
        public const string InventoryCount = "stock.inventory.count";
        public const string InventorySubmit = "stock.inventory.submit";
        public const string InventoryApprove = "stock.inventory.approve";
        public const string InventoryPost = "stock.inventory.post";
        public const string InventoryCancel = "stock.inventory.cancel";
        public const string AlertsView = "stock.alerts.view";
    }

    public static class Purchases
    {
        public const string View = "purchases.view";
        public const string Create = "purchases.create";
        public const string Approve = "purchases.approve";
        public const string Cancel = "purchases.cancel";
        public const string NfeImport = "purchases.nfe.import";
        public const string ReconciliationManage = "purchases.reconciliation.manage";
    }

    public static class Suppliers
    {
        public const string View = "suppliers.view";
        public const string Manage = "suppliers.manage";
    }

    public static class Finance
    {
        public const string DashboardView = "finance.dashboard.view";
        public const string ReceivablesView = "finance.receivables.view";
        public const string ReceivablesSettle = "finance.receivables.settle";
        public const string ReceivablesReverse = "finance.receivables.reverse";
        public const string ReceivablesRenegotiate = "finance.receivables.renegotiate";
        public const string PayablesView = "finance.payables.view";
        public const string PayablesCreate = "finance.payables.create";
        public const string PayablesSettle = "finance.payables.settle";
        public const string PayablesReverse = "finance.payables.reverse";
        public const string DreView = "finance.dre.view";
        public const string DreViewAllBranches = "finance.dre.view_all_branches";
        public const string CashflowView = "finance.cashflow.view";
        public const string ReconciliationManage = "finance.reconciliation.manage";
        public const string PeriodCloseManage = "finance.period_close.manage";
    }

    public static class Fiscal
    {
        public const string DocumentsView = "fiscal.documents.view";
        public const string DocumentIssue = "fiscal.document.issue";
        public const string DocumentCancel = "fiscal.document.cancel";
        public const string DocumentCce = "fiscal.document.cce";
        public const string XmlDownload = "fiscal.xml.download";
        public const string InutilizationManage = "fiscal.inutilization.manage";
        public const string SettingsManage = "fiscal.settings.manage";
    }

    public static class Reports
    {
        public const string SalesView = "reports.sales.view";
        public const string SalesExport = "reports.sales.export";
        public const string FinancialView = "reports.financial.view";
        public const string FinancialExport = "reports.financial.export";
        public const string ProfitView = "reports.profit.view";
        public const string StockView = "reports.stock.view";
        public const string OsView = "reports.os.view";
        public const string CommissionsView = "reports.commissions.view";
    }

    public static class Products
    {
        public const string View = "products.view";
        public const string Create = "products.create";
        public const string Edit = "products.edit";
        public const string Delete = "products.delete";
        public const string CategoriesManage = "products.categories.manage";
        public const string FramesView = "products.frames.view";
        public const string LensesView = "products.lenses.view";
    }

    public static class Pricing
    {
        public const string TablesView = "pricing.tables.view";
        public const string TablesManage = "pricing.tables.manage";
        public const string Manage = "pricing.manage";
    }

    public static class Admin
    {
        public const string Access = "admin.access";
        public const string UsersView = "admin.users.view";
        public const string UsersManage = "admin.users.manage";
        public const string UsersDisable = "admin.users.disable";
        public const string GroupsView = "admin.groups.view";
        public const string GroupsManage = "admin.groups.manage";
        public const string PermissionsView = "admin.permissions.view";
        public const string PermissionsManage = "admin.permissions.manage";
        public const string AuditView = "admin.audit.view";
        public const string CompanyManage = "admin.company.manage";
        public const string BranchesManage = "admin.branches.manage";
        public const string IntegrationsManage = "admin.integrations.manage";
        public const string BackupManage = "admin.backup.manage";
    }

    public static class Doctors
    {
        public const string View = "doctors.view";
        public const string Manage = "doctors.manage";
    }

    public static class Laboratories
    {
        public const string View = "laboratories.view";
        public const string Manage = "laboratories.manage";
    }

    public static class Commissions
    {
        public const string View = "commissions.view";
        public const string Settle = "commissions.settle";
    }
}
