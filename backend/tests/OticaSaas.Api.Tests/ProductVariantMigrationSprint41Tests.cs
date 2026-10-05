using System;
using System.Collections.Generic;
using FluentAssertions;
using OticaSaas.Application.DataMigrations.Product.Hash;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests;

public sealed class ProductVariantMigrationSprint41Tests
{
    [Fact]
    public void ProductBusinessHashCalculator_ProducesDeterministicHashForEquivalentData()
    {
        var calculator = new ProductBusinessHashCalculator();

        var variant1 = new VariantBusinessHashSnapshot("V1", "SKU-V1", "7891", "Preto", "52", null, true);
        var variant2 = new VariantBusinessHashSnapshot("V2", "SKU-V2", "7892", "Azul", "54", null, true);

        // Snapshot A
        var snapshotA = new ProductBusinessHashSnapshot(
            Version: 1,
            Name: "Produto Teste",
            Sku: "SKU-P1",
            Description: "Desc",
            Price: 100.0m,
            Cost: 50.0m,
            BrandId: "BRAND-1",
            CategoryId: "CAT-1",
            CollectionId: null,
            ProductType: "accessory",
            StockControl: true,
            IsActive: true,
            Attributes: "{\"optical\":true}",
            Variants: new List<VariantBusinessHashSnapshot> { variant1, variant2 }
        );

        // Snapshot B (equivalent, but variants shuffled and casing different on IDs)
        var snapshotB = new ProductBusinessHashSnapshot(
            Version: 1,
            Name: "Produto Teste",
            Sku: "SKU-P1",
            Description: "Desc",
            Price: 100.0m,
            Cost: 50.0m,
            BrandId: "brand-1",
            CategoryId: "cat-1",
            CollectionId: null,
            ProductType: "accessory",
            StockControl: true,
            IsActive: true,
            Attributes: "{\"optical\":true}",
            Variants: new List<VariantBusinessHashSnapshot> { variant2, variant1 }
        );

        string hashA = calculator.Calculate(snapshotA);
        string hashB = calculator.Calculate(snapshotB);

        hashA.Should().Be(hashB);
    }

    [Fact]
    public void ProductBusinessHashCalculator_ChangesHashWhenFieldsModified()
    {
        var calculator = new ProductBusinessHashCalculator();

        var variant1 = new VariantBusinessHashSnapshot("V1", "SKU-V1", "7891", "Preto", "52", null, true);

        var snapshotA = new ProductBusinessHashSnapshot(
            Version: 1,
            Name: "Produto Teste",
            Sku: "SKU-P1",
            Description: "Desc",
            Price: 100.0m,
            Cost: 50.0m,
            BrandId: "BRAND-1",
            CategoryId: "CAT-1",
            CollectionId: null,
            ProductType: "accessory",
            StockControl: true,
            IsActive: true,
            Attributes: null,
            Variants: new List<VariantBusinessHashSnapshot> { variant1 }
        );

        // Modify Price
        var snapshotB = snapshotA with { Price = 105.0m };
        string hashA = calculator.Calculate(snapshotA);
        string hashB = calculator.Calculate(snapshotB);

        hashA.Should().NotBe(hashB);
    }
}
