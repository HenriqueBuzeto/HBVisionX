using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Common.Seeding;

public static class Gate09SyntheticReset
{
    public static async Task SafeResetAsync(AppDbContext db, ILogger logger, CancellationToken cancellationToken = default)
    {
        logger.LogWarning("[Gate09SyntheticReset] Executando SafeReset estritamente restrito aos tenants do Gate 09...");

        // Preflight estrito de conexão
        var actualDb = db.Database.GetDbConnection().Database;
        if (!string.Equals(actualDb, DatabaseEnvironmentPreflight.AuthorizedDatabaseName, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"SAFE_RESET_ABORTED: Tentativa de reset fora do banco autorizado. Banco ativo: '{actualDb}'.");
        }

        var tenantA = Gate09SyntheticTopology.TenantA_Id;
        var tenantB = Gate09SyntheticTopology.TenantB_Id;

        // Limpeza atômica por tenant scope sem TRUNCATE cascata irrestrito
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Remover registros específicos das duas óticas sintéticas em ordem de dependência estrita
            await db.Database.ExecuteSqlRawAsync(@"
                -- 1. Tabelas satélites de financeiro e recebíveis
                DELETE FROM receivable_payment_allocations WHERE financial_receivable_id IN (SELECT id FROM financial_receivables WHERE tenant_id IN ({0}, {1}));
                DELETE FROM receivable_payment_reversals WHERE tenant_id IN ({0}, {1});
                DELETE FROM financial_receivable_payment_reversals WHERE financial_receivable_id IN (SELECT id FROM financial_receivables WHERE tenant_id IN ({0}, {1}));
                DELETE FROM financial_receivable_payments WHERE financial_receivable_id IN (SELECT id FROM financial_receivables WHERE tenant_id IN ({0}, {1}));
                DELETE FROM receivable_payments WHERE tenant_id IN ({0}, {1});
                DELETE FROM financial_receivables WHERE tenant_id IN ({0}, {1});
                DELETE FROM financial_payables WHERE tenant_id IN ({0}, {1});

                -- 2. Ordens de Serviço Óptica e satélites
                DELETE FROM service_order_event_logs WHERE optical_service_order_id IN (SELECT id FROM optical_service_orders WHERE tenant_id IN ({0}, {1}));
                DELETE FROM service_order_inspections WHERE optical_service_order_id IN (SELECT id FROM optical_service_orders WHERE tenant_id IN ({0}, {1}));
                DELETE FROM service_order_lab_trackings WHERE id IN (SELECT id FROM optical_service_orders WHERE tenant_id IN ({0}, {1}));
                DELETE FROM service_order_lenses WHERE optical_service_order_id IN (SELECT id FROM optical_service_orders WHERE tenant_id IN ({0}, {1}));
                DELETE FROM service_order_remakes WHERE optical_service_order_id IN (SELECT id FROM optical_service_orders WHERE tenant_id IN ({0}, {1}));
                DELETE FROM optical_service_orders WHERE tenant_id IN ({0}, {1});
                DELETE FROM optical_work_orders WHERE tenant_id IN ({0}, {1});

                -- 3. Documentos Fiscais, Vendas, Pedidos e Orçamentos
                DELETE FROM fiscal_document_items WHERE tenant_id IN ({0}, {1});
                DELETE FROM fiscal_documents WHERE tenant_id IN ({0}, {1});
                DELETE FROM sales_order_items WHERE tenant_id IN ({0}, {1});
                DELETE FROM sales_orders WHERE tenant_id IN ({0}, {1});
                DELETE FROM sale_items WHERE tenant_id IN ({0}, {1});
                DELETE FROM sale_payments WHERE tenant_id IN ({0}, {1});
                DELETE FROM sale_status_history WHERE tenant_id IN ({0}, {1});
                DELETE FROM discount_approval_logs WHERE tenant_id IN ({0}, {1});
                DELETE FROM commissions WHERE tenant_id IN ({0}, {1});
                DELETE FROM commission_entries WHERE tenant_id IN ({0}, {1});
                DELETE FROM convention_usages WHERE tenant_id IN ({0}, {1});
                DELETE FROM card_settlements_expected WHERE tenant_id IN ({0}, {1});
                DELETE FROM returns WHERE tenant_id IN ({0}, {1});
                DELETE FROM warranty_certificates WHERE tenant_id IN ({0}, {1});
                DELETE FROM sales WHERE tenant_id IN ({0}, {1});
                DELETE FROM quote_event_logs WHERE quote_id IN (SELECT id FROM quotes WHERE tenant_id IN ({0}, {1}));
                DELETE FROM quote_items WHERE tenant_id IN ({0}, {1});
                DELETE FROM quotes WHERE tenant_id IN ({0}, {1});

                -- 4. Estoque, Kardex e Movimentações
                DELETE FROM stock_transfer_discrepancies WHERE tenant_id IN ({0}, {1});
                DELETE FROM stock_transfer_items WHERE tenant_id IN ({0}, {1});
                DELETE FROM stock_transfers WHERE tenant_id IN ({0}, {1});
                DELETE FROM stock_inventory_items WHERE tenant_id IN ({0}, {1});
                DELETE FROM stock_inventories WHERE tenant_id IN ({0}, {1});
                DELETE FROM stock_adjustments WHERE tenant_id IN ({0}, {1});
                DELETE FROM stock_movements WHERE tenant_id IN ({0}, {1});
                DELETE FROM stock_balances WHERE tenant_id IN ({0}, {1});

                -- 5. Prescrições e Clientes
                DELETE FROM prescriptions WHERE tenant_id IN ({0}, {1});
                DELETE FROM customer_optical_prescriptions WHERE tenant_id IN ({0}, {1});
                DELETE FROM customer_credit_reservations WHERE tenant_id IN ({0}, {1});
                DELETE FROM customer_credit_profiles WHERE tenant_id IN ({0}, {1});
                DELETE FROM customer_credit_limits WHERE tenant_id IN ({0}, {1});
                DELETE FROM customer_blocks WHERE tenant_id IN ({0}, {1});
                DELETE FROM customer_agreement_links WHERE tenant_id IN ({0}, {1});
                DELETE FROM customer_consent WHERE tenant_id IN ({0}, {1});
                DELETE FROM customer_tag_links WHERE customers_id IN (SELECT id FROM customers WHERE tenant_id IN ({0}, {1}));
                DELETE FROM customer_dependents WHERE tenant_id IN ({0}, {1});
                DELETE FROM customer_portal_accounts WHERE tenant_id IN ({0}, {1});
                DELETE FROM customer_support_conversations WHERE tenant_id IN ({0}, {1});
                DELETE FROM optical_conditionals WHERE tenant_id IN ({0}, {1});
                DELETE FROM customers WHERE tenant_id IN ({0}, {1});

                -- 6. Produtos e Catálogo
                DELETE FROM frames WHERE tenant_id IN ({0}, {1});
                DELETE FROM lenses WHERE tenant_id IN ({0}, {1});
                DELETE FROM product_barcodes WHERE tenant_id IN ({0}, {1});
                DELETE FROM product_fiscal_profiles WHERE tenant_id IN ({0}, {1});
                DELETE FROM product_variants WHERE tenant_id IN ({0}, {1});
                DELETE FROM product_suppliers WHERE tenant_id IN ({0}, {1});
                DELETE FROM products WHERE tenant_id IN ({0}, {1});
                DELETE FROM product_brands WHERE tenant_id IN ({0}, {1});
                DELETE FROM product_categories WHERE tenant_id IN ({0}, {1});

                -- 7. Fornecedores, Laboratórios, Médicos e Caixas
                DELETE FROM suppliers WHERE tenant_id IN ({0}, {1});
                DELETE FROM laboratories WHERE tenant_id IN ({0}, {1});
                DELETE FROM doctors WHERE tenant_id IN ({0}, {1});
                DELETE FROM cash_movements WHERE tenant_id IN ({0}, {1});
                DELETE FROM cash_sessions WHERE tenant_id IN ({0}, {1});
                DELETE FROM cash_registers WHERE tenant_id IN ({0}, {1});
                DELETE FROM warehouses WHERE tenant_id IN ({0}, {1});

                -- 8. Usuários, Acessos e Perfis
                DELETE FROM user_branch_accesses WHERE tenant_id IN ({0}, {1});
                DELETE FROM user_profiles WHERE tenant_id IN ({0}, {1});
                DELETE FROM refresh_tokens WHERE user_id IN (SELECT id FROM users WHERE tenant_id IN ({0}, {1}));
                DELETE FROM users WHERE tenant_id IN ({0}, {1});
                DELETE FROM profile_permissions WHERE profile_id IN (SELECT id FROM profiles WHERE tenant_id IN ({0}, {1}));
                DELETE FROM profiles WHERE tenant_id IN ({0}, {1});
                DELETE FROM fiscal_series WHERE tenant_id IN ({0}, {1});
                DELETE FROM fiscal_provider_settings WHERE tenant_id IN ({0}, {1});
                DELETE FROM fiscal_company_settings WHERE tenant_id IN ({0}, {1});
                DELETE FROM branches WHERE tenant_id IN ({0}, {1});
                DELETE FROM company_profiles WHERE tenant_id IN ({0}, {1});

                -- 9. Auditoria, Configurações e Governança de Tenants
                DELETE FROM security_audit_events WHERE tenant_id IN ({0}, {1});
                DELETE FROM tenant_features WHERE tenant_id IN ({0}, {1});
                DELETE FROM observability_settings WHERE tenant_id IN ({0}, {1});
                DELETE FROM security_settings WHERE tenant_id IN ({0}, {1});
                DELETE FROM system_metric_logs WHERE tenant_id IN ({0}, {1});
                DELETE FROM tenant_communication_settings WHERE tenant_id IN ({0}, {1});
                DELETE FROM webhook_subscriptions WHERE tenant_id IN ({0}, {1});
                DELETE FROM tenant_subscriptions WHERE tenant_id IN ({0}, {1});
                DELETE FROM subscriptions WHERE tenant_id IN ({0}, {1});
                DELETE FROM tenants WHERE id IN ({0}, {1});
            ", tenantA, tenantB);

            await tx.CommitAsync(cancellationToken);
            db.ChangeTracker.Clear();
            logger.LogInformation("[Gate09SyntheticReset] Reset seguro dos dados de homologação concluído com sucesso.");
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            logger.LogError(ex, "[Gate09SyntheticReset] Erro ao executar reset. Transação abortada.");
            throw;
        }
    }
}

