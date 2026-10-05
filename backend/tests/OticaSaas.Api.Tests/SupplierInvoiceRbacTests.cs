using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using OticaSaas.Api.Controllers;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests
{
    [Collection("PostgresCollection")]
    public class SupplierInvoiceRbacTests
    {
        private readonly PostgresTestBase _fixture;
        private readonly Guid _tenantId = Guid.NewGuid();

        public SupplierInvoiceRbacTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
            using var context = _fixture.CreateContext();
            context.Database.Migrate();
        }

        [Fact]
        public async Task GetInvoice_DifferentTenantId_ReturnsNotFound()
        {
            using var db = _fixture.CreateContext();

            var otherTenantId = Guid.NewGuid();
            var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = otherTenantId, Name = "Supplier S/A", Document = "123_" + Guid.NewGuid().ToString("N").Substring(0, 6),  };
            db.Suppliers.Add(supplier);

            // Seed invoice with a different tenant ID
            var invoice = new SupplierInvoice
            {
                Id = Guid.NewGuid(),
                TenantId = otherTenantId, // Different tenant
                BranchId = Guid.NewGuid(),
                SupplierId = supplier.Id,
                AccessKey = "35260812345678901234550010000123451000" + Guid.NewGuid().ToString("N").Substring(0, 6),
                InvoiceNumber = "123",
                Series = "1",
                Model = "55",
                Status = "READY"
            };
            db.SupplierInvoices.Add(invoice);
            await db.SaveChangesAsync();

            var controller = new SupplierInvoicesController(
                db,
                new Mock<ISupplierInvoiceImportService>().Object,
                new Mock<ISupplierInvoiceMappingService>().Object,
                new Mock<ISupplierInvoiceDivergenceService>().Object,
                new Mock<IPrepareReceiptService>().Object);

            // Set user claims with a different tenant
            var user = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
            {
                new Claim("tenant_id", _tenantId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())
            }, "mock"));

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };

            var result = await controller.GetInvoice(invoice.Id, CancellationToken.None);
            result.Should().BeOfType<NotFoundObjectResult>();
        }
    }
}
