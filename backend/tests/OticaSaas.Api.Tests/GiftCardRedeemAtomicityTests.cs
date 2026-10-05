using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Modules.GiftCards.Commands;
using OticaSaas.Application.Modules.GiftCards.Handlers;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;
using OticaSaas.Api.Tests;

namespace OticaSaas.Api.Tests
{
    public class GiftCardRedeemAtomicityTests : IClassFixture<PostgresTestBase>
    {
        private readonly PostgresTestBase _fixture;

        public GiftCardRedeemAtomicityTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
        }

        private async Task<(Guid tenantId, Guid branchId)> SetupBaseData(AppDbContext db)
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            await PostgresTestBase.SeedRequiredRelationsAsync(db, tenantId, branchId);
            return (tenantId, branchId);
        }

        [Fact]
        public async Task SalePayment_GiftCardRedeem_RollsBack_WhenPaymentFails()
        {
            using var db = _fixture.CreateContext();
            var (tenantId, branchId) = await SetupBaseData(db);
            
            var saleId = Guid.NewGuid();
            var giftCardId = Guid.NewGuid();
            var giftCardCode = "GC-TEST-ROLL-" + Guid.NewGuid().ToString("N").Substring(0, 5);
            var cashSessionId = Guid.NewGuid();

            db.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = Guid.NewGuid() });
            db.Sales.Add(new Sale { Id = saleId, TenantId = tenantId, BranchId = branchId, Status = "draft", CashSessionId = cashSessionId, SubtotalAmount = 100, TotalAmount = 100 });
            db.GiftCards.Add(new GiftCard { Id = giftCardId, TenantId = tenantId, Code = giftCardCode, OriginalBalance = 50, AvailableBalance = 50, Status = "ACTIVE", IssuedBranchId = branchId, RedeemScope = "ANY_BRANCH", CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();

            // We will simulate the AddSalePaymentCommandHandler flow manually
            // Which does: BeginTransaction -> RedeemGiftCardCommand -> AddSalePayment -> Commit
            var redeemHandler = new RedeemGiftCardCommandHandler(db);
            
            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                var redeemCmd = new RedeemGiftCardCommand
                {
                    TenantId = tenantId,
                    RedeemingBranchId = branchId,
                    SaleId = saleId,
                    Code = giftCardCode,
                    Amount = 20,
                    IdempotencyKey = "ROLLBACK_TEST_" + Guid.NewGuid()
                };
                
                await redeemHandler.Handle(redeemCmd, CancellationToken.None);

                // Simulate Payment Add but trigger an EF DbUpdateException by missing a required property or violating a constraint
                var payment = new SalePayment
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId, 
                    SaleId = Guid.NewGuid(), // Invalid SaleId triggers foreign key constraint violation
                    BranchId = branchId,
                    Method = "other",
                    Amount = 20,
                    PaidAt = DateTimeOffset.UtcNow
                };
                
                db.SalePayments.Add(payment);
                await db.SaveChangesAsync(); // This will throw DbUpdateException!
                
                await tx.CommitAsync();
            }
            catch (Exception)
            {
                await tx.RollbackAsync();
            }

            // Verify the gift card balance was rolled back!
            using var readDb = _fixture.CreateContext();
            var giftCard = await readDb.GiftCards.FindAsync(giftCardId);
            
            giftCard!.AvailableBalance.Should().Be(50); // It rolled back!
        }

        [Fact]
        public async Task SalePayment_GiftCardRedeem_Commits_WhenSuccessful()
        {
            using var db = _fixture.CreateContext();
            var (tenantId, branchId) = await SetupBaseData(db);
            
            var saleId = Guid.NewGuid();
            var giftCardId = Guid.NewGuid();
            var giftCardCode = "GC-TEST-SUCC-" + Guid.NewGuid().ToString("N").Substring(0, 5);
            var cashSessionId = Guid.NewGuid();

            db.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = Guid.NewGuid() });
            db.Sales.Add(new Sale { Id = saleId, TenantId = tenantId, BranchId = branchId, Status = "draft", CashSessionId = cashSessionId, SubtotalAmount = 100, TotalAmount = 100 });
            db.GiftCards.Add(new GiftCard { Id = giftCardId, TenantId = tenantId, Code = giftCardCode, OriginalBalance = 100, AvailableBalance = 100, Status = "ACTIVE", IssuedBranchId = branchId, RedeemScope = "ANY_BRANCH", CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();

            var redeemHandler = new RedeemGiftCardCommandHandler(db);
            
            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                var redeemCmd = new RedeemGiftCardCommand
                {
                    TenantId = tenantId,
                    RedeemingBranchId = branchId,
                    SaleId = saleId,
                    Code = giftCardCode,
                    Amount = 50,
                    IdempotencyKey = "SUCC_TEST_" + Guid.NewGuid()
                };
                
                await redeemHandler.Handle(redeemCmd, CancellationToken.None);

                var payment = new SalePayment
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId, 
                    SaleId = saleId, 
                    BranchId = branchId,
                    Method = "other",
                    Amount = 50,
                    PaidAt = DateTimeOffset.UtcNow
                };
                
                db.SalePayments.Add(payment);
                await db.SaveChangesAsync(); 
                
                await tx.CommitAsync();
            }
            catch (Exception)
            {
                await tx.RollbackAsync();
                throw;
            }

            using var readDb = _fixture.CreateContext();
            var giftCard = await readDb.GiftCards.FindAsync(giftCardId);
            giftCard!.AvailableBalance.Should().Be(50); 
            
            var savedPayment = await readDb.SalePayments.FirstOrDefaultAsync(p => p.SaleId == saleId);
            savedPayment.Should().NotBeNull();
            savedPayment!.Amount.Should().Be(50);
        }

        [Fact]
        public async Task AddSalePayment_WithGiftCard_Idempotent_RetryDoesNotDuplicateRedeem()
        {
            using var db = _fixture.CreateContext();
            var (tenantId, branchId) = await SetupBaseData(db);
            
            var saleId = Guid.NewGuid();
            var giftCardId = Guid.NewGuid();
            var giftCardCode = "GC-TEST-IDEM-" + Guid.NewGuid().ToString("N").Substring(0, 5);
            var cashSessionId = Guid.NewGuid();

            db.CashSessions.Add(new CashSession { Id = cashSessionId, TenantId = tenantId, BranchId = branchId, Status = "open", OpenedAt = DateTimeOffset.UtcNow, OpenedBy = Guid.NewGuid() });
            db.Sales.Add(new Sale { Id = saleId, TenantId = tenantId, BranchId = branchId, Status = "draft", CashSessionId = cashSessionId, SubtotalAmount = 100, TotalAmount = 100 });
            db.GiftCards.Add(new GiftCard { Id = giftCardId, TenantId = tenantId, Code = giftCardCode, OriginalBalance = 150, AvailableBalance = 150, Status = "ACTIVE", IssuedBranchId = branchId, RedeemScope = "ANY_BRANCH", CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();

            var redeemHandler = new RedeemGiftCardCommandHandler(db);
            var idemKey = "IDEM_KEY_" + Guid.NewGuid();

            var redeemCmd = new RedeemGiftCardCommand
            {
                TenantId = tenantId,
                RedeemingBranchId = branchId,
                SaleId = saleId,
                Code = giftCardCode,
                Amount = 50,
                IdempotencyKey = idemKey
            };

            await redeemHandler.Handle(redeemCmd, CancellationToken.None);
            await db.SaveChangesAsync();
            
            // Retry
            await redeemHandler.Handle(redeemCmd, CancellationToken.None);
            await db.SaveChangesAsync();

            using var readDb = _fixture.CreateContext();
            var giftCard = await readDb.GiftCards.FindAsync(giftCardId);
            
            // 150 - 50 (First send) = 100. Second send should be ignored
            giftCard!.AvailableBalance.Should().Be(100);
            
            var txCount = await readDb.GiftCardTransactions.CountAsync(t => t.IdempotencyKey == idemKey);
            txCount.Should().Be(1);
        }

        [Fact]
        public async Task RedeemGiftCard_WhenInsufficientBalance_ThrowsException()
        {
            using var db = _fixture.CreateContext();
            var (tenantId, branchId) = await SetupBaseData(db);
            
            var saleId = Guid.NewGuid();
            var giftCardId = Guid.NewGuid();
            var giftCardCode = "GC-TEST-INS-" + Guid.NewGuid().ToString("N").Substring(0, 5);
            
            db.GiftCards.Add(new GiftCard { Id = giftCardId, TenantId = tenantId, Code = giftCardCode, OriginalBalance = 50, AvailableBalance = 20, Status = "ACTIVE", IssuedBranchId = branchId, RedeemScope = "ANY_BRANCH", CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();

            var redeemHandler = new RedeemGiftCardCommandHandler(db);
            var redeemCmd = new RedeemGiftCardCommand
            {
                TenantId = tenantId,
                RedeemingBranchId = branchId,
                SaleId = saleId,
                Code = giftCardCode,
                Amount = 50, // More than 20
                IdempotencyKey = Guid.NewGuid().ToString()
            };

            Func<Task> act = async () => await redeemHandler.Handle(redeemCmd, CancellationToken.None);
            await act.Should().ThrowAsync<OticaSaas.Application.Common.Exceptions.ValidationException>();

            using var readDb = _fixture.CreateContext();
            var giftCard = await readDb.GiftCards.FindAsync(giftCardId);
            giftCard!.AvailableBalance.Should().Be(20);
        }

        [Fact]
        public async Task RedeemGiftCard_ConcurrentRedeems_PreventsNegativeBalance()
        {
            using var db = _fixture.CreateContext();
            var (tenantId, branchId) = await SetupBaseData(db);
            
            var saleId1 = Guid.NewGuid();
            var saleId2 = Guid.NewGuid();
            var giftCardId = Guid.NewGuid();
            var giftCardCode = "GC-TEST-CONC-" + Guid.NewGuid().ToString("N").Substring(0, 5);
            
            db.GiftCards.Add(new GiftCard { Id = giftCardId, TenantId = tenantId, Code = giftCardCode, OriginalBalance = 50, AvailableBalance = 50, Status = "ACTIVE", IssuedBranchId = branchId, RedeemScope = "ANY_BRANCH", CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();

            using var db1 = _fixture.CreateContext();
            using var db2 = _fixture.CreateContext();
            
            var h1 = new RedeemGiftCardCommandHandler(db1);
            var h2 = new RedeemGiftCardCommandHandler(db2);

            var cmd1 = new RedeemGiftCardCommand { TenantId = tenantId, RedeemingBranchId = branchId, SaleId = saleId1, Code = giftCardCode, Amount = 40, IdempotencyKey = Guid.NewGuid().ToString() };
            var cmd2 = new RedeemGiftCardCommand { TenantId = tenantId, RedeemingBranchId = branchId, SaleId = saleId2, Code = giftCardCode, Amount = 40, IdempotencyKey = Guid.NewGuid().ToString() };

            var t1 = Task.Run(async () =>
            {
                await using var tx1 = await db1.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
                await h1.Handle(cmd1, CancellationToken.None);
                await db1.SaveChangesAsync();
                await tx1.CommitAsync();
            });

            var t2 = Task.Run(async () =>
            {
                await using var tx2 = await db2.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
                await h2.Handle(cmd2, CancellationToken.None);
                await db2.SaveChangesAsync();
                await tx2.CommitAsync();
            });

            try
            {
                await Task.WhenAll(t1, t2);
            }
            catch (Exception)
            {
                // Concurrency exception is expected for one of them
            }

            using var readDb = _fixture.CreateContext();
            var giftCard = await readDb.GiftCards.FindAsync(giftCardId);
            
            giftCard!.AvailableBalance.Should().BeGreaterThanOrEqualTo(0);
            giftCard!.AvailableBalance.Should().Be(10);
        }
    }
}
