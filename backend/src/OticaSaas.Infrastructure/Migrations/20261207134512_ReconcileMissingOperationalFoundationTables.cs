using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReconcileMissingOperationalFoundationTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(""""
CREATE TABLE IF NOT EXISTS collection_cases (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    branch_id uuid,
    total_outstanding numeric NOT NULL,
    total_overdue numeric NOT NULL,
    oldest_overdue_days integer NOT NULL,
    status integer NOT NULL,
    assigned_collector_user_id text,
    next_action_at timestamp with time zone,
    last_action_at timestamp with time zone,
    has_active_promise boolean NOT NULL,
    version integer NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    CONSTRAINT "PK_collection_cases" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS collection_policies (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid,
    policy_name text NOT NULL,
    policy_version text NOT NULL,
    promise_grace_days integer NOT NULL,
    default_promise_suppression integer NOT NULL,
    is_active boolean NOT NULL,
    version integer NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_collection_policies" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS commercial_pricing_policies (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid,
    policy_name text NOT NULL,
    policy_version text NOT NULL,
    scope integer NOT NULL,
    priority integer NOT NULL,
    minimum_contribution_percent numeric NOT NULL,
    minimum_contribution_amount numeric NOT NULL,
    maximum_automatic_discount_percent numeric NOT NULL,
    maximum_automatic_discount_amount numeric NOT NULL,
    allow_below_cost boolean NOT NULL,
    requires_approval_below_margin boolean NOT NULL,
    is_active boolean NOT NULL,
    version bytea NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_commercial_pricing_policies" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS customer_clv_profiles (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    historical_net_contribution numeric NOT NULL,
    projected_clv numeric NOT NULL,
    rfm_recency_score integer NOT NULL,
    rfm_frequency_score integer NOT NULL,
    rfm_monetary_score integer NOT NULL,
    segment integer NOT NULL,
    net_profit_margin_percent numeric NOT NULL,
    confidence_level integer NOT NULL,
    last_calculated_at timestamp with time zone NOT NULL,
    version integer NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    CONSTRAINT "PK_customer_clv_profiles" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS customer_credit_policies (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid,
    policy_name text NOT NULL,
    policy_version text NOT NULL,
    effective_from timestamp with time zone NOT NULL,
    effective_to timestamp with time zone,
    max_overdue_days_before_block integer NOT NULL,
    max_overdue_amount_before_block numeric NOT NULL,
    max_utilization_percent numeric NOT NULL,
    min_score_for_automatic_approval integer NOT NULL,
    manual_review_score_threshold integer NOT NULL,
    default_credit_limit numeric NOT NULL,
    maximum_automatic_limit numeric NOT NULL,
    review_interval_days integer NOT NULL,
    allow_exception_request boolean NOT NULL,
    priority_order integer NOT NULL,
    is_active boolean NOT NULL,
    version bytea NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_customer_credit_policies" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS customer_credit_profiles (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    approved_credit_limit numeric NOT NULL,
    cached_current_exposure numeric NOT NULL,
    cached_reserved_exposure numeric NOT NULL,
    score integer NOT NULL,
    model_version text NOT NULL,
    risk_class integer NOT NULL,
    status integer NOT NULL,
    last_evaluated_at timestamp with time zone,
    next_review_due_date timestamp with time zone,
    version bytea NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    CONSTRAINT "PK_customer_credit_profiles" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS customer_segmentation_policies (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    policy_name text NOT NULL,
    policy_version text NOT NULL,
    method integer NOT NULL,
    is_active boolean NOT NULL,
    version bytea NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_customer_segmentation_policies" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS financial_budgets (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid,
    fiscal_year integer NOT NULL,
    title text NOT NULL,
    description text,
    status integer NOT NULL,
    version bytea NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    CONSTRAINT "PK_financial_budgets" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS financial_forecast_scenarios (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid,
    fiscal_year integer NOT NULL,
    code text NOT NULL,
    title text NOT NULL,
    description text,
    scenario_type integer NOT NULL,
    horizon_mode integer NOT NULL,
    horizon_start date NOT NULL,
    horizon_end date NOT NULL,
    version bytea NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    CONSTRAINT "PK_financial_forecast_scenarios" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS loyalty_reward_policies (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    policy_name text NOT NULL,
    minimum_historical_contribution numeric NOT NULL,
    minimum_net_margin_percent numeric NOT NULL,
    max_overdue_amount_allowed numeric NOT NULL,
    max_discount_percent_granted numeric NOT NULL,
    is_active boolean NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_loyalty_reward_policies" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS migration_approval_invalidations (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_job_id uuid NOT NULL,
    previous_plan_hash text NOT NULL,
    new_plan_hash text NOT NULL,
    reason text NOT NULL,
    invalidated_by_user_id uuid NOT NULL,
    correlation_id uuid,
    invalidated_at timestamp with time zone NOT NULL DEFAULT (now()),
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_migration_approval_invalidations" PRIMARY KEY (id),
    CONSTRAINT "FK_migration_approval_invalidations_migration_jobs_migration_j~" FOREIGN KEY (migration_job_id) REFERENCES migration_jobs (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS migration_approvals (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_job_id uuid NOT NULL,
    plan_hash text NOT NULL,
    approver_user_id uuid NOT NULL,
    approver_role text NOT NULL,
    decision text NOT NULL,
    justification text,
    approved_at timestamp with time zone NOT NULL DEFAULT (now()),
    authentication_context text,
    ip_address text,
    user_agent text,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_migration_approvals" PRIMARY KEY (id),
    CONSTRAINT "FK_migration_approvals_migration_jobs_migration_job_id" FOREIGN KEY (migration_job_id) REFERENCES migration_jobs (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS migration_audit_events (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_job_id uuid NOT NULL,
    event_name text NOT NULL,
    description text NOT NULL,
    performed_by_user_id uuid NOT NULL,
    performed_at timestamp with time zone NOT NULL DEFAULT (now()),
    ip_address text,
    user_agent text,
    details_json text,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_migration_audit_events" PRIMARY KEY (id),
    CONSTRAINT "FK_migration_audit_events_migration_jobs_migration_job_id" FOREIGN KEY (migration_job_id) REFERENCES migration_jobs (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS migration_job_state_histories (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_job_id uuid NOT NULL,
    old_state text NOT NULL,
    new_state text NOT NULL,
    reason text,
    transitioned_at timestamp with time zone NOT NULL DEFAULT (now()),
    transitioned_by_user_id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_migration_job_state_histories" PRIMARY KEY (id),
    CONSTRAINT "FK_migration_job_state_histories_migration_jobs_migration_job_~" FOREIGN KEY (migration_job_id) REFERENCES migration_jobs (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS migration_rollback_conflicts (
    id uuid NOT NULL DEFAULT (gen_random_uuid()),
    migration_job_id uuid NOT NULL,
    source_table_name text NOT NULL,
    source_primary_key text NOT NULL,
    target_record_id text NOT NULL,
    conflict_details text NOT NULL,
    detected_at timestamp with time zone NOT NULL,
    tenant_id uuid NOT NULL,
    CONSTRAINT "PK_migration_rollback_conflicts" PRIMARY KEY (id),
    CONSTRAINT "FK_migration_rollback_conflicts_migration_jobs_migration_job_id" FOREIGN KEY (migration_job_id) REFERENCES migration_jobs (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS pricing_decision_snapshots (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    sale_draft_id uuid,
    customer_id uuid NOT NULL,
    policy_revision_id uuid NOT NULL,
    snapshot_type integer NOT NULL,
    decision integer NOT NULL,
    reason_code integer NOT NULL,
    gross_list_price numeric NOT NULL,
    commercial_discount_amount numeric NOT NULL,
    net_selling_price numeric NOT NULL,
    estimated_cost_basis numeric NOT NULL,
    estimated_taxes numeric NOT NULL,
    estimated_commission numeric NOT NULL,
    estimated_payment_costs numeric NOT NULL,
    projected_contribution_amount numeric NOT NULL,
    projected_margin_percent numeric NOT NULL,
    maximum_allowed_discount_amount numeric NOT NULL,
    maximum_allowed_discount_percent numeric NOT NULL,
    input_hash text NOT NULL,
    approval_request_id uuid,
    evaluated_at timestamp with time zone NOT NULL,
    version bytea NOT NULL,
    CONSTRAINT "PK_pricing_decision_snapshots" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS sale_profitability_snapshots (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    sale_id uuid NOT NULL,
    pricing_decision_snapshot_id uuid NOT NULL,
    realized_net_selling_price numeric NOT NULL,
    realized_historical_cogs numeric NOT NULL,
    realized_taxes numeric NOT NULL,
    realized_commission numeric NOT NULL,
    realized_payment_costs numeric NOT NULL,
    realized_contribution_amount numeric NOT NULL,
    realized_margin_percent numeric NOT NULL,
    margin_variance_amount numeric NOT NULL,
    margin_variance_percent numeric NOT NULL,
    finalized_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_sale_profitability_snapshots" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS treasury_liquidity_policies (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid,
    bank_account_id uuid,
    policy_name text NOT NULL,
    scope integer NOT NULL,
    calculation_type integer NOT NULL,
    minimum_cash_amount numeric NOT NULL,
    warning_buffer_amount numeric NOT NULL,
    critical_buffer_amount numeric NOT NULL,
    obligation_percentage numeric,
    obligation_lookahead_days integer,
    priority_order integer NOT NULL,
    is_active boolean NOT NULL,
    version bytea NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone,
    CONSTRAINT "PK_treasury_liquidity_policies" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS treasury_position_snapshots (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid,
    cutoff_at timestamp with time zone NOT NULL,
    total_bank_balance numeric NOT NULL,
    total_physical_cash_balance numeric NOT NULL,
    total_immediate_availability numeric NOT NULL,
    data_hash text NOT NULL,
    version bytea NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_treasury_position_snapshots" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS treasury_stress_scenarios (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid,
    code text NOT NULL,
    title text NOT NULL,
    description text,
    acquirer_retention_shock_percent numeric NOT NULL,
    additional_delinquency_shock_percent numeric NOT NULL,
    expense_acceleration_percent numeric NOT NULL,
    is_saved_scenario boolean NOT NULL,
    version bytea NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_treasury_stress_scenarios" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS treasury_transfer_recommendations (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    source_account_id uuid NOT NULL,
    destination_account_id uuid NOT NULL,
    source_branch_id uuid,
    destination_branch_id uuid,
    recommended_amount numeric NOT NULL,
    expected_impact_date date NOT NULL,
    reason_code text NOT NULL,
    explanation text NOT NULL,
    projected_deficit_before numeric NOT NULL,
    projected_deficit_after numeric NOT NULL,
    recommendation_score numeric NOT NULL,
    status integer NOT NULL,
    generated_at timestamp with time zone NOT NULL,
    reviewed_at timestamp with time zone,
    reviewed_by_user_id text,
    version bytea NOT NULL,
    CONSTRAINT "PK_treasury_transfer_recommendations" PRIMARY KEY (id)
);

CREATE TABLE IF NOT EXISTS budget_alert_policies (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    budget_id uuid NOT NULL,
    account_id uuid,
    cost_center_id uuid,
    evaluation_basis integer NOT NULL,
    threshold_percentage numeric NOT NULL,
    severity integer NOT NULL,
    direction integer NOT NULL,
    is_active boolean NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_budget_alert_policies" PRIMARY KEY (id),
    CONSTRAINT "FK_budget_alert_policies_financial_budgets_budget_id" FOREIGN KEY (budget_id) REFERENCES financial_budgets (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS collection_actions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    collection_case_id uuid NOT NULL,
    receivable_id uuid,
    action_definition_id uuid NOT NULL,
    action_type integer NOT NULL,
    status integer NOT NULL,
    idempotency_key text NOT NULL,
    decided_at timestamp with time zone NOT NULL,
    executed_at timestamp with time zone,
    CONSTRAINT "PK_collection_actions" PRIMARY KEY (id),
    CONSTRAINT "FK_collection_actions_collection_cases_collection_case_id" FOREIGN KEY (collection_case_id) REFERENCES collection_cases (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS collection_case_receivables (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    collection_case_id uuid NOT NULL,
    receivable_id uuid NOT NULL,
    outstanding_amount numeric NOT NULL,
    due_date date NOT NULL,
    CONSTRAINT "PK_collection_case_receivables" PRIMARY KEY (id),
    CONSTRAINT "FK_collection_case_receivables_collection_cases_collection_cas~" FOREIGN KEY (collection_case_id) REFERENCES collection_cases (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS collection_rules (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    collection_policy_id uuid NOT NULL,
    offset_days integer NOT NULL,
    rule_name text NOT NULL,
    is_active boolean NOT NULL,
    CONSTRAINT "PK_collection_rules" PRIMARY KEY (id),
    CONSTRAINT "FK_collection_rules_collection_policies_collection_policy_id" FOREIGN KEY (collection_policy_id) REFERENCES collection_policies (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS commercial_pricing_policy_revisions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    policy_id uuid NOT NULL,
    revision_version text NOT NULL,
    configuration_json text NOT NULL,
    effective_from timestamp with time zone NOT NULL,
    effective_to timestamp with time zone,
    CONSTRAINT "PK_commercial_pricing_policy_revisions" PRIMARY KEY (id),
    CONSTRAINT "FK_commercial_pricing_policy_revisions_commercial_pricing_poli~" FOREIGN KEY (policy_id) REFERENCES commercial_pricing_policies (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS customer_clv_snapshots (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    clv_profile_id uuid NOT NULL,
    historical_net_contribution numeric NOT NULL,
    projected_clv numeric NOT NULL,
    rfm_recency_score integer NOT NULL,
    rfm_frequency_score integer NOT NULL,
    rfm_monetary_score integer NOT NULL,
    segment integer NOT NULL,
    calculation_version text NOT NULL,
    inputs_snapshot_json text NOT NULL,
    data_hash text NOT NULL,
    calculated_at timestamp with time zone NOT NULL,
    data_cutoff_at timestamp with time zone NOT NULL,
    profile_id uuid,
    CONSTRAINT "PK_customer_clv_snapshots" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_clv_snapshots_customer_clv_profiles_profile_id" FOREIGN KEY (profile_id) REFERENCES customer_clv_profiles (id)
);

CREATE TABLE IF NOT EXISTS customer_credit_limit_revisions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    credit_profile_id uuid NOT NULL,
    previous_limit numeric NOT NULL,
    new_limit numeric NOT NULL,
    change_reason text NOT NULL,
    origin text NOT NULL,
    approval_request_id uuid,
    approved_by_user_id text,
    effective_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_customer_credit_limit_revisions" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_credit_limit_revisions_customer_credit_profiles_cr~" FOREIGN KEY (credit_profile_id) REFERENCES customer_credit_profiles (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS customer_credit_reservations (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    branch_id uuid,
    credit_profile_id uuid NOT NULL,
    sale_draft_id text NOT NULL,
    idempotency_key text NOT NULL,
    reserved_amount numeric NOT NULL,
    status integer NOT NULL,
    reserved_at timestamp with time zone NOT NULL,
    expires_at timestamp with time zone NOT NULL,
    converted_at timestamp with time zone,
    released_at timestamp with time zone,
    converted_receivable_id uuid,
    approval_request_id uuid,
    version bytea NOT NULL,
    CONSTRAINT "PK_customer_credit_reservations" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_credit_reservations_customer_credit_profiles_credi~" FOREIGN KEY (credit_profile_id) REFERENCES customer_credit_profiles (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS customer_credit_score_logs (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    credit_profile_id uuid NOT NULL,
    previous_score integer NOT NULL,
    new_score integer NOT NULL,
    risk_class integer NOT NULL,
    model_version text NOT NULL,
    inputs_snapshot_json text NOT NULL,
    factors_json text NOT NULL,
    evaluation_reason text NOT NULL,
    evaluated_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_customer_credit_score_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_credit_score_logs_customer_credit_profiles_credit_~" FOREIGN KEY (credit_profile_id) REFERENCES customer_credit_profiles (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS customer_lifecycle_opportunities (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    clv_profile_id uuid NOT NULL,
    opportunity_type integer NOT NULL,
    status integer NOT NULL,
    priority_score integer NOT NULL,
    source_entity_id text NOT NULL,
    idempotency_key text NOT NULL,
    assigned_to_user_id text,
    detected_at timestamp with time zone NOT NULL,
    recommended_action_at timestamp with time zone NOT NULL,
    expires_at timestamp with time zone,
    contacted_at timestamp with time zone,
    converted_sale_id uuid,
    converted_revenue_amount numeric,
    converted_at timestamp with time zone,
    dismiss_reason text,
    version bytea NOT NULL,
    profile_id uuid,
    CONSTRAINT "PK_customer_lifecycle_opportunities" PRIMARY KEY (id),
    CONSTRAINT "FK_customer_lifecycle_opportunities_customer_clv_profiles_prof~" FOREIGN KEY (profile_id) REFERENCES customer_clv_profiles (id)
);

CREATE TABLE IF NOT EXISTS debt_renegotiation_agreements (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    collection_case_id uuid NOT NULL,
    original_principal numeric NOT NULL,
    original_interest numeric NOT NULL,
    original_penalty numeric NOT NULL,
    negotiated_discount numeric NOT NULL,
    negotiated_total numeric NOT NULL,
    down_payment_amount numeric NOT NULL,
    number_of_installments integer NOT NULL,
    first_due_date date NOT NULL,
    status integer NOT NULL,
    approval_request_id uuid,
    calculation_snapshot_json text NOT NULL,
    version integer NOT NULL,
    created_at timestamp with time zone NOT NULL,
    approved_at timestamp with time zone,
    executed_at timestamp with time zone,
    CONSTRAINT "PK_debt_renegotiation_agreements" PRIMARY KEY (id),
    CONSTRAINT "FK_debt_renegotiation_agreements_collection_cases_collection_c~" FOREIGN KEY (collection_case_id) REFERENCES collection_cases (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS financial_budget_revisions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    budget_id uuid NOT NULL,
    revision_number integer NOT NULL,
    title text NOT NULL,
    change_reason text,
    status integer NOT NULL,
    is_active boolean NOT NULL,
    created_by_user_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    approved_by_user_id uuid,
    approved_at timestamp with time zone,
    snapshot_json text,
    version bytea NOT NULL,
    CONSTRAINT "PK_financial_budget_revisions" PRIMARY KEY (id),
    CONSTRAINT "FK_financial_budget_revisions_financial_budgets_budget_id" FOREIGN KEY (budget_id) REFERENCES financial_budgets (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS financial_forecast_revisions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    scenario_id uuid NOT NULL,
    revision_number integer NOT NULL,
    title text NOT NULL,
    change_reason text,
    status integer NOT NULL,
    is_active boolean NOT NULL,
    baseline_budget_revision_id uuid,
    baseline_cutoff_at timestamp with time zone NOT NULL,
    baseline_data_hash text NOT NULL,
    generated_at timestamp with time zone NOT NULL,
    version bytea NOT NULL,
    created_at timestamp with time zone NOT NULL,
    approved_at timestamp with time zone,
    approved_by_user_id text,
    CONSTRAINT "PK_financial_forecast_revisions" PRIMARY KEY (id),
    CONSTRAINT "FK_financial_forecast_revisions_financial_forecast_scenarios_s~" FOREIGN KEY (scenario_id) REFERENCES financial_forecast_scenarios (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS payment_promises (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    customer_id uuid NOT NULL,
    collection_case_id uuid NOT NULL,
    original_outstanding_amount numeric NOT NULL,
    promised_amount numeric NOT NULL,
    promised_date date NOT NULL,
    status integer NOT NULL,
    suppression_level integer NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by_user_id text NOT NULL,
    honored_at timestamp with time zone,
    broken_at timestamp with time zone,
    cancellation_reason text,
    version integer NOT NULL,
    CONSTRAINT "PK_payment_promises" PRIMARY KEY (id),
    CONSTRAINT "FK_payment_promises_collection_cases_collection_case_id" FOREIGN KEY (collection_case_id) REFERENCES collection_cases (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS pricing_cost_basis_snapshots (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    pricing_decision_snapshot_id uuid NOT NULL,
    line_type integer NOT NULL,
    item_id text NOT NULL,
    item_description text NOT NULL,
    unit_gross_price numeric NOT NULL,
    allocated_discount_amount numeric NOT NULL,
    unit_net_price numeric NOT NULL,
    unit_cost_basis numeric NOT NULL,
    cost_basis_type integer NOT NULL,
    CONSTRAINT "PK_pricing_cost_basis_snapshots" PRIMARY KEY (id),
    CONSTRAINT "FK_pricing_cost_basis_snapshots_pricing_decision_snapshots_pri~" FOREIGN KEY (pricing_decision_snapshot_id) REFERENCES pricing_decision_snapshots (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS product_pricing_rules (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    commercial_pricing_policy_id uuid NOT NULL,
    scope integer NOT NULL,
    target_entity_id text NOT NULL,
    line_type integer NOT NULL,
    target_markup_percent numeric NOT NULL,
    minimum_margin_percent numeric NOT NULL,
    max_discount_percent numeric NOT NULL,
    CONSTRAINT "PK_product_pricing_rules" PRIMARY KEY (id),
    CONSTRAINT "FK_product_pricing_rules_commercial_pricing_policies_commercia~" FOREIGN KEY (commercial_pricing_policy_id) REFERENCES commercial_pricing_policies (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS rfm_segment_rules (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    segmentation_policy_id uuid NOT NULL,
    min_recency_score integer NOT NULL,
    max_recency_score integer NOT NULL,
    min_frequency_score integer NOT NULL,
    max_frequency_score integer NOT NULL,
    min_monetary_score integer NOT NULL,
    max_monetary_score integer NOT NULL,
    target_segment integer NOT NULL,
    policy_id uuid,
    CONSTRAINT "PK_rfm_segment_rules" PRIMARY KEY (id),
    CONSTRAINT "FK_rfm_segment_rules_customer_segmentation_policies_policy_id" FOREIGN KEY (policy_id) REFERENCES customer_segmentation_policies (id)
);

CREATE TABLE IF NOT EXISTS treasury_liquidity_projections (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    branch_id uuid,
    snapshot_id uuid,
    projection_date date NOT NULL,
    horizon integer NOT NULL,
    confirmed_inflows numeric NOT NULL,
    high_confidence_inflows numeric NOT NULL,
    probable_inflows numeric NOT NULL,
    scenario_inflows numeric NOT NULL,
    committed_outflows numeric NOT NULL,
    expected_outflows numeric NOT NULL,
    liquidity_confirmed numeric NOT NULL,
    liquidity_expected numeric NOT NULL,
    liquidity_stressed numeric NOT NULL,
    target_minimum_cash numeric NOT NULL,
    net_deficit_or_surplus numeric NOT NULL,
    status integer NOT NULL,
    CONSTRAINT "PK_treasury_liquidity_projections" PRIMARY KEY (id),
    CONSTRAINT "FK_treasury_liquidity_projections_treasury_position_snapshots_~" FOREIGN KEY (snapshot_id) REFERENCES treasury_position_snapshots (id)
);

CREATE TABLE IF NOT EXISTS budget_alert_logs (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    policy_id uuid NOT NULL,
    budget_id uuid NOT NULL,
    revision_id uuid NOT NULL,
    month integer NOT NULL,
    account_id uuid,
    cost_center_id uuid,
    budgeted_amount numeric NOT NULL,
    evaluated_amount numeric NOT NULL,
    deviation_percentage numeric NOT NULL,
    severity integer NOT NULL,
    message text NOT NULL,
    triggered_at timestamp with time zone NOT NULL,
    acknowledged boolean NOT NULL,
    acknowledged_by_user_id uuid,
    acknowledged_at timestamp with time zone,
    CONSTRAINT "PK_budget_alert_logs" PRIMARY KEY (id),
    CONSTRAINT "FK_budget_alert_logs_budget_alert_policies_policy_id" FOREIGN KEY (policy_id) REFERENCES budget_alert_policies (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS collection_action_definitions (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    collection_rule_id uuid NOT NULL,
    action_type integer NOT NULL,
    message_template text NOT NULL,
    is_mandatory boolean NOT NULL,
    CONSTRAINT "PK_collection_action_definitions" PRIMARY KEY (id),
    CONSTRAINT "FK_collection_action_definitions_collection_rules_collection_r~" FOREIGN KEY (collection_rule_id) REFERENCES collection_rules (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS collection_delivery_attempts (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    collection_action_id uuid NOT NULL,
    channel text NOT NULL,
    masked_recipient text NOT NULL,
    provider_name text NOT NULL,
    provider_message_id text,
    attempt_number integer NOT NULL,
    status text NOT NULL,
    error_code text,
    requested_at timestamp with time zone NOT NULL,
    delivered_at timestamp with time zone,
    failed_at timestamp with time zone,
    CONSTRAINT "PK_collection_delivery_attempts" PRIMARY KEY (id),
    CONSTRAINT "FK_collection_delivery_attempts_collection_actions_collection_~" FOREIGN KEY (collection_action_id) REFERENCES collection_actions (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS debt_renegotiation_installments (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    agreement_id uuid NOT NULL,
    installment_number integer NOT NULL,
    amount numeric NOT NULL,
    due_date date NOT NULL,
    created_receivable_id uuid,
    CONSTRAINT "PK_debt_renegotiation_installments" PRIMARY KEY (id),
    CONSTRAINT "FK_debt_renegotiation_installments_debt_renegotiation_agreemen~" FOREIGN KEY (agreement_id) REFERENCES debt_renegotiation_agreements (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS debt_renegotiation_original_receivables (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    agreement_id uuid NOT NULL,
    original_receivable_id uuid NOT NULL,
    original_amount numeric NOT NULL,
    CONSTRAINT "PK_debt_renegotiation_original_receivables" PRIMARY KEY (id),
    CONSTRAINT "FK_debt_renegotiation_original_receivables_debt_renegotiation_~" FOREIGN KEY (agreement_id) REFERENCES debt_renegotiation_agreements (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS financial_budget_lines (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    revision_id uuid NOT NULL,
    month integer NOT NULL,
    account_id uuid,
    cost_center_id uuid,
    nature integer NOT NULL,
    budgeted_amount numeric NOT NULL,
    notes text,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT "PK_financial_budget_lines" PRIMARY KEY (id),
    CONSTRAINT "FK_financial_budget_lines_financial_budget_revisions_revision_~" FOREIGN KEY (revision_id) REFERENCES financial_budget_revisions (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS forecast_driver_parameters (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    revision_id uuid NOT NULL,
    driver_type integer NOT NULL,
    value_mode integer NOT NULL,
    numeric_value numeric NOT NULL,
    description text,
    CONSTRAINT "PK_forecast_driver_parameters" PRIMARY KEY (id),
    CONSTRAINT "FK_forecast_driver_parameters_financial_forecast_revisions_rev~" FOREIGN KEY (revision_id) REFERENCES financial_forecast_revisions (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS forecast_projected_lines (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    revision_id uuid NOT NULL,
    month integer NOT NULL,
    account_id uuid,
    cost_center_id uuid,
    projected_accrued_gross_revenue numeric NOT NULL,
    projected_accrued_operating_expenses numeric NOT NULL,
    projected_accrued_net_profit numeric NOT NULL,
    projected_cash_inflow numeric NOT NULL,
    projected_cash_outflow numeric NOT NULL,
    projected_net_cash_balance numeric NOT NULL,
    projected_cash_shortfall numeric NOT NULL,
    CONSTRAINT "PK_forecast_projected_lines" PRIMARY KEY (id),
    CONSTRAINT "FK_forecast_projected_lines_financial_forecast_revisions_revis~" FOREIGN KEY (revision_id) REFERENCES financial_forecast_revisions (id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS payment_promise_receivables (
    id uuid NOT NULL,
    tenant_id uuid NOT NULL,
    payment_promise_id uuid NOT NULL,
    receivable_id uuid NOT NULL,
    allocated_promised_amount numeric NOT NULL,
    CONSTRAINT "PK_payment_promise_receivables" PRIMARY KEY (id),
    CONSTRAINT "FK_payment_promise_receivables_payment_promises_payment_promis~" FOREIGN KEY (payment_promise_id) REFERENCES payment_promises (id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_collection_cases_tenant_id_customer_id_status" ON collection_cases (tenant_id, customer_id, status);

CREATE INDEX IF NOT EXISTS "IX_collection_policies_tenant_id_branch_id_policy_version" ON collection_policies (tenant_id, branch_id, policy_version);

CREATE INDEX IF NOT EXISTS "IX_commercial_pricing_policies_tenant_id_branch_id_priority" ON commercial_pricing_policies (tenant_id, branch_id, priority);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_customer_clv_profiles_tenant_id_customer_id" ON customer_clv_profiles (tenant_id, customer_id);

CREATE INDEX IF NOT EXISTS "IX_customer_credit_policies_tenant_id_branch_id_policy_version" ON customer_credit_policies (tenant_id, branch_id, policy_version);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_customer_credit_profiles_tenant_id_customer_id" ON customer_credit_profiles (tenant_id, customer_id);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_financial_budgets_tenant_id_branch_id_fiscal_year" ON financial_budgets (tenant_id, branch_id, fiscal_year);

CREATE INDEX IF NOT EXISTS "IX_loyalty_reward_policies_tenant_id_policy_name" ON loyalty_reward_policies (tenant_id, policy_name);

CREATE INDEX IF NOT EXISTS "IX_migration_approval_invalidations_migration_job_id" ON migration_approval_invalidations (migration_job_id);

CREATE INDEX IF NOT EXISTS ix_migration_approval_invalidations_tenant_job ON migration_approval_invalidations (tenant_id, migration_job_id);

CREATE INDEX IF NOT EXISTS "IX_migration_approvals_migration_job_id" ON migration_approvals (migration_job_id);

CREATE INDEX IF NOT EXISTS ix_migration_approvals_tenant_job_hash ON migration_approvals (tenant_id, migration_job_id, plan_hash);

CREATE INDEX IF NOT EXISTS "IX_migration_audit_events_migration_job_id" ON migration_audit_events (migration_job_id);

CREATE INDEX IF NOT EXISTS ix_migration_audit_events_tenant_job ON migration_audit_events (tenant_id, migration_job_id);

CREATE INDEX IF NOT EXISTS "IX_migration_job_state_histories_migration_job_id" ON migration_job_state_histories (migration_job_id);

CREATE INDEX IF NOT EXISTS ix_migration_job_state_histories_tenant_job ON migration_job_state_histories (tenant_id, migration_job_id);

CREATE INDEX IF NOT EXISTS "IX_migration_rollback_conflicts_migration_job_id" ON migration_rollback_conflicts (migration_job_id);

CREATE INDEX IF NOT EXISTS "IX_pricing_decision_snapshots_tenant_id_input_hash" ON pricing_decision_snapshots (tenant_id, input_hash);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_sale_profitability_snapshots_tenant_id_sale_id" ON sale_profitability_snapshots (tenant_id, sale_id);

CREATE INDEX IF NOT EXISTS "IX_treasury_position_snapshots_tenant_id_branch_id_cutoff_at" ON treasury_position_snapshots (tenant_id, branch_id, cutoff_at);

CREATE INDEX IF NOT EXISTS "IX_treasury_stress_scenarios_tenant_id_code" ON treasury_stress_scenarios (tenant_id, code);

CREATE INDEX IF NOT EXISTS "IX_budget_alert_policies_budget_id" ON budget_alert_policies (budget_id);

CREATE INDEX IF NOT EXISTS "IX_budget_alert_policies_tenant_id_budget_id" ON budget_alert_policies (tenant_id, budget_id);

CREATE INDEX IF NOT EXISTS "IX_collection_actions_collection_case_id" ON collection_actions (collection_case_id);

CREATE INDEX IF NOT EXISTS "IX_collection_actions_tenant_id_collection_case_id_status" ON collection_actions (tenant_id, collection_case_id, status);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_collection_actions_tenant_id_idempotency_key" ON collection_actions (tenant_id, idempotency_key);

CREATE INDEX IF NOT EXISTS "IX_collection_case_receivables_collection_case_id" ON collection_case_receivables (collection_case_id);

CREATE INDEX IF NOT EXISTS "IX_collection_rules_collection_policy_id" ON collection_rules (collection_policy_id);

CREATE INDEX IF NOT EXISTS "IX_commercial_pricing_policy_revisions_policy_id" ON commercial_pricing_policy_revisions (policy_id);

CREATE INDEX IF NOT EXISTS "IX_customer_clv_snapshots_profile_id" ON customer_clv_snapshots (profile_id);

CREATE INDEX IF NOT EXISTS "IX_customer_clv_snapshots_tenant_id_customer_id_calculated_at" ON customer_clv_snapshots (tenant_id, customer_id, calculated_at);

CREATE INDEX IF NOT EXISTS "IX_customer_credit_limit_revisions_credit_profile_id" ON customer_credit_limit_revisions (credit_profile_id);

CREATE INDEX IF NOT EXISTS "IX_customer_credit_reservations_credit_profile_id" ON customer_credit_reservations (credit_profile_id);

CREATE INDEX IF NOT EXISTS "IX_customer_credit_reservations_tenant_id_customer_id_status" ON customer_credit_reservations (tenant_id, customer_id, status);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_customer_credit_reservations_tenant_id_idempotency_key" ON customer_credit_reservations (tenant_id, idempotency_key);

CREATE INDEX IF NOT EXISTS "IX_customer_credit_score_logs_credit_profile_id" ON customer_credit_score_logs (credit_profile_id);

CREATE INDEX IF NOT EXISTS "IX_customer_lifecycle_opportunities_profile_id" ON customer_lifecycle_opportunities (profile_id);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_customer_lifecycle_opportunities_tenant_id_idempotency_key" ON customer_lifecycle_opportunities (tenant_id, idempotency_key);

CREATE INDEX IF NOT EXISTS "IX_debt_renegotiation_agreements_collection_case_id" ON debt_renegotiation_agreements (collection_case_id);

CREATE INDEX IF NOT EXISTS "IX_debt_renegotiation_agreements_tenant_id_customer_id_status" ON debt_renegotiation_agreements (tenant_id, customer_id, status);

CREATE INDEX IF NOT EXISTS "IX_financial_budget_revisions_budget_id" ON financial_budget_revisions (budget_id);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_financial_budget_revisions_tenant_id_budget_id" ON financial_budget_revisions (tenant_id, budget_id) WHERE is_active = true;

CREATE INDEX IF NOT EXISTS "IX_financial_forecast_revisions_scenario_id" ON financial_forecast_revisions (scenario_id);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_financial_forecast_revisions_tenant_id_scenario_id" ON financial_forecast_revisions (tenant_id, scenario_id) WHERE is_active = true;

CREATE INDEX IF NOT EXISTS "IX_payment_promises_collection_case_id" ON payment_promises (collection_case_id);

CREATE INDEX IF NOT EXISTS "IX_payment_promises_tenant_id_customer_id_status" ON payment_promises (tenant_id, customer_id, status);

CREATE INDEX IF NOT EXISTS "IX_pricing_cost_basis_snapshots_pricing_decision_snapshot_id" ON pricing_cost_basis_snapshots (pricing_decision_snapshot_id);

CREATE INDEX IF NOT EXISTS "IX_product_pricing_rules_commercial_pricing_policy_id" ON product_pricing_rules (commercial_pricing_policy_id);

CREATE INDEX IF NOT EXISTS "IX_rfm_segment_rules_policy_id" ON rfm_segment_rules (policy_id);

CREATE INDEX IF NOT EXISTS "IX_treasury_liquidity_projections_snapshot_id" ON treasury_liquidity_projections (snapshot_id);

CREATE INDEX IF NOT EXISTS "IX_budget_alert_logs_policy_id" ON budget_alert_logs (policy_id);

CREATE INDEX IF NOT EXISTS "IX_collection_action_definitions_collection_rule_id" ON collection_action_definitions (collection_rule_id);

CREATE INDEX IF NOT EXISTS "IX_collection_delivery_attempts_collection_action_id" ON collection_delivery_attempts (collection_action_id);

CREATE INDEX IF NOT EXISTS "IX_debt_renegotiation_installments_agreement_id" ON debt_renegotiation_installments (agreement_id);

CREATE INDEX IF NOT EXISTS "IX_debt_renegotiation_original_receivables_agreement_id" ON debt_renegotiation_original_receivables (agreement_id);

CREATE INDEX IF NOT EXISTS "IX_financial_budget_lines_revision_id" ON financial_budget_lines (revision_id);

CREATE INDEX IF NOT EXISTS "IX_forecast_driver_parameters_revision_id" ON forecast_driver_parameters (revision_id);

CREATE INDEX IF NOT EXISTS "IX_forecast_projected_lines_revision_id" ON forecast_projected_lines (revision_id);

CREATE INDEX IF NOT EXISTS "IX_payment_promise_receivables_payment_promise_id" ON payment_promise_receivables (payment_promise_id);
"""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(""""
DROP TABLE IF EXISTS "payment_promise_receivables";
DROP TABLE IF EXISTS "forecast_projected_lines";
DROP TABLE IF EXISTS "forecast_driver_parameters";
DROP TABLE IF EXISTS "financial_budget_lines";
DROP TABLE IF EXISTS "debt_renegotiation_original_receivables";
DROP TABLE IF EXISTS "debt_renegotiation_installments";
DROP TABLE IF EXISTS "collection_delivery_attempts";
DROP TABLE IF EXISTS "collection_action_definitions";
DROP TABLE IF EXISTS "budget_alert_logs";
DROP TABLE IF EXISTS "treasury_liquidity_projections";
DROP TABLE IF EXISTS "rfm_segment_rules";
DROP TABLE IF EXISTS "product_pricing_rules";
DROP TABLE IF EXISTS "pricing_cost_basis_snapshots";
DROP TABLE IF EXISTS "payment_promises";
DROP TABLE IF EXISTS "financial_forecast_revisions";
DROP TABLE IF EXISTS "financial_budget_revisions";
DROP TABLE IF EXISTS "debt_renegotiation_agreements";
DROP TABLE IF EXISTS "customer_lifecycle_opportunities";
DROP TABLE IF EXISTS "customer_credit_score_logs";
DROP TABLE IF EXISTS "customer_credit_reservations";
DROP TABLE IF EXISTS "customer_credit_limit_revisions";
DROP TABLE IF EXISTS "customer_clv_snapshots";
DROP TABLE IF EXISTS "commercial_pricing_policy_revisions";
DROP TABLE IF EXISTS "collection_rules";
DROP TABLE IF EXISTS "collection_case_receivables";
DROP TABLE IF EXISTS "collection_actions";
DROP TABLE IF EXISTS "budget_alert_policies";
DROP TABLE IF EXISTS "treasury_transfer_recommendations";
DROP TABLE IF EXISTS "treasury_stress_scenarios";
DROP TABLE IF EXISTS "treasury_position_snapshots";
DROP TABLE IF EXISTS "treasury_liquidity_policies";
DROP TABLE IF EXISTS "sale_profitability_snapshots";
DROP TABLE IF EXISTS "pricing_decision_snapshots";
DROP TABLE IF EXISTS "migration_rollback_conflicts";
DROP TABLE IF EXISTS "migration_job_state_histories";
DROP TABLE IF EXISTS "migration_audit_events";
DROP TABLE IF EXISTS "migration_approvals";
DROP TABLE IF EXISTS "migration_approval_invalidations";
DROP TABLE IF EXISTS "loyalty_reward_policies";
DROP TABLE IF EXISTS "financial_forecast_scenarios";
DROP TABLE IF EXISTS "financial_budgets";
DROP TABLE IF EXISTS "customer_segmentation_policies";
DROP TABLE IF EXISTS "customer_credit_profiles";
DROP TABLE IF EXISTS "customer_credit_policies";
DROP TABLE IF EXISTS "customer_clv_profiles";
DROP TABLE IF EXISTS "commercial_pricing_policies";
DROP TABLE IF EXISTS "collection_policies";
DROP TABLE IF EXISTS "collection_cases";
"""");
        }
    }
}
