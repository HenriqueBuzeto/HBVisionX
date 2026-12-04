using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Modules.Returns.Commands;
using OticaSaas.Application.Modules.Returns.DTOs;
using OticaSaas.Application.Modules.Returns.Handlers;
using OticaSaas.Application.Modules.Returns.Queries;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Application.Services.Returns;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class ReturnUnitAndFlowTests
{
    private static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"OticaReturnsTest_{Guid.NewGuid():N}")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task QueryHandler_Should_Filter_By_Tenant_And_Branch_Correctly()
    {
        using var context = CreateInMemoryDbContext();
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenant1,
            Name = "Cliente Teste Tenant 1"
        };
        context.Customers.Add(customer);

        var r1 = new Return
        {
            Id = Guid.NewGuid(),
            TenantId = tenant1,
            BranchId = branchA,
            CustomerId = customer.Id,
            ReturnNumber = "DEV-2026-0001",
            Status = ReturnStatus.Draft,
            TotalRefundAmount = 150.00m,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var r2 = new Return
        {
            Id = Guid.NewGuid(),
            TenantId = tenant1,
            BranchId = branchB,
            CustomerId = customer.Id,
            ReturnNumber = "DEV-2026-0002",
            Status = ReturnStatus.Completed,
            TotalRefundAmount = 300.00m,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var rOtherTenant = new Return
        {
            Id = Guid.NewGuid(),
            TenantId = tenant2,
            BranchId = branchA,
            CustomerId = Guid.NewGuid(),
            ReturnNumber = "DEV-2026-9999",
            Status = ReturnStatus.Draft,
            TotalRefundAmount = 50.00m,
            CreatedAt = DateTimeOffset.UtcNow
        };

        context.Returns.AddRange(r1, r2, rOtherTenant);
        await context.SaveChangesAsync();

        var allSaved = await context.Returns.AsNoTracking().ToListAsync();
        allSaved.Should().HaveCount(3, because: "Three returns were persisted to context");

        var handler = new ReturnQueriesHandler(context);

        // 1. Listagem para tenant1 com branchA
        var resBranchA = await handler.Handle(new GetReturnsListQuery
        {
            TenantId = tenant1,
            BranchId = branchA
        }, CancellationToken.None);

        var queryCheck = await context.Returns.AsNoTracking()
            .Where(r => r.TenantId == tenant1 && r.BranchId == branchA)
            .ToListAsync();
        queryCheck.Should().HaveCount(1, because: "EF in-memory matches tenant1 and branchA");

        resBranchA.TotalCount.Should().Be(1);
        resBranchA.Items.Should().NotBeEmpty();
        resBranchA.Items.First().ReturnNumber.Should().Be("DEV-2026-0001");

        // 2. Listagem para tenant1 geral (sem branch restrita)
        var resAllTenant1 = await handler.Handle(new GetReturnsListQuery
        {
            TenantId = tenant1,
            BranchId = null
        }, CancellationToken.None);

        resAllTenant1.TotalCount.Should().Be(2);

        // 3. Isolamento: tenant2 não vê devoluções de tenant1
        var resTenant2 = await handler.Handle(new GetReturnsListQuery
        {
            TenantId = tenant2
        }, CancellationToken.None);

        resTenant2.TotalCount.Should().Be(1);
        resTenant2.Items.First().ReturnNumber.Should().Be("DEV-2026-9999");
    }

    [Fact]
    public async Task LookupSale_Should_Calculate_Available_Quantities_After_Partial_Returns()
    {
        using var context = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SaleNumber = "VD-2026-00100",
            TotalAmount = 800.00m,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var item1 = new SaleItem
        {
            Id = Guid.NewGuid(),
            SaleId = sale.Id,
            TenantId = tenantId,
            Description = "Armação RayBan Clubmaster",
            Quantity = 2,
            UnitPrice = 400.00m,
            LineTotal = 800.00m
        };
        sale.Items.Add(item1);

        // Devolução prévia parcial (1 unidade devolvida)
        var priorReturn = new Return
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            OriginalSaleId = sale.Id,
            ReturnNumber = "DEV-2026-0001",
            Status = ReturnStatus.Completed,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var priorReturnItem = new ReturnItem
        {
            Id = Guid.NewGuid(),
            ReturnId = priorReturn.Id,
            TenantId = tenantId,
            OriginalSaleItemId = item1.Id,
            Quantity = 1,
            UnitPriceSnapshot = 400.00m,
            RefundAmount = 400.00m,
            ProductNameSnapshot = "Armação RayBan Clubmaster"
        };
        priorReturn.AddItem(priorReturnItem);

        context.Sales.Add(sale);
        context.Returns.Add(priorReturn);
        await context.SaveChangesAsync();

        var handler = new ReturnQueriesHandler(context);
        var lookupResult = await handler.Handle(new LookupSaleForReturnQuery
        {
            TenantId = tenantId,
            Query = "VD-2026-00100"
        }, CancellationToken.None);

        lookupResult.Should().NotBeNull();
        lookupResult!.Items.Should().HaveCount(1);
        var returnedLookupItem = lookupResult.Items.First();
        returnedLookupItem.SoldQuantity.Should().Be(2);
        returnedLookupItem.AlreadyReturnedQuantity.Should().Be(1);
        returnedLookupItem.AvailableQuantity.Should().Be(1);
    }

    [Fact]
    public async Task CancelReturn_Should_Transition_To_Canceled_And_Register_Audit_Log()
    {
        using var context = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var ret = new Return
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            ReturnNumber = "DEV-2026-0005",
            Status = ReturnStatus.Draft,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow
        };
        context.Returns.Add(ret);
        await context.SaveChangesAsync();

        var handler = new CancelReturnCommandHandler(context);
        var cmd = new CancelReturnCommand
        {
            TenantId = tenantId,
            BranchId = branchId,
            UserId = userId,
            ReturnId = ret.Id,
            Version = 1,
            Reason = "Cliente desistiu da troca"
        };

        await handler.Handle(cmd, CancellationToken.None);

        var updated = await context.Returns
            .Include(r => r.Events)
            .FirstOrDefaultAsync(r => r.Id == ret.Id);

        updated.Should().NotBeNull();
        updated!.Status.Should().Be(ReturnStatus.Canceled);
        updated.Version.Should().Be(2);
        updated.Events.Should().HaveCount(1);
        updated.Events.First().EventType.Should().Be("CANCELED");
        updated.Events.First().Reason.Should().Be("Cliente desistiu da troca");
    }

    [Fact]
    public async Task CancelReturn_With_Stale_Version_Should_Throw_ConcurrencyException()
    {
        using var context = CreateInMemoryDbContext();
        var tenantId = Guid.NewGuid();
        var ret = new Return
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ReturnNumber = "DEV-2026-0006",
            Status = ReturnStatus.Draft,
            Version = 2,
            CreatedAt = DateTimeOffset.UtcNow
        };
        context.Returns.Add(ret);
        await context.SaveChangesAsync();

        var handler = new CancelReturnCommandHandler(context);
        var cmd = new CancelReturnCommand
        {
            TenantId = tenantId,
            ReturnId = ret.Id,
            Version = 1 // Stale
        };

        var act = () => handler.Handle(cmd, CancellationToken.None);
        await act.Should().ThrowAsync<ConcurrencyException>();
    }
}
