using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class DiscountResolverServiceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    private static DiscountTable CreatePromotionTable(Guid id, DateOnly? validFrom = null, DateOnly? validUntil = null, bool active = true)
    {
        return new DiscountTable
        {
            Id = id,
            TenantId = TenantId,
            Name = "Promo",
            Scope = "promotion",
            Active = active,
            ValidFrom = validFrom,
            ValidUntil = validUntil,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-10),
            UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1)
        };
    }

    private static DiscountTableRule CreateRule(Guid id, Guid tableId, decimal value, Guid? categoryId = null, Guid? brandId = null, Guid? productId = null, DateOnly? validFrom = null, DateOnly? validUntil = null, bool active = true, DateTimeOffset? updatedAt = null)
    {
        return new DiscountTableRule
        {
            Id = id,
            TenantId = TenantId,
            DiscountTableId = tableId,
            DiscountType = "percentage",
            DiscountValue = value,
            ProductCategoryId = categoryId,
            ProductBrandId = brandId,
            ProductId = productId,
            Active = active,
            ValidFrom = validFrom,
            ValidUntil = validUntil,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-10),
            UpdatedAt = updatedAt ?? DateTimeOffset.UtcNow.AddDays(-1)
        };
    }

    private static Customer CreateCustomer(Guid id)
    {
        return new Customer
        {
            Id = id,
            TenantId = TenantId,
            Name = "Cliente",
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-100),
            UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1)
        };
    }

    private static CustomerAgreement CreateAgreement(Guid id)
    {
        return new CustomerAgreement
        {
            Id = id,
            TenantId = TenantId,
            Name = "Convênio",
            DiscountType = "percentage",
            DiscountValue = 5,
            Active = true,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-100),
            UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1)
        };
    }

    private static CustomerGroup CreateGroup(Guid id)
    {
        return new CustomerGroup
        {
            Id = id,
            TenantId = TenantId,
            Name = "Grupo",
            Active = true,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-100),
            UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1)
        };
    }

    private static DiscountResolverService CreateService(DiscountResolverTestDbContext db) => new(db);

    [Fact]
    public async Task Cliente_vence_convenio()
    {
        await using var db = TestDbFactory.CreateContext();

        var customerId = Guid.NewGuid();
        var agreementId = Guid.NewGuid();

        var customerTableId = Guid.NewGuid();
        var agreementTableId = Guid.NewGuid();

        db.Customers.Add(CreateCustomer(customerId));
        db.CustomerAgreements.Add(CreateAgreement(agreementId));

        db.DiscountTables.AddRange(
            new DiscountTable { Id = customerTableId, TenantId = TenantId, Name = "T1", Scope = "commercial", Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-10), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) },
            new DiscountTable { Id = agreementTableId, TenantId = TenantId, Name = "T2", Scope = "commercial", Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-10), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) }
        );

        db.CustomerDiscountTableLinks.Add(new CustomerDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerId = customerId, DiscountTableId = customerTableId, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });
        db.AgreementDiscountTableLinks.Add(new AgreementDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, AgreementId = agreementId, DiscountTableId = agreementTableId, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });

        db.DiscountTableRules.AddRange(
            CreateRule(Guid.NewGuid(), customerTableId, value: 10),
            CreateRule(Guid.NewGuid(), agreementTableId, value: 50)
        );

        await db.SaveChangesAsync();

        var svc = CreateService(db);
        var result = await svc.ResolveAsync(TenantId, new DiscountResolverRequest { CustomerId = customerId, AgreementId = agreementId, SoldAt = DateTimeOffset.UtcNow }, CancellationToken.None);

        Assert.NotNull(result.EffectiveDiscount);
        Assert.Equal("customer", result.EffectiveDiscount!.Source);
        Assert.Equal(customerTableId, result.EffectiveDiscount.DiscountTableId);
    }

    [Fact]
    public async Task Convenio_vence_grupo()
    {
        await using var db = TestDbFactory.CreateContext();

        var customerId = Guid.NewGuid();
        var agreementId = Guid.NewGuid();
        var groupId = Guid.NewGuid();

        var agreementTableId = Guid.NewGuid();
        var groupTableId = Guid.NewGuid();

        db.Customers.Add(CreateCustomer(customerId));
        db.CustomerAgreements.Add(CreateAgreement(agreementId));
        db.CustomerGroups.Add(CreateGroup(groupId));

        db.DiscountTables.AddRange(
            new DiscountTable { Id = agreementTableId, TenantId = TenantId, Name = "Convênio", Scope = "commercial", Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-10), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) },
            new DiscountTable { Id = groupTableId, TenantId = TenantId, Name = "Grupo", Scope = "commercial", Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-10), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) }
        );

        db.AgreementDiscountTableLinks.Add(new AgreementDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, AgreementId = agreementId, DiscountTableId = agreementTableId, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });
        db.CustomerGroupMemberLinks.Add(new CustomerGroupMemberLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerId = customerId, GroupId = groupId, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });
        db.CustomerGroupDiscountTableLinks.Add(new CustomerGroupDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerGroupId = groupId, DiscountTableId = groupTableId, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });

        db.DiscountTableRules.AddRange(
            CreateRule(Guid.NewGuid(), agreementTableId, value: 1),
            CreateRule(Guid.NewGuid(), groupTableId, value: 99)
        );

        await db.SaveChangesAsync();

        var svc = CreateService(db);
        var result = await svc.ResolveAsync(TenantId, new DiscountResolverRequest { CustomerId = customerId, AgreementId = agreementId, SoldAt = DateTimeOffset.UtcNow }, CancellationToken.None);

        Assert.NotNull(result.EffectiveDiscount);
        Assert.Equal("agreement", result.EffectiveDiscount!.Source);
        Assert.Equal(agreementTableId, result.EffectiveDiscount.DiscountTableId);
    }

    [Fact]
    public async Task Grupo_vence_promocao()
    {
        await using var db = TestDbFactory.CreateContext();

        var customerId = Guid.NewGuid();
        var groupId = Guid.NewGuid();

        var groupTableId = Guid.NewGuid();
        var promoTableId = Guid.NewGuid();

        db.Customers.Add(CreateCustomer(customerId));
        db.CustomerGroups.Add(CreateGroup(groupId));

        db.DiscountTables.AddRange(
            new DiscountTable { Id = groupTableId, TenantId = TenantId, Name = "Grupo", Scope = "commercial", Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-10), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) },
            CreatePromotionTable(promoTableId)
        );

        db.CustomerGroupMemberLinks.Add(new CustomerGroupMemberLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerId = customerId, GroupId = groupId, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });
        db.CustomerGroupDiscountTableLinks.Add(new CustomerGroupDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerGroupId = groupId, DiscountTableId = groupTableId, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });

        db.DiscountTableRules.AddRange(
            CreateRule(Guid.NewGuid(), groupTableId, value: 3),
            CreateRule(Guid.NewGuid(), promoTableId, value: 99)
        );

        await db.SaveChangesAsync();

        var svc = CreateService(db);
        var result = await svc.ResolveAsync(TenantId, new DiscountResolverRequest { CustomerId = customerId, SoldAt = DateTimeOffset.UtcNow }, CancellationToken.None);

        Assert.NotNull(result.EffectiveDiscount);
        Assert.Equal("group", result.EffectiveDiscount!.Source);
        Assert.Equal(groupTableId, result.EffectiveDiscount.DiscountTableId);
    }

    [Fact]
    public async Task Mesma_prioridade_vence_maior_desconto()
    {
        await using var db = TestDbFactory.CreateContext();

        var customerId = Guid.NewGuid();
        var tableIdA = Guid.NewGuid();
        var tableIdB = Guid.NewGuid();

        db.Customers.Add(CreateCustomer(customerId));
        db.DiscountTables.AddRange(
            new DiscountTable { Id = tableIdA, TenantId = TenantId, Name = "A", Scope = "commercial", Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-10), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) },
            new DiscountTable { Id = tableIdB, TenantId = TenantId, Name = "B", Scope = "commercial", Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-10), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) }
        );

        db.CustomerDiscountTableLinks.AddRange(
            new CustomerDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerId = customerId, DiscountTableId = tableIdA, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) },
            new CustomerDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerId = customerId, DiscountTableId = tableIdB, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) }
        );

        var ruleA = CreateRule(Guid.NewGuid(), tableIdA, value: 10);
        var ruleB = CreateRule(Guid.NewGuid(), tableIdB, value: 20);
        db.DiscountTableRules.AddRange(ruleA, ruleB);

        await db.SaveChangesAsync();

        var svc = CreateService(db);
        var result = await svc.ResolveAsync(TenantId, new DiscountResolverRequest { CustomerId = customerId, SoldAt = DateTimeOffset.UtcNow }, CancellationToken.None);

        Assert.NotNull(result.EffectiveDiscount);
        Assert.Equal(tableIdB, result.EffectiveDiscount!.DiscountTableId);
        Assert.Equal(ruleB.Id, result.EffectiveDiscount.DiscountRuleId);
    }

    [Fact]
    public async Task Empate_de_desconto_vence_maior_especificidade()
    {
        await using var db = TestDbFactory.CreateContext();

        var customerId = Guid.NewGuid();
        var tableId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var brandId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        db.Customers.Add(CreateCustomer(customerId));
        db.DiscountTables.Add(new DiscountTable { Id = tableId, TenantId = TenantId, Name = "T", Scope = "commercial", Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-10), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });
        db.CustomerDiscountTableLinks.Add(new CustomerDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerId = customerId, DiscountTableId = tableId, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });

        var ruleGeneral = CreateRule(Guid.NewGuid(), tableId, value: 10);
        var ruleCategory = CreateRule(Guid.NewGuid(), tableId, value: 10, categoryId: categoryId);
        var ruleBrand = CreateRule(Guid.NewGuid(), tableId, value: 10, brandId: brandId);
        var ruleProduct = CreateRule(Guid.NewGuid(), tableId, value: 10, productId: productId);
        db.DiscountTableRules.AddRange(ruleGeneral, ruleCategory, ruleBrand, ruleProduct);

        await db.SaveChangesAsync();

        var svc = CreateService(db);
        var result = await svc.ResolveAsync(TenantId, new DiscountResolverRequest { CustomerId = customerId, SoldAt = DateTimeOffset.UtcNow }, CancellationToken.None);

        Assert.NotNull(result.EffectiveDiscount);
        Assert.Equal(ruleProduct.Id, result.EffectiveDiscount!.DiscountRuleId);
        Assert.Equal("product", result.EffectiveDiscount.Specificity);
    }

    [Fact]
    public async Task Empate_final_vence_regra_mais_recente()
    {
        await using var db = TestDbFactory.CreateContext();

        var customerId = Guid.NewGuid();
        var tableId = Guid.NewGuid();

        db.Customers.Add(CreateCustomer(customerId));
        db.DiscountTables.Add(new DiscountTable { Id = tableId, TenantId = TenantId, Name = "T", Scope = "commercial", Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-10), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });
        db.CustomerDiscountTableLinks.Add(new CustomerDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerId = customerId, DiscountTableId = tableId, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });

        var older = CreateRule(Guid.NewGuid(), tableId, value: 10, updatedAt: DateTimeOffset.UtcNow.AddDays(-5));
        var newer = CreateRule(Guid.NewGuid(), tableId, value: 10, updatedAt: DateTimeOffset.UtcNow.AddDays(-1));
        db.DiscountTableRules.AddRange(older, newer);

        await db.SaveChangesAsync();

        var svc = CreateService(db);
        var result = await svc.ResolveAsync(TenantId, new DiscountResolverRequest { CustomerId = customerId, SoldAt = DateTimeOffset.UtcNow }, CancellationToken.None);

        Assert.NotNull(result.EffectiveDiscount);
        Assert.Equal(newer.Id, result.EffectiveDiscount!.DiscountRuleId);
    }

    [Fact]
    public async Task Regra_fora_da_vigencia_nao_entra()
    {
        await using var db = TestDbFactory.CreateContext();

        var soldAt = new DateTimeOffset(new DateTime(2026, 01, 10, 10, 0, 0, DateTimeKind.Utc));
        var soldAtDate = DateOnly.FromDateTime(soldAt.UtcDateTime);

        var customerId = Guid.NewGuid();
        var tableId = Guid.NewGuid();

        db.Customers.Add(CreateCustomer(customerId));
        db.DiscountTables.Add(new DiscountTable { Id = tableId, TenantId = TenantId, Name = "T", Scope = "commercial", Active = true, CreatedAt = soldAt.AddDays(-20), UpdatedAt = soldAt.AddDays(-1) });
        db.CustomerDiscountTableLinks.Add(new CustomerDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerId = customerId, DiscountTableId = tableId, Active = true, CreatedAt = soldAt.AddDays(-5), UpdatedAt = soldAt.AddDays(-1) });

        db.DiscountTableRules.AddRange(
            CreateRule(Guid.NewGuid(), tableId, value: 10, validFrom: soldAtDate.AddDays(-10), validUntil: soldAtDate.AddDays(-1)),
            CreateRule(Guid.NewGuid(), tableId, value: 20, validFrom: soldAtDate, validUntil: soldAtDate.AddDays(10))
        );

        await db.SaveChangesAsync();

        var svc = CreateService(db);
        var result = await svc.ResolveAsync(TenantId, new DiscountResolverRequest { CustomerId = customerId, SoldAt = soldAt }, CancellationToken.None);

        Assert.NotNull(result.EffectiveDiscount);
        Assert.Equal(20, result.EffectiveDiscount!.DiscountValue);
    }

    [Fact]
    public async Task Tabela_inativa_nao_entra()
    {
        await using var db = TestDbFactory.CreateContext();

        var customerId = Guid.NewGuid();
        var tableId = Guid.NewGuid();

        db.Customers.Add(CreateCustomer(customerId));
        db.DiscountTables.Add(new DiscountTable { Id = tableId, TenantId = TenantId, Name = "T", Scope = "commercial", Active = false, CreatedAt = DateTimeOffset.UtcNow.AddDays(-10), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });
        db.CustomerDiscountTableLinks.Add(new CustomerDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerId = customerId, DiscountTableId = tableId, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });
        db.DiscountTableRules.Add(CreateRule(Guid.NewGuid(), tableId, value: 10));

        await db.SaveChangesAsync();

        var svc = CreateService(db);
        var result = await svc.ResolveAsync(TenantId, new DiscountResolverRequest { CustomerId = customerId, SoldAt = DateTimeOffset.UtcNow }, CancellationToken.None);

        Assert.Null(result.EffectiveDiscount);
    }

    [Fact]
    public async Task Vinculo_soft_deleted_nao_entra()
    {
        await using var db = TestDbFactory.CreateContext();

        var customerId = Guid.NewGuid();
        var tableId = Guid.NewGuid();

        db.Customers.Add(CreateCustomer(customerId));
        db.DiscountTables.Add(new DiscountTable { Id = tableId, TenantId = TenantId, Name = "T", Scope = "commercial", Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-10), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });
        db.CustomerDiscountTableLinks.Add(new CustomerDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerId = customerId, DiscountTableId = tableId, Active = true, DeletedAt = DateTimeOffset.UtcNow.AddDays(-1), CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });
        db.DiscountTableRules.Add(CreateRule(Guid.NewGuid(), tableId, value: 10));

        await db.SaveChangesAsync();

        var svc = CreateService(db);
        var result = await svc.ResolveAsync(TenantId, new DiscountResolverRequest { CustomerId = customerId, SoldAt = DateTimeOffset.UtcNow }, CancellationToken.None);

        Assert.Null(result.EffectiveDiscount);
    }

    [Fact]
    public async Task Cliente_sem_regras_retorna_null()
    {
        await using var db = TestDbFactory.CreateContext();

        var customerId = Guid.NewGuid();
        var tableId = Guid.NewGuid();

        db.Customers.Add(CreateCustomer(customerId));
        db.DiscountTables.Add(new DiscountTable { Id = tableId, TenantId = TenantId, Name = "T", Scope = "commercial", Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-10), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });
        db.CustomerDiscountTableLinks.Add(new CustomerDiscountTableLink { Id = Guid.NewGuid(), TenantId = TenantId, CustomerId = customerId, DiscountTableId = tableId, Active = true, CreatedAt = DateTimeOffset.UtcNow.AddDays(-5), UpdatedAt = DateTimeOffset.UtcNow.AddDays(-1) });

        await db.SaveChangesAsync();

        var svc = CreateService(db);
        var result = await svc.ResolveAsync(TenantId, new DiscountResolverRequest { CustomerId = customerId, SoldAt = DateTimeOffset.UtcNow }, CancellationToken.None);

        Assert.Null(result.EffectiveDiscount);
    }

    [Fact]
    public async Task CustomerId_ausente_retorna_null_quando_sem_promocao()
    {
        await using var db = TestDbFactory.CreateContext();

        var svc = CreateService(db);
        var result = await svc.ResolveAsync(TenantId, new DiscountResolverRequest { CustomerId = null, AgreementId = null, SoldAt = DateTimeOffset.UtcNow }, CancellationToken.None);

        Assert.Null(result.EffectiveDiscount);
    }
}
