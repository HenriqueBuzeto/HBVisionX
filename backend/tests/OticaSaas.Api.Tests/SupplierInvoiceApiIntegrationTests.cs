using System;
using System.IO;
using System.Security.Claims;
using System.Text;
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
    public class SupplierInvoiceApiIntegrationTests
    {
        private readonly PostgresTestBase _fixture;
        private readonly Mock<ISupplierInvoiceImportService> _mockImport;
        private readonly Mock<ISupplierInvoiceMappingService> _mockMapping;
        private readonly Mock<ISupplierInvoiceDivergenceService> _mockDivergence;
        private readonly Mock<IPrepareReceiptService> _mockPrepare;
        private readonly SupplierInvoicesController _controller;
        private readonly Guid _tenantId = Guid.NewGuid();
        private readonly Guid _userId = Guid.NewGuid();

        public SupplierInvoiceApiIntegrationTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
            using var context = _fixture.CreateContext();
            context.Database.Migrate();

            _mockImport = new Mock<ISupplierInvoiceImportService>();
            _mockMapping = new Mock<ISupplierInvoiceMappingService>();
            _mockDivergence = new Mock<ISupplierInvoiceDivergenceService>();
            _mockPrepare = new Mock<IPrepareReceiptService>();

            _controller = new SupplierInvoicesController(
                context,
                _mockImport.Object,
                _mockMapping.Object,
                _mockDivergence.Object,
                _mockPrepare.Object);

            // Mock User context
            var user = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
            {
                new Claim("tenant_id", _tenantId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, _userId.ToString())
            }, "mock"));

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };
        }

        [Fact]
        public async Task ImportXml_NoIdempotencyHeader_ReturnsBadRequest()
        {
            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.Length).Returns(100);
            fileMock.Setup(f => f.FileName).Returns("invoice.xml");

            var result = await _controller.ImportXml(Guid.NewGuid(), fileMock.Object, CancellationToken.None);
            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task ImportXml_WithIdempotencyHeader_ReturnsAccepted()
        {
            var fileMock = new Mock<IFormFile>();
            fileMock.Setup(f => f.Length).Returns(100);
            fileMock.Setup(f => f.FileName).Returns("invoice.xml");
            fileMock.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(Encoding.UTF8.GetBytes("<xml/>")));

            _controller.Request.Headers["X-Idempotency-Key"] = "idemp-api-key";

            _mockImport.Setup(s => s.SubmitImportJobAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<long>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Guid.NewGuid());

            var result = await _controller.ImportXml(Guid.NewGuid(), fileMock.Object, CancellationToken.None);
            result.Should().BeOfType<AcceptedResult>();
        }
    }
}
