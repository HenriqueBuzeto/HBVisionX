using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Contracts.Customers.Agreements;
using OticaSaas.Api.Contracts.Customers.Agreements.Links;
using OticaSaas.Api.Controllers;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class CustomerAgreementUnitAndFlowTests
{
    private AppDbContext CreateInMemoryDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        return new AppDbContext(options);
    }

    private ClaimsPrincipal CreatePrincipalWithTenant(Guid tenantId)
    {
        var claims = new List<Claim>
        {
            new Claim("tenant_id", tenantId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    [Fact]
    public async Task CustomerAgreementsController_List_IsolatesByTenant()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateInMemoryDbContext(dbName);

        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        db.CustomerAgreements.Add(new CustomerAgreement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantA,
            Name = "Convênio A",
            DiscountType = "percentage",
            DiscountValue = 10,
            Active = true
        });

        db.CustomerAgreements.Add(new CustomerAgreement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantB,
            Name = "Convênio B",
            DiscountType = "percentage",
            DiscountValue = 15,
            Active = true
        });

        await db.SaveChangesAsync();

        var controller = new CustomerAgreementsController(db);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = CreatePrincipalWithTenant(tenantA)
            }
        };

        // Act
        var result = await controller.List(null, null);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var ok = (OkObjectResult)result;
        var response = (CustomerAgreementListResponse)ok.Value!;
        response.Items.Should().HaveCount(1);
        response.Items[0].Name.Should().Be("Convênio A");
    }

    [Fact]
    public async Task CustomerAgreementsController_CommercialSummary_ComputesKpisAccurately()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateInMemoryDbContext(dbName);

        var tenantId = Guid.NewGuid();

        var agreement1 = new CustomerAgreement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Associação Servidores",
            Code = "SERV01",
            DiscountType = "percentage",
            DiscountValue = 15,
            Active = true,
            ValidityEnd = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))
        };

        var agreement2 = new CustomerAgreement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Sindicato Metalúrgicos",
            Code = "SIND01",
            DiscountType = "percentage",
            DiscountValue = 10,
            Active = true,
            ValidityEnd = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(60))
        };

        db.CustomerAgreements.AddRange(agreement1, agreement2);

        var customer1 = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Beneficiário 1"
        };
        var customer2 = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Beneficiário 2"
        };
        db.Customers.AddRange(customer1, customer2);

        db.CustomerAgreementLinks.Add(new CustomerAgreementLink
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AgreementId = agreement1.Id,
            CustomerId = customer1.Id,
            CardNumber = "CARD-123",
            Active = true
        });

        db.CustomerAgreementLinks.Add(new CustomerAgreementLink
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            AgreementId = agreement1.Id,
            CustomerId = customer2.Id,
            CardNumber = "CARD-456",
            Active = true
        });

        db.ConventionUsages.Add(new ConventionUsage
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ConventionId = agreement1.Id,
            DiscountApplied = 250.50m,
            EligibleAmount = 1500m
        });

        await db.SaveChangesAsync();

        var controller = new CustomerAgreementsController(db);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = CreatePrincipalWithTenant(tenantId)
            }
        };

        // Act
        var result = await controller.GetCommercialSummary();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var ok = (OkObjectResult)result;
        var summary = (CommercialAgreementsSummaryDto)ok.Value!;

        summary.TotalAgreements.Should().Be(2);
        summary.ActiveAgreementsCount.Should().Be(2);
        summary.TotalBeneficiaries.Should().Be(2);
        summary.TotalDiscountGrantedAmount.Should().Be(250.50m);
        summary.TotalSalesUtilized.Should().Be(1);

        var item1 = summary.Items.Find(x => x.Id == agreement1.Id);
        item1.Should().NotBeNull();
        item1!.ActiveBeneficiariesCount.Should().Be(2);
        item1.TotalDiscountGrantedAmount.Should().Be(250.50m);
        item1.SalesUsageCount.Should().Be(1);
        item1.Status.Should().Be("ACTIVE");
    }

    [Fact]
    public async Task CustomerAgreementsController_CheckEligibility_ReturnsOnlyValidAgreements()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateInMemoryDbContext(dbName);

        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var validAgreement = new CustomerAgreement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Convênio Válido",
            DiscountType = "percentage",
            DiscountValue = 12,
            Active = true,
            ValidityEnd = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))
        };

        var expiredAgreement = new CustomerAgreement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Convênio Expirado",
            DiscountType = "percentage",
            DiscountValue = 20,
            Active = true,
            ValidityEnd = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5))
        };

        db.CustomerAgreements.AddRange(validAgreement, expiredAgreement);

        db.CustomerAgreementLinks.Add(new CustomerAgreementLink
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            AgreementId = validAgreement.Id,
            CardNumber = "VAL-101",
            Active = true,
            ValidUntil = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))
        });

        db.CustomerAgreementLinks.Add(new CustomerAgreementLink
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            AgreementId = expiredAgreement.Id,
            CardNumber = "EXP-999",
            Active = true,
            ValidUntil = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5))
        });

        await db.SaveChangesAsync();

        var controller = new CustomerAgreementsController(db);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = CreatePrincipalWithTenant(tenantId)
            }
        };

        // Act
        var result = await controller.CheckEligibility(customerId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var ok = (OkObjectResult)result;
        var eligibility = (CustomerEligibilityResponseDto)ok.Value!;

        eligibility.CustomerId.Should().Be(customerId);
        eligibility.HasActiveAgreement.Should().BeTrue();
        eligibility.Agreements.Should().HaveCount(1);
        eligibility.Agreements[0].AgreementId.Should().Be(validAgreement.Id);
        eligibility.Agreements[0].AgreementName.Should().Be("Convênio Válido");
    }

    [Fact]
    public async Task CustomerAgreementLinksController_LinkCustomer_EnforcesSinglePrimary()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        using var db = CreateInMemoryDbContext(dbName);

        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var customer = new Customer
        {
            Id = customerId,
            TenantId = tenantId,
            Name = "Cliente Teste"
        };
        db.Customers.Add(customer);

        var ag1 = new CustomerAgreement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Convênio 1",
            Active = true
        };
        var ag2 = new CustomerAgreement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Convênio 2",
            Active = true
        };
        db.CustomerAgreements.AddRange(ag1, ag2);

        var link1 = new CustomerAgreementLink
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            AgreementId = ag1.Id,
            IsPrimary = true,
            Active = true
        };
        db.CustomerAgreementLinks.Add(link1);

        await db.SaveChangesAsync();

        var controller = new CustomerAgreementLinksController(db);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = CreatePrincipalWithTenant(tenantId)
            }
        };

        // Act - Adiciona convênio 2 como novo Primary
        var req = new UpsertCustomerAgreementLinkRequest
        {
            AgreementId = ag2.Id,
            CardNumber = "CARD-NEW",
            IsPrimary = true,
            Active = true
        };
        var result = await controller.LinkCustomer(customerId, req);

        // Assert
        result.Should().BeOfType<CreatedResult>();

        var oldPrimary = await db.CustomerAgreementLinks.FindAsync(link1.Id);
        oldPrimary!.IsPrimary.Should().BeFalse("o vínculo anterior não deve mais ser primário após inclusão do novo");
    }
}
