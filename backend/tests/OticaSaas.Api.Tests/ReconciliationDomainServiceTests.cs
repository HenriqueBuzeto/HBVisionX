using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Reconciliation;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using Xunit;

namespace OticaSaas.Api.Tests;

public class ReconciliationDomainServiceTests : IClassFixture<PostgresTestBase>
{
    private readonly PostgresTestBase _fixture;

    public ReconciliationDomainServiceTests(PostgresTestBase fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task BankReconciliation_OFXImportAndMatching_WorksAsExpected()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var bankAccountId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);
        await context.SaveChangesAsync();

        var bankService = new BankReconciliationService(context);

        var ofxSample = @"<OFX>
<BANKID>0341
<ACCTID>12345-6
<STMTTRN>
<TRNTYPE>CREDIT
<DTPOSTED>20260903
<TRNAMT>500.00
<FITID>FIT-TEST-001
<MEMO>PIX RECEBIDO JOAO
</STMTTRN>
</OFX>";

        // 1. Import OFX
        var import = await bankService.ImportStatementAsync(tenantId, branchId, bankAccountId, "extrato.ofx", ofxSample, userId);
        Assert.NotNull(import);
        Assert.Equal(1, import.ItemCount);

        // 2. Add cash movement matching candidate
        var cashSession = new CashSession
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashId = "CX-01",
            OpenedAt = DateTimeOffset.UtcNow,
            OpenedBy = userId
        };
        context.CashSessions.Add(cashSession);

        var cashMov = new CashMovement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CashSessionId = cashSession.Id,
            Type = "in",
            Category = "sale_pix",
            Amount = 500.00m,
            CreatedAt = new DateTimeOffset(2026, 9, 3, 10, 0, 0, TimeSpan.Zero)
        };
        context.CashMovements.Add(cashMov);
        await context.SaveChangesAsync();

        // 3. Auto Match
        await bankService.AutoMatchPendingItemsAsync(tenantId, branchId, bankAccountId, userId);

        var item = await context.BankStatementItems.FirstAsync(i => i.FitId == "FIT-TEST-001");
        Assert.Equal(BankStatementItemStatus.AUTO_MATCHED, item.Status);

        var group = await context.BankReconciliationGroups.Include(g => g.Links).FirstAsync(g => g.TenantId == tenantId);
        Assert.True(group.IsAutoReconciled);
        Assert.Single(group.Links);

        // 4. Reverse
        await bankService.ReverseReconciliationGroupAsync(tenantId, group.Id, "Erro de operador", userId);
        var reversedItem = await context.BankStatementItems.FirstAsync(i => i.FitId == "FIT-TEST-001");
        Assert.Equal(BankStatementItemStatus.PENDING, reversedItem.Status);
        
        var reversedGroup = await context.BankReconciliationGroups.FirstAsync(g => g.Id == group.Id);
        Assert.True(reversedGroup.IsReversed);
    }

    [Fact]
    public async Task AcquirerReconciliation_CsvImportAndMatching_WorksAsExpected()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);
        await context.SaveChangesAsync();

        var acquirerService = new AcquirerReconciliationService(context);

        // 1. Expected Settlement
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OriginBranchId = branchId,
            Name = "Cliente Adquirente",
            Cpf = "98765432100",
            Email = "cli@acquirer.com"
        };
        context.Customers.Add(customer);

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            CustomerId = customer.Id,
            SaleNumber = "V-2026-0099",
            TotalAmount = 200m,
            SubtotalAmount = 200m,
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
            Amount = 200m,
            PaidAt = DateTimeOffset.UtcNow
        };
        context.SalePayments.Add(salePayment);

        var expected = new CardSettlementExpected
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleId = sale.Id,
            SalePaymentId = salePayment.Id,
            AcquirerName = "Stone",
            MerchantId = "M123",
            Nsu = "NSU-99",
            AuthorizationCode = "AUTH-88",
            InstallmentNumber = 1,
            TotalInstallments = 1,
            GrossAmount = 200m,
            ContractedMdrRate = 0.02m,
            ExpectedMdrAmount = 4m,
            ExpectedAnticipationFeeAmount = 0m,
            ExpectedNetAmount = 196m,
            SettledNetAmount = 0m,
            SaleDate = new DateOnly(2026, 9, 3),
            ExpectedDueDate = new DateOnly(2026, 9, 4),
            Status = CardSettlementStatus.EXPECTED
        };
        context.CardSettlementsExpected.Add(expected);
        await context.SaveChangesAsync();

        // 2. Import CSV Extrato Adquirente
        var csvContent = @"MerchantId,NSU,AuthCode,Installment,GrossAmt,MdrAmt,NetAmt,TxDate,SettlementDate
