using System;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class SupplierInvoiceDatabaseConstraintsTests : PostgresTestBase
    {
        [Fact]
        public async Task Insert_WithAccessKeyLengthNot44_ThrowsPostgresException()
        {
            using var db = CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var supplierId = Guid.NewGuid();

            await SeedRequiredRelationsAsync(db, tenantId, branchId, supplierId: supplierId);

            var invoice = new SupplierInvoice
            {
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplierId,
                AccessKey = "123", // Invalid length (not 44)
                InvoiceNumber = "123",
                Series = "1",
                Model = "55",
                IssueDate = DateTime.UtcNow,
                Status = "PENDING_SUPPLIER_APPROVAL",
                SchemaValidationStatus = "VALIDATED",
                SignatureStatus = "VALID",
                AuthorizationStatus = "AUTHORIZED",
                TotalProducts = 100m,
                InvoiceTotal = 100m,
                XmlHash = "hash123456789012345678901234567890123456789012345678901234567890",
                ImportedAt = DateTimeOffset.UtcNow,
                ImportedBy = Guid.NewGuid(),
                Version = 1
            };

            db.SupplierInvoices.Add(invoice);
            
            Func<Task> act = async () => await db.SaveChangesAsync();
            (await act.Should().ThrowAsync<DbUpdateException>())
                .WithInnerException<PostgresException>()
                .Which.ConstraintName.Should().Be("CK_SupplierInvoice_AccessKey_Length");
        }

        [Fact]
        public async Task Insert_WithBothSupplierAndCandidateNull_ThrowsPostgresException()
        {
            using var db = CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();

            await SeedRequiredRelationsAsync(db, tenantId, branchId);

            var invoice = new SupplierInvoice
            {
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = null,          // Both null
                SupplierCandidateId = null, // Both null
                AccessKey = "35260712345678901234550010000000011000000000",
                InvoiceNumber = "123",
                Series = "1",
                Model = "55",
                IssueDate = DateTime.UtcNow,
                Status = "PENDING_SUPPLIER_APPROVAL",
                SchemaValidationStatus = "VALIDATED",
                SignatureStatus = "VALID",
                AuthorizationStatus = "AUTHORIZED",
                TotalProducts = 100m,
                InvoiceTotal = 100m,
                XmlHash = "hash123456789012345678901234567890123456789012345678901234567890",
                ImportedAt = DateTimeOffset.UtcNow,
                ImportedBy = Guid.NewGuid(),
                Version = 1
            };

            db.SupplierInvoices.Add(invoice);

            Func<Task> act = async () => await db.SaveChangesAsync();
            (await act.Should().ThrowAsync<DbUpdateException>())
                .WithInnerException<PostgresException>()
                .Which.ConstraintName.Should().Be("CK_SupplierInvoice_SupplierOrCandidate");
        }

        [Fact]
        public async Task Insert_WithSupplierOrCandidateFilled_Succeeds()
        {
            using var db = CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var supplierId = Guid.NewGuid();

            await SeedRequiredRelationsAsync(db, tenantId, branchId, supplierId: supplierId);

            // 1. Supplier filled, Candidate null -> Should succeed
            var invoice1 = new SupplierInvoice
            {
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplierId,
                SupplierCandidateId = null,
                AccessKey = "35260712345678901234550010000000011000000001",
                InvoiceNumber = "123",
                Series = "1",
                Model = "55",
                IssueDate = DateTime.UtcNow,
                Status = "PENDING_SUPPLIER_APPROVAL",
                SchemaValidationStatus = "VALIDATED",
                SignatureStatus = "VALID",
                AuthorizationStatus = "AUTHORIZED",
                TotalProducts = 100m,
                InvoiceTotal = 100m,
                XmlHash = "hash123456789012345678901234567890123456789012345678901234567891",
                ImportedAt = DateTimeOffset.UtcNow,
                ImportedBy = Guid.NewGuid(),
                Version = 1
            };

            db.SupplierInvoices.Add(invoice1);
            await db.SaveChangesAsync();

            // 2. Both Supplier and Candidate filled (post-approval historical case) -> Should succeed
            var candidate = new SupplierCandidate
            {
                TenantId = tenantId,
                Cnpj = "12345678000199",
                Name = "Candidato",
                ApprovedBy = Guid.NewGuid()
            };
            db.SupplierCandidates.Add(candidate);
            await db.SaveChangesAsync();

            var invoice2 = new SupplierInvoice
            {
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplierId,
                SupplierCandidateId = candidate.Id, // Both filled
                AccessKey = "35260712345678901234550010000000011000000002",
                InvoiceNumber = "124",
                Series = "1",
                Model = "55",
                IssueDate = DateTime.UtcNow,
                Status = "PENDING_SUPPLIER_APPROVAL",
                SchemaValidationStatus = "VALIDATED",
                SignatureStatus = "VALID",
                AuthorizationStatus = "AUTHORIZED",
                TotalProducts = 100m,
                InvoiceTotal = 100m,
                XmlHash = "hash123456789012345678901234567890123456789012345678901234567892",
                ImportedAt = DateTimeOffset.UtcNow,
                ImportedBy = Guid.NewGuid(),
                Version = 1
            };

            db.SupplierInvoices.Add(invoice2);
            await db.SaveChangesAsync();
        }
    }
}
