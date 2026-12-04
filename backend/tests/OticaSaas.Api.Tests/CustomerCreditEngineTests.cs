using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Application.Services.Credit;
using OticaSaas.Application.Services.Credit.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class CustomerCreditEngineTests
{
    private TestAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task CreateReservation_PreventsOverbooking_InConcurrentSales()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var profile = new CustomerCreditProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ApprovedCreditLimit = 2000.00m
            };

            db.CustomerCreditProfiles.Add(profile);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);

            // Venda 1: R$ 1.500 no Caixa 1 -> SUCESSO
            var req1 = new CreditReservationRequestDto(tenantId, customerId, null, 1500.00m, "DRAFT-1", "IDEM-1");
            var res1 = await engine.CreateReservationAsync(req1);

            Assert.NotNull(res1);
            Assert.Equal(1500.00m, res1.ReservedAmount);

            // Venda 2: R$ 1.000 no Caixa 2 -> DEVE FALHAR (Disponível agora é 500)
            var req2 = new CreditReservationRequestDto(tenantId, customerId, null, 1000.00m, "DRAFT-2", "IDEM-2");
            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await engine.CreateReservationAsync(req2);
            });
        }
    }

    [Fact]
    public async Task CreateReservation_EnforcesIdempotency_AndReusesExistingForSameKeyAndAmount()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            db.CustomerCreditProfiles.Add(new CustomerCreditProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ApprovedCreditLimit = 2000.00m
            });
            await db.SaveChangesAsync();

            var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
            db.CustomerCreditProfiles.Add(new CustomerCreditProfile { Id = Guid.NewGuid(), TenantId = tenantId, CustomerId = customerId, ApprovedCreditLimit = 1000m, Status = CreditStatus.ACTIVE });
            await db.SaveChangesAsync();
            var req = new CreditReservationRequestDto(tenantId, customerId, null, 500.00m, "DRAFT-IDEM", "SAME-KEY-123");

            var res1 = await engine.CreateReservationAsync(req);
            Assert.False(res1.IsReusedExisting);

            // Repetição da mesma requisição -> Retorna a reserva existente
            var res2 = await engine.CreateReservationAsync(req);
            Assert.True(res2.IsReusedExisting);
            Assert.Equal(res1.ReservationId, res2.ReservationId);
        }
    }

    [Fact]
    public async Task CreateReservation_ThrowsException_OnIdempotencyKeyConflictWithDifferentAmount()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            db.CustomerCreditProfiles.Add(new CustomerCreditProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ApprovedCreditLimit = 2000.00m
            });
            await db.SaveChangesAsync();

            var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
            db.CustomerCreditProfiles.Add(new CustomerCreditProfile { Id = Guid.NewGuid(), TenantId = tenantId, CustomerId = customerId, ApprovedCreditLimit = 1000m, Status = CreditStatus.ACTIVE });
            await db.SaveChangesAsync();
            var req1 = new CreditReservationRequestDto(tenantId, customerId, null, 500.00m, "DRAFT-1", "CONFLICT-KEY");
            await engine.CreateReservationAsync(req1);

            var req2 = new CreditReservationRequestDto(tenantId, customerId, null, 700.00m, "DRAFT-1", "CONFLICT-KEY");
            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await engine.CreateReservationAsync(req2);
            });
        }
    }

    [Fact]
    public async Task NonCreditPaymentMethods_ReturnZeroRequestedCredit()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);

            // Venda em Pix ou Cartão Adquirente não consome crédito do cliente
            var evalPix = new CustomerCreditEvaluationRequestDto(tenantId, customerId, null, 2500.00m, "PIX", "DRAFT-PIX", "KEY-PIX");
            var resPix = await engine.EvaluateCreditForOrderAsync(evalPix);

            Assert.Equal(0m, resPix.RequestedCreditAmount);
            Assert.Equal(CreditDecision.APPROVED, resPix.Decision);
        }
    }

    [Fact]
    public async Task ConvertReservation_UpdatesStatus_AndPreservesIndependentActiveReservations()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var receivableId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var profile = new CustomerCreditProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ApprovedCreditLimit = 5000.00m
            };

            // Recebível pré-existente de 3.000
            var existingRec = new FinancialReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                Amount = 3000.00m,
                PaidAmount = 0m,
                Status = "PENDING",
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))
            };

            // Reserva ACTIVE independente de 500
            var independentRes = new CustomerCreditReservation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CreditProfileId = profile.Id,
                SaleDraftId = "DRAFT-INDEPENDENT",
                IdempotencyKey = "KEY-INDEPENDENT",
                ReservedAmount = 500.00m,
                Status = CreditReservationStatus.ACTIVE,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(30)
            };

            // Reserva a ser convertida de 2.000
            var targetRes = new CustomerCreditReservation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                CreditProfileId = profile.Id,
                SaleDraftId = "DRAFT-TARGET",
                IdempotencyKey = "KEY-TARGET",
                ReservedAmount = 2000.00m,
                Status = CreditReservationStatus.ACTIVE,
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(30)
            };

            db.CustomerCreditProfiles.Add(profile);
            db.FinancialReceivables.Add(existingRec);
            db.CustomerCreditReservations.Add(independentRes);
            db.CustomerCreditReservations.Add(targetRes);
            await db.SaveChangesAsync();
        }

        using (var db = CreateDbContext(dbName))
        {
            var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);

            // Adiciona o novo recebível de 2.000 referente à conversão
            var newRec = new FinancialReceivable
            {
                Id = receivableId,
                TenantId = tenantId,
                CustomerId = customerId,
                Amount = 2000.00m,
                PaidAmount = 0m,
                Status = "PENDING",
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))
            };
            db.FinancialReceivables.Add(newRec);
            await db.SaveChangesAsync();

            // Executa a conversão da reserva de 2.000
            var targetRes = await db.CustomerCreditReservations.FirstAsync(r => r.SaleDraftId == "DRAFT-TARGET");
            await engine.ConvertReservationAsync(tenantId, targetRes.Id, receivableId);

            // Recompõe exposição e valida premissas numéricas
            var (currentExp, reservedExp) = await engine.RebuildExposureAsync(tenantId, customerId);

            // Exposição em recebíveis: 3.000 (antigo) + 2.000 (novo) = 5.000
            Assert.Equal(5000.00m, currentExp);

            // Exposição em reservas: 500 (reserva independente mantida ACTIVE; reserva convertida virou CONVERTED)
            Assert.Equal(500.00m, reservedExp);

            // Exposição Real Total: 5.500
            Assert.Equal(5500.00m, currentExp + reservedExp);
        }
    }

    [Fact]
    public async Task ReservationIdempotency_RejectsOtherCustomerBranchAndDraft()
    {
        using var db = CreateDbContext(Guid.NewGuid().ToString());
        var tenant = Guid.NewGuid();
        var customer = Guid.NewGuid();
        var branch = Guid.NewGuid();
        db.CustomerCreditProfiles.Add(new CustomerCreditProfile
        {
            Id = Guid.NewGuid(), TenantId = tenant, CustomerId = customer,
            ApprovedCreditLimit = 1000m, Status = CreditStatus.ACTIVE
        });
        await db.SaveChangesAsync();
        var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
        var request = new CreditReservationRequestDto(tenant, customer, branch, 200m, "DRAFT-1", "KEY");
        var first = await engine.CreateReservationAsync(request);
        Assert.Equal(first.ReservationId, (await engine.CreateReservationAsync(request)).ReservationId);
        foreach (var other in new[] {
            request with { CustomerId = Guid.NewGuid() },
            request with { BranchId = Guid.NewGuid() },
            request with { SaleDraftId = "DRAFT-2" }
        })
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => engine.CreateReservationAsync(other));
            Assert.Contains("IdempotencyKey conflict", error.Message);
        }
        Assert.Single(await db.CustomerCreditReservations.ToListAsync());
    }

    [Theory]
    [InlineData(CreditStatus.BLOCKED)]
    [InlineData(CreditStatus.SUSPENDED)]
    public async Task BlockedProfile_CannotBeOverriddenByOtherRulesOrReserveCredit(CreditStatus status)
    {
        using var db = CreateDbContext(Guid.NewGuid().ToString());
        var tenant = Guid.NewGuid();
        var customer = Guid.NewGuid();
        var branch = Guid.NewGuid();
        db.CustomerCreditProfiles.Add(new CustomerCreditProfile
        {
            Id = Guid.NewGuid(), TenantId = tenant, CustomerId = customer,
            ApprovedCreditLimit = 1000m, Status = status, Score = 100
        });
        await db.SaveChangesAsync();
        var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
        var evaluation = await engine.EvaluateCreditForOrderAsync(
            new CustomerCreditEvaluationRequestDto(tenant, customer, branch, 2000m, "CREDIARIO_PROPRIO", "DRAFT", "EVAL"));
        Assert.Equal(CreditDecision.BLOCKED, evaluation.Decision);
        Assert.False(evaluation.RequiresApproval);
        await Assert.ThrowsAsync<InvalidOperationException>(() => engine.CreateReservationAsync(
            new CreditReservationRequestDto(tenant, customer, branch, 100m, "DRAFT", "RESERVE")));
        Assert.Empty(await db.CustomerCreditReservations.ToListAsync());
    }

    [Fact]
    public async Task ExpiredReservation_CannotBeConverted()
    {
        using var db = CreateDbContext(Guid.NewGuid().ToString());
        var tenant = Guid.NewGuid();
        var customer = Guid.NewGuid();
        var reservation = new CustomerCreditReservation
        {
            Id = Guid.NewGuid(), TenantId = tenant, CustomerId = customer, CreditProfileId = Guid.NewGuid(),
            SaleDraftId = "DRAFT", IdempotencyKey = "KEY", ReservedAmount = 100m,
            Status = CreditReservationStatus.ACTIVE, ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1)
        };
        db.CustomerCreditReservations.Add(reservation);
        await db.SaveChangesAsync();
        var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
        await Assert.ThrowsAsync<InvalidOperationException>(() => engine.ConvertReservationAsync(tenant, reservation.Id, Guid.NewGuid()));
        Assert.Equal(CreditReservationStatus.ACTIVE, reservation.Status);
        Assert.Null(reservation.ConvertedReceivableId);
    }

    [Fact]
    public async Task NewProfile_DoesNotAutomaticallyGrantCredit()
    {
        using var db = CreateDbContext(Guid.NewGuid().ToString());
        var tenant = Guid.NewGuid();
        var customer = Guid.NewGuid();
        var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
        var result = await engine.EvaluateCreditForOrderAsync(new CustomerCreditEvaluationRequestDto(
            tenant, customer, null, 100m, "CREDIARIO_PROPRIO", "DRAFT", "KEY"));
        Assert.Equal(0m, result.ApprovedLimit);
        Assert.NotEqual(CreditDecision.APPROVED, result.Decision);
        await Assert.ThrowsAsync<InvalidOperationException>(() => engine.CreateReservationAsync(
            new CreditReservationRequestDto(tenant, customer, null, 100m, "DRAFT", "RESERVE")));
    }

    [Fact]
    public async Task Exposure_ExcludesBothCanceledSpellingsAndSoftDeletedTitles()
    {
        using var db = CreateDbContext(Guid.NewGuid().ToString());
        var tenant = Guid.NewGuid();
        var customer = Guid.NewGuid();
        foreach (var status in new[] { "CANCELED", "CANCELLED", "canceled", "PAID", "OPEN" })
            db.FinancialReceivables.Add(new FinancialReceivable {
                Id = Guid.NewGuid(), TenantId = tenant, CustomerId = customer, Amount = 100m, Status = status
            });
        db.FinancialReceivables.Add(new FinancialReceivable {
            Id = Guid.NewGuid(), TenantId = tenant, CustomerId = customer, Amount = 999m, Status = "OPEN", DeletedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
        var exposure = await engine.RebuildExposureAsync(tenant, customer);
        Assert.Equal(100m, exposure.CurrentExposure);
        Assert.Equal(0m, exposure.ReservedExposure);
    }

    [Fact]
    public async Task ConvertReservation_RejectsUnrelatedOrIncorrectReceivable()
    {
        using var db = CreateDbContext(Guid.NewGuid().ToString());
        var tenant = Guid.NewGuid();
        var customer = Guid.NewGuid();
        var branch = Guid.NewGuid();
        db.CustomerCreditProfiles.Add(new CustomerCreditProfile {
            Id = Guid.NewGuid(), TenantId = tenant, CustomerId = customer,
            ApprovedCreditLimit = 1000m, Status = CreditStatus.ACTIVE
        });
        await db.SaveChangesAsync();
        var engine = new CustomerCreditEngineService(db, NullLogger<CustomerCreditEngineService>.Instance);
        var reservation = await engine.CreateReservationAsync(
            new CreditReservationRequestDto(tenant, customer, branch, 100m, "DRAFT", "KEY"));
        var wrong = new[] {
            new FinancialReceivable { Id = Guid.NewGuid(), TenantId = tenant, CustomerId = Guid.NewGuid(), BranchId = branch, Amount = 100m },
            new FinancialReceivable { Id = Guid.NewGuid(), TenantId = tenant, CustomerId = customer, BranchId = Guid.NewGuid(), Amount = 100m },
            new FinancialReceivable { Id = Guid.NewGuid(), TenantId = tenant, CustomerId = customer, BranchId = branch, Amount = 99m },
            new FinancialReceivable { Id = Guid.NewGuid(), TenantId = tenant, CustomerId = customer, BranchId = branch, Amount = 100m, Status = "CANCELED" }
        };
        db.FinancialReceivables.AddRange(wrong);
        await db.SaveChangesAsync();
        foreach (var title in wrong)
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                engine.ConvertReservationAsync(tenant, reservation.ReservationId, title.Id));
        var stored = await db.CustomerCreditReservations.SingleAsync();
        Assert.Equal(CreditReservationStatus.ACTIVE, stored.Status);
        Assert.Null(stored.ConvertedReceivableId);
    }
}