M123,NSU-99,AUTH-88,1,200.00,4.00,196.00,2026-09-03,2026-09-04";

        var import = await acquirerService.ImportStatementAsync(tenantId, branchId, "Stone", "M123", "repass_stone.csv", csvContent, userId);
        Assert.NotNull(import);

        // 3. Auto Match
        await acquirerService.AutoMatchPendingItemsAsync(tenantId, branchId, "Stone", userId);

        var item = await context.AcquirerStatementItems.FirstAsync(i => i.Nsu == "NSU-99");
        Assert.Equal(AcquirerStatementItemStatus.AUTO_MATCHED, item.Status);

        var updatedExpected = await context.CardSettlementsExpected.FirstAsync(c => c.Id == expected.Id);
        Assert.Equal(CardSettlementStatus.SETTLED, updatedExpected.Status);
        Assert.Equal(196m, updatedExpected.SettledNetAmount);
    }

    [Fact]
    public async Task BankReconciliation_ReimportSameFileHash_DoesNotDuplicateImport()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var bankAccountId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);
        await context.SaveChangesAsync();

        var bankService = new BankReconciliationService(context);
        var ofxSample = @"<OFX><BANKID>0341<ACCTID>111<STMTTRN><FITID>FIT-SAME-HASH<DTPOSTED>20260903<TRNAMT>100.00<MEMO>TEST</STMTTRN></OFX>";

        var import1 = await bankService.ImportStatementAsync(tenantId, branchId, bankAccountId, "extrato.ofx", ofxSample, userId);
        var import2 = await bankService.ImportStatementAsync(tenantId, branchId, bankAccountId, "extrato.ofx", ofxSample, userId);

        Assert.Equal(import1.Id, import2.Id);
        var itemsCount = await context.BankStatementItems.CountAsync(i => i.TenantId == tenantId && i.FitId == "FIT-SAME-HASH");
        Assert.Equal(1, itemsCount);
    }

    [Fact]
    public async Task BankReconciliation_SameFitIdDifferentAccounts_IsAllowed()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var account1 = Guid.NewGuid();
        var account2 = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);
        await context.SaveChangesAsync();

        var bankService = new BankReconciliationService(context);
        var ofxSample = @"<OFX><BANKID>0341<ACCTID>111<STMTTRN><FITID>FIT-SHARED-001<DTPOSTED>20260903<TRNAMT>250.00<MEMO>PIX</STMTTRN></OFX>";

        var import1 = await bankService.ImportStatementAsync(tenantId, branchId, account1, "acct1.ofx", ofxSample, userId);
        var import2 = await bankService.ImportStatementAsync(tenantId, branchId, account2, "acct2.ofx", ofxSample, userId);

        Assert.NotEqual(import1.Id, import2.Id);
        var itemsCount = await context.BankStatementItems.CountAsync(i => i.TenantId == tenantId && i.FitId == "FIT-SHARED-001");
        Assert.Equal(2, itemsCount);
    }

    [Fact]
    public async Task BankReconciliation_TwoIdenticalCandidates_ForcesSuggestedStatus()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var bankAccountId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);
        await context.SaveChangesAsync();

        var bankService = new BankReconciliationService(context);
        var ofxSample = @"<OFX><BANKID>0341<ACCTID>111<STMTTRN><FITID>FIT-DUPLICATE-CANDIDATE<DTPOSTED>20260903<TRNAMT>300.00<MEMO>PIX</STMTTRN></OFX>";
        await bankService.ImportStatementAsync(tenantId, branchId, bankAccountId, "extrato.ofx", ofxSample, userId);

        var cashSession = new CashSession { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, CashId = "CX-01", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId };
        context.CashSessions.Add(cashSession);

        var mov1 = new CashMovement { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, CashSessionId = cashSession.Id, Type = "in", Category = "sale", Amount = 300.00m, CreatedAt = new DateTimeOffset(2026, 9, 3, 10, 0, 0, TimeSpan.Zero) };
        var mov2 = new CashMovement { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, CashSessionId = cashSession.Id, Type = "in", Category = "sale", Amount = 300.00m, CreatedAt = new DateTimeOffset(2026, 9, 3, 11, 0, 0, TimeSpan.Zero) };
        context.CashMovements.AddRange(mov1, mov2);
        await context.SaveChangesAsync();

        await bankService.AutoMatchPendingItemsAsync(tenantId, branchId, bankAccountId, userId);

        var item = await context.BankStatementItems.FirstAsync(i => i.FitId == "FIT-DUPLICATE-CANDIDATE");
        Assert.Equal(BankStatementItemStatus.SUGGESTED, item.Status);
    }

    [Fact]
    public async Task AcquirerReconciliation_MdrDiscrepancy_RemainsExplicableAndDivergent()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);
        await context.SaveChangesAsync();

        var acquirerService = new AcquirerReconciliationService(context);

        var customer = new Customer { Id = Guid.NewGuid(), TenantId = tenantId, OriginBranchId = branchId, Name = "Cli MDR", Cpf = "11122233344", Email = "mdr@cli.com" };
        var sale = new Sale { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, CustomerId = customer.Id, SaleNumber = "V-MDR-1", TotalAmount = 500m, SubtotalAmount = 500m, SoldAt = DateTimeOffset.UtcNow };
        var salePayment = new SalePayment { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, SaleId = sale.Id, Method = "card", Amount = 500m, PaidAt = DateTimeOffset.UtcNow };
        context.Customers.Add(customer);
        context.Sales.Add(sale);
        context.SalePayments.Add(salePayment);

        var expected = new CardSettlementExpected
        {
            Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, SaleId = sale.Id, SalePaymentId = salePayment.Id,
            AcquirerName = "Stone", MerchantId = "M-MDR", Nsu = "NSU-DIVERGENT", AuthorizationCode = "AUTH-DIV", InstallmentNumber = 1, TotalInstallments = 1,
            GrossAmount = 500m, ContractedMdrRate = 0.02m, ExpectedMdrAmount = 10m, ExpectedAnticipationFeeAmount = 0m, ExpectedNetAmount = 490m, SettledNetAmount = 0m,
            SaleDate = new DateOnly(2026, 9, 3), ExpectedDueDate = new DateOnly(2026, 9, 4), Status = CardSettlementStatus.EXPECTED
        };
        context.CardSettlementsExpected.Add(expected);
        await context.SaveChangesAsync();

        // Extrato da adquirente cobrando 25.00 de taxa MDR em vez de 10.00
        var csvContent = @"MerchantId,NSU,AuthCode,Installment,GrossAmt,MdrAmt,NetAmt,TxDate,SettlementDate
