using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Controllers;
using OticaSaas.Application.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Common;
using OticaSaas.Application.Validation;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests.Domain;

public class ProductEvolutionDomainAndValidationTests
{
    [Theory]
    [InlineData("7891000315507", true, "7891000315507")]
    [InlineData("7891000315500", false, "Dígito verificador")]
    [InlineData("012345678905", true, "012345678905")]
    [InlineData("12345670", true, "12345670")]
    [InlineData("07891000315507", true, "07891000315507")]
    [InlineData("12345", false, "Comprimento")]
    [InlineData("789100031550A", false, "dígitos numéricos")]
    [InlineData("", false, "vazio")]
    public void GtinValidator_ShouldValidateCorrectly(string barcode, bool expectedValid, string expectedDetail)
    {
        var isValid = GtinValidator.IsValid(barcode, out var normalizedGtin, out var error);

        isValid.Should().Be(expectedValid);
        if (expectedValid)
        {
            normalizedGtin.Should().Be(expectedDetail);
            error.Should().BeEmpty();
        }
        else
        {
            error.Should().Contain(expectedDetail);
        }
    }

    [Fact]
    public void Product_ShouldHaveInitialVersionOne_AndSupportOCC()
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Name = "Armação RayBan Aviador",
            Sku = "RB-3025-GOLD",
            ProductType = "frame"
        };

        product.Version.Should().Be(1);
    }

    [Fact]
    public void Frame_ShouldSupportOpticalMeasures_A_B_DBL_ED_Temple()
    {
        var frame = new Frame
        {
            ProductId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            Model = "RB3025",
            EyeSize = 58.00m,
            MeasureB = 50.10m,
            Bridge = 14.00m,
            Ed = 64.20m,
            Temple = 135.00m,
            Material = "Metal",
            Color = "Dourado",
            Shape = "Aviador",
            Gender = "Unisex"
        };

        frame.EyeSize.Should().Be(58.00m);
        frame.MeasureB.Should().Be(50.10m);
        frame.Bridge.Should().Be(14.00m);
        frame.Ed.Should().Be(64.20m);
        frame.Temple.Should().Be(135.00m);
    }

    [Fact]
    public void ProductFiscalProfile_ShouldContainNcmCestAndOriginCode()
    {
        var fiscal = new ProductFiscalProfile
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            Ncm = "9003.11.00",
            Cest = "28.060.00",
            OriginCode = 0,
            CfopSaidaInterna = "5102"
        };

        fiscal.Ncm.Should().Be("9003.11.00");
        fiscal.Cest.Should().Be("28.060.00");
        fiscal.OriginCode.Should().Be(0);
    }

    [Fact]
    public void ProductSupplier_ShouldAssociateSupplierWithReferenceAndCost()
    {
        var productSupplier = new ProductSupplier
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            SupplierId = Guid.NewGuid(),
            SupplierProductCode = "FORN-SKU-998",
            SupplierReference = "REF-2026-X",
            LastCost = 145.50m,
            LeadTimeDays = 7,
            IsPreferred = true
        };

        productSupplier.SupplierProductCode.Should().Be("FORN-SKU-998");
        productSupplier.LastCost.Should().Be(145.50m);
        productSupplier.IsPreferred.Should().BeTrue();
    }
}
