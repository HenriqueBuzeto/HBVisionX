using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using Xunit;

namespace OticaSaas.Api.Tests;

public class ReconciliationDomainPersistenceTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public ReconciliationDomainPersistenceTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Persistence_BankAndAcquirerReconciliationEntities_SuccessfullyPersistedInPostgres()
    {
        using var context = _fixture.CreateContext();

        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var bankAccountId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);
        await context.SaveChangesAsync();

        // 1. Bank Statement Import & Items
        var bankImport = new BankStatementImport
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            BankAccountId = bankAccountId,
            FileName = "extrato_itau_202609.ofx",
            FileHash = Guid.NewGuid().ToString("N"),
            Format = "OFX",
            PayloadRaw = "<OFX>...</OFX>",
            ItemCount = 1,
            ImportedAt = DateTimeOffset.UtcNow,
            ImportedBy = Guid.NewGuid()
        };
        context.BankStatementImports.Add(bankImport);

        var bankItem = new BankStatementItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            BankAccountId = bankAccountId,
            ImportId = bankImport.Id,
            FitId = "FIT-20260903-001",
            TxDate = new DateOnly(2026, 9, 3),
            Amount = 1500.50m,
            Memo = "PIX RECEBIDO CLIENTE TESTE",
            Status = BankStatementItemStatus.PENDING
        };
        context.BankStatementItems.Add(bankItem);

        // 2. Card Settlement Expected & Acquirer Import
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OriginBranchId = branchId,
            Name = "Cliente Teste Card",
            Cpf = "12345678901",
            Email = "card@teste.com"
        };
        context.Customers.Add(customer);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customer.Id,
            SaleNumber = "V-2026-0001",
            TotalAmount = 1000m,
            SubtotalAmount = 1000m,
            SoldAt = DateTimeOffset.UtcNow
        };
        context.Sales.Add(sale);

        var salePayment = new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            Method = "card",
            Amount = 1000m,
            PaidAt = DateTimeOffset.UtcNow
        };
        context.SalePayments.Add(salePayment);

        var cardExpected = new CardSettlementExpected
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            SalePaymentId = salePayment.Id,
            AcquirerName = "Stone",
            MerchantId = "MERCHANT-8899",
            Nsu = "123456789",
            AuthorizationCode = "AUTH-9911",
            InstallmentNumber = 1,
            TotalInstallments = 1,
            GrossAmount = 1000m,
            ContractedMdrRate = 0.025m,
            ExpectedMdrAmount = 25m,
            ExpectedAnticipationFeeAmount = 0m,
            ExpectedNetAmount = 975m,
            SettledNetAmount = 0m,
            SaleDate = new DateOnly(2026, 9, 3),
            ExpectedDueDate = new DateOnly(2026, 9, 4),
            Status = CardSettlementStatus.EXPECTED
        };
        context.CardSettlementsExpected.Add(cardExpected);

        var acquirerImport = new AcquirerStatementImport
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            AcquirerName = "Stone",
            MerchantId = "MERCHANT-8899",
            FileName = "repasses_stone_202609.csv",
            FileHash = Guid.NewGuid().ToString("N"),
            PayloadRaw = "HEADER,STONE...",
            ItemCount = 1,
            ImportedAt = DateTimeOffset.UtcNow,
            ImportedBy = Guid.NewGuid()
        };
        context.AcquirerStatementImports.Add(acquirerImport);

        var acquirerItem = new AcquirerStatementItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ImportId = acquirerImport.Id,
            AcquirerName = "Stone",
            MerchantId = "MERCHANT-8899",
            Nsu = "123456789",
            AuthorizationCode = "AUTH-9911",
            InstallmentNumber = 1,
            GrossAmount = 1000m,
            MdrAmount = 25m,
            AnticipationFeeAmount = 0m,
            NetAmount = 975m,
            FeeDiscrepancyAmount = 0m,
            TransactionDate = new DateOnly(2026, 9, 3),
            SettlementDate = new DateOnly(2026, 9, 4),
            Status = AcquirerStatementItemStatus.PENDING
        };
        context.AcquirerStatementItems.Add(acquirerItem);

        // 3. Bank & Acquirer Groups + Links
        var bankGroup = new BankReconciliationGroup
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            Notes = "Conciliação bancária de teste",
            IsAutoReconciled = true,
            ReconciledBy = Guid.NewGuid(),
            ReconciledAt = DateTimeOffset.UtcNow
        };
        context.BankReconciliationGroups.Add(bankGroup);

        var bankLink = new BankReconciliationLink
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            GroupId = bankGroup.Id,
            StatementItemId = bankItem.Id,
            CashMovementId = null,
            Amount = 1500.50m,
            ConfidenceScore = 100,
            MatchReason = "Identificador FitId exato"
        };
        context.BankReconciliationLinks.Add(bankLink);

        var acquirerGroup = new AcquirerReconciliationGroup
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            Notes = "Conciliação de adquirente Stone",
            IsAutoReconciled = true,
            ReconciledBy = Guid.NewGuid(),
            ReconciledAt = DateTimeOffset.UtcNow
        };
        context.AcquirerReconciliationGroups.Add(acquirerGroup);

        var acquirerLink = new AcquirerReconciliationLink
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            GroupId = acquirerGroup.Id,
            AcquirerStatementItemId = acquirerItem.Id,
            CardSettlementExpectedId = cardExpected.Id,
            CashMovementId = null,
            ReconciledAmount = 975m,
            MdrDiscrepancy = 0m,
            ConfidenceScore = 100,
            MatchReason = "Match por NSU e Código de Autorização"
        };
        context.AcquirerReconciliationLinks.Add(acquirerLink);

        await context.SaveChangesAsync();

        // Verification / Assertions
        var persistedBankItem = await context.BankStatementItems.FirstOrDefaultAsync(b => b.Id == bankItem.Id);
        Assert.NotNull(persistedBankItem);
        Assert.Equal("FIT-20260903-001", persistedBankItem.FitId);
        Assert.Equal(1500.50m, persistedBankItem.Amount);

        var persistedCardExpected = await context.CardSettlementsExpected.FirstOrDefaultAsync(c => c.Id == cardExpected.Id);
        Assert.NotNull(persistedCardExpected);
        Assert.Equal("123456789", persistedCardExpected.Nsu);
        Assert.Equal(975m, persistedCardExpected.ExpectedNetAmount);

        var persistedAcquirerLink = await context.AcquirerReconciliationLinks.FirstOrDefaultAsync(l => l.Id == acquirerLink.Id);
        Assert.NotNull(persistedAcquirerLink);
        Assert.Equal(100, persistedAcquirerLink.ConfidenceScore);
    }
}
