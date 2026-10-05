using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class SupplierCandidatePostgresTests : PostgresTestBase
    {
        [Fact]
        public async Task CandidateGovernance_FullLifecycleTests_Postgres()
        {
            using var db = CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var operatorId = Guid.NewGuid();
            var approverId = Guid.NewGuid();

            await SeedRequiredRelationsAsync(db, tenantId, branchId);

            var service = new SupplierCandidateService(db);

            // 1. Create candidate
            var candidate = await service.CreateCandidateAsync(
                tenantId,
                branchId,
                "12345678000199",
                "Fornecedor Candidato S/A",
                "IE-12345",
                "Rua Teste, 100",
                operatorId,
                CancellationToken.None
            );

            candidate.Should().NotBeNull();
            candidate.Status.Should().Be("PENDING_REVIEW");
            candidate.Cnpj.Should().Be("12345678000199");

            // 2. Self approval attempt should fail
            Func<Task> selfApprove = async () => await service.ApproveCandidateAsync(tenantId, candidate.Id, operatorId, CancellationToken.None);
            await selfApprove.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*Auto-aprovação não é permitida*");

            // 3. Setup a pending invoice linked to this candidate
            var invoice = new SupplierInvoice
            {
                TenantId = tenantId,
                BranchId = branchId,
                SupplierCandidateId = candidate.Id,
                AccessKey = "35260712345678901234550010000000011000000000",
                InvoiceNumber = "12345",
                Series = "1",
                Model = "55",
                IssueDate = DateTime.UtcNow,
                Status = "PENDING_SUPPLIER_APPROVAL",
                SchemaValidationStatus = "VALIDATED",
                SignatureStatus = "VALID",
                AuthorizationStatus = "PENDING_SEFAZ",
                TotalProducts = 100m,
                FreightAmount = 0m,
                InsuranceAmount = 0m,
                DiscountAmount = 0m,
                OtherExpensesAmount = 0m,
                TotalTaxes = 10m,
                InvoiceTotal = 100m,
                XmlHash = "hash123456789012345678901234567890123456789012345678901234567890",
                ImportedAt = DateTimeOffset.UtcNow,
                ImportedBy = operatorId,
                Version = 1
            };
            db.SupplierInvoices.Add(invoice);
            await db.SaveChangesAsync();

            // 4. Approved by another user
            await service.ApproveCandidateAsync(tenantId, candidate.Id, approverId, CancellationToken.None);

            // 5. Reload candidate and check status
            var approvedCandidate = await db.SupplierCandidates.FindAsync(candidate.Id);
            approvedCandidate!.Status.Should().Be("APPROVED");
            approvedCandidate.ApprovedBy.Should().Be(approverId);
            approvedCandidate.ApprovedAt.Should().NotBeNull();

            // 6. Check if actual Supplier was created
            var supplier = await db.Suppliers.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Document == "12345678000199");
            supplier.Should().NotBeNull();
            supplier!.Name.Should().Be("Fornecedor Candidato S/A");

            // 7. Check if invoice was updated to link to the new Supplier, preserving Candidate ID historically
            var updatedInvoice = await db.SupplierInvoices.FindAsync(invoice.Id);
            updatedInvoice!.SupplierId.Should().Be(supplier.Id);
            updatedInvoice.SupplierCandidateId.Should().Be(candidate.Id);
        }
    }
}