M-MDR,NSU-DIVERGENT,AUTH-DIV,1,500.00,25.00,475.00,2026-09-03,2026-09-04";

        await acquirerService.ImportStatementAsync(tenantId, branchId, "Stone", "M-MDR", "repass_mdr.csv", csvContent, userId);
        await acquirerService.AutoMatchPendingItemsAsync(tenantId, branchId, "Stone", userId);

        var item = await context.AcquirerStatementItems.FirstAsync(i => i.Nsu == "NSU-DIVERGENT");
        Assert.Equal(AcquirerStatementItemStatus.DIVERGENT, item.Status);
        Assert.Equal(15m, item.FeeDiscrepancyAmount);
    }

    [Fact]
    public async Task BankReconciliation_ReversalNMGroup_PreservesGroupAndLinksHistory()
    {
        using var context = _fixture.CreateContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var bankAccountId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId);
        await context.SaveChangesAsync();

        var bankService = new BankReconciliationService(context);
        var import = new BankStatementImport
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            BankAccountId = bankAccountId,
            FileName = "test.ofx",
            FileHash = "hash123",
            PayloadRaw = "<OFX></OFX>",
            ItemCount = 1,
            ImportedAt = DateTimeOffset.UtcNow,
            ImportedBy = userId
        };
        context.BankStatementImports.Add(import);

        var item1 = new BankStatementItem { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, BankAccountId = bankAccountId, ImportId = import.Id, FitId = "FIT-NM-1", TxDate = new DateOnly(2026, 9, 3), Amount = 100m, Memo = "M1", Status = BankStatementItemStatus.PENDING };
        context.BankStatementItems.Add(item1);

        var cashSession = new CashSession { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, CashId = "CX-01", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = userId };
        context.CashSessions.Add(cashSession);
        var mov1 = new CashMovement { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branchId, CashSessionId = cashSession.Id, Type = "in", Category = "sale", Amount = 100.00m, CreatedAt = DateTimeOffset.UtcNow };
        context.CashMovements.Add(mov1);
        await context.SaveChangesAsync();

        await bankService.ReconcileManuallyAsync(tenantId, branchId, new List<Guid> { item1.Id }, new List<Guid> { mov1.Id }, "Manual N:M", userId);

        var group = await context.BankReconciliationGroups.FirstAsync(g => g.TenantId == tenantId);
        await bankService.ReverseReconciliationGroupAsync(tenantId, group.Id, "Reverso Solicitado Audit", userId);

        // Evidência e histórico de links continuam intactos no banco
        var linksCount = await context.BankReconciliationLinks.CountAsync(l => l.GroupId == group.Id);
        Assert.Equal(1, linksCount);

        var groupAfter = await context.BankReconciliationGroups.FirstAsync(g => g.Id == group.Id);
        Assert.True(groupAfter.IsReversed);
        Assert.Equal("Reverso Solicitado Audit", groupAfter.ReverseReason);

        var itemAfter = await context.BankStatementItems.FirstAsync(i => i.Id == item1.Id);
        Assert.Equal(BankStatementItemStatus.PENDING, itemAfter.Status);
    }
}

