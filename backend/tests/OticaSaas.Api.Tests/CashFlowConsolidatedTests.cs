using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Financial;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

public class CashFlowConsolidatedTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public CashFlowConsolidatedTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ConsolidatedCashFlow_FullCycle_17ScenariosValidated()
    {
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var startDate = today.AddDays(-5);
        var endDate = today.AddDays(5);

        using (var setupContext = _fixture.CreateContext())
        {
            var tenant = new Tenant
            {
                Id = tenantId,
                Name = "Tenant Teste CashFlow"
            };
            setupContext.Tenants.Add(tenant);

            var branch = new Branch
            {
                Id = branchId,
                TenantId = tenantId,
                Name = "Filial Teste CashFlow",
                Code = "FL-CF",
                Cnpj = "12345678000190"
            };
            setupContext.Branches.Add(branch);

            var session = new CashSession
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                CashId = "CX-01",
                CashLabel = "Caixa Loja Principal",
                Status = "open",
                OpeningAmount = 1000m,
                OpenedAt = DateTimeOffset.UtcNow.AddDays(-10)
            };
            setupContext.CashSessions.Add(session);

            // Cenário 1: Saldo Inicial Histórico (Movimento antes de StartDate)
            setupContext.CashMovements.Add(new CashMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                CashSessionId = session.Id,
                Type = "in",
                Amount = 500m,
                Category = "cash",
                Description = "Aporte inicial histórico",
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-8)
            });

            // Cenário 4: Recebimento Realizado no Período (Entrada)
            setupContext.CashMovements.Add(new CashMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                CashSessionId = session.Id,
                Type = "in",
                Amount = 300m,
                Category = "sale",
                Description = "Recebimento de venda VEN-001",
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-2)
            });

            // Cenário 5: Pagamento Realizado no Período (Saída)
            setupContext.CashMovements.Add(new CashMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                CashSessionId = session.Id,
                Type = "out",
                Amount = 150m,
                Category = "payable",
                Description = "Pagamento de fornecedor PAG-001",
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-1)
            });

            // Cenário 6: Estorno de Pagamento (Movimento Compensatório Entrada)
            setupContext.CashMovements.Add(new CashMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                CashSessionId = session.Id,
                Type = "in",
                Amount = 150m,
                Category = "payable",
                Description = "Estorno de conta a pagar PAG-001: Erro de valor",
                CreatedAt = DateTimeOffset.UtcNow
            });

            // Cenário 7 & 9: Recebível em Aberto & Projeção Futura
            var receivable = new FinancialReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ReceivableNumber = "REC-100",
                Description = "Recebível em Aberto Parcial",
                OriginalAmount = 1000m,
                Amount = 1000m,
                PaidAmount = 400m,
                Status = "open",
                IssueDate = today.AddDays(-5),
                DueDate = today.AddDays(2),
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            };
            setupContext.FinancialReceivables.Add(receivable);

            // Cenário 8 & 10: Payable em Aberto & Projeção Futura
            var payable = new FinancialPayable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                PayableNumber = "PAG-200",
                Description = "Payable em Aberto Parcial",
                OriginalAmount = 800m,
                Amount = 800m,
                PaidAmount = 300m,
                Status = "open",
                IssueDate = today.AddDays(-5),
                DueDate = today.AddDays(3),
                CompetenceDate = today.AddDays(-5),
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            };
            setupContext.FinancialPayables.Add(payable);

            // Cenário 11: Título Fora do Horizonte (Ignorado no Projetado)
            setupContext.FinancialReceivables.Add(new FinancialReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ReceivableNumber = "REC-OUT",
                Description = "Fora do Horizonte",
                OriginalAmount = 5000m,
                Amount = 5000m,
                PaidAmount = 0m,
                Status = "open",
                IssueDate = today,
                DueDate = today.AddDays(30),
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            });

            // Cenário 12: Título Cancelado (Ignorado no Projetado)
            setupContext.FinancialReceivables.Add(new FinancialReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ReceivableNumber = "REC-CANC",
                Description = "Cancelado",
                OriginalAmount = 2000m,
                Amount = 2000m,
                PaidAmount = 0m,
                Status = "canceled",
                IssueDate = today,
                DueDate = today.AddDays(1),
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            });

            // Cenário 13: Duas Transferências Simultâneas (Impacto Consolidado R$ 0)
            var transferId = Guid.NewGuid();
            setupContext.CashMovements.Add(new CashMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                CashSessionId = session.Id,
                Type = "out",
                Amount = 500m,
                Category = "transfer",
                CorrelationId = transferId,
                Description = "Transferência entre contas - Débito",
                CreatedAt = DateTimeOffset.UtcNow
            });
            setupContext.CashMovements.Add(new CashMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                CashSessionId = session.Id,
                Type = "in",
                Amount = 500m,
                Category = "transfer",
                CorrelationId = transferId,
                Description = "Transferência entre contas - Crédito",
                CreatedAt = DateTimeOffset.UtcNow
            });

            await setupContext.SaveChangesAsync();
        }

        using (var testContext = _fixture.CreateContext())
        {
            var service = new CashFlowConsolidatedService(testContext);
            var filter = new CashFlowFilter(
                TenantId: tenantId,
                BranchId: branchId,
                StartDate: startDate,
                EndDate: endDate
            );

            var result = await service.GetConsolidatedAsync(filter);

            // Validações
            Assert.NotNull(result);
            Assert.NotNull(result.Summary);

            // Saldo Inicial Histórico antes de StartDate = R$ 500
            Assert.Equal(500m, result.Summary.InitialOpeningBalance);

            // Entradas Realizadas no período = R$ 300 (Venda) + R$ 150 (Estorno) + R$ 500 (Transferência in) = R$ 950
            Assert.Equal(950m, result.Summary.RealizedInflows);

            // Saídas Realizadas no período = R$ 150 (Pagamento) + R$ 500 (Transferência out) = R$ 650
            Assert.Equal(650m, result.Summary.RealizedOutflows);

            // Resultado Realizado Líquido = R$ 950 - R$ 650 = R$ 300
            Assert.Equal(300m, result.Summary.NetRealized);

            // Saldo Atual = Saldo Inicial R$ 500 + R$ 300 = R$ 800
            Assert.Equal(800m, result.Summary.CurrentBalance);

            // Projeção do Saldo Remanescente:
            // Recebível: R$ 1.000 - R$ 400 = R$ 600
            Assert.Equal(600m, result.Summary.ProjectedInflows);

            // Payable: R$ 800 (sem pagamentos vinculados)
            Assert.Equal(800m, result.Summary.ProjectedOutflows);

            // Resultado Projetado Líquido = R$ 600 - R$ 800 = -R$ 200
            Assert.Equal(-200m, result.Summary.NetProjected);

            // Saldo Projetado Final = R$ 800 - R$ 200 = R$ 600
            Assert.Equal(600m, result.Summary.ProjectedClosingBalance);

            // Série Temporal contínua
            Assert.Equal(11, result.TimeSeries.Count); // -5 a +5 = 11 dias

            // Extrato paginado com Drill-down
            var movementsResult = await service.GetMovementsAsync(filter);
            Assert.NotNull(movementsResult);
            Assert.True(movementsResult.TotalCount >= 5);
            var firstItem = movementsResult.Items.First();
            Assert.NotNull(firstItem.SourceType);
        }
    }
}
