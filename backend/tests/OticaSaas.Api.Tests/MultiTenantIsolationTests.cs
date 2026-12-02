using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Application.Common;

namespace OticaSaas.Api.Tests
{
    public class StubCurrentTenant : ICurrentTenant
    {
        public Guid? TenantId { get; set; }
        public bool IsAuthenticated => TenantId.HasValue && TenantId.Value != Guid.Empty;
    }

    public class MultiTenantIsolationTests
    {
        private AppDbContext CreateInMemoryDbContext(ICurrentTenant currentTenant)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options, null, currentTenant);
        }

        [Fact]
        public async Task SaveChanges_SameTenant_Success()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            var stubTenant = new StubCurrentTenant { TenantId = tenantId };
            using var db = CreateInMemoryDbContext(stubTenant);

            var customer = new Customer
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Cliente Empresa A"
            };

            // Act
            db.Customers.Add(customer);
            await db.SaveChangesAsync();

            // Assert
            var saved = await db.Customers.FirstOrDefaultAsync(c => c.Id == customer.Id);
            Assert.NotNull(saved);
            Assert.Equal(tenantId, saved.TenantId);
        }

        [Fact]
        public async Task SaveChanges_CrossTenantWrite_ThrowsTenantWriteViolation()
        {
            // Arrange
            var tenantA = Guid.NewGuid();
            var tenantB = Guid.NewGuid();
            var stubTenant = new StubCurrentTenant { TenantId = tenantA }; // Autenticado como Tenant A
            using var db = CreateInMemoryDbContext(stubTenant);

            var customerB = new Customer
            {
                Id = Guid.NewGuid(),
                TenantId = tenantB, // Tentativa de persistir com Tenant B
                Name = "Cliente Empresa B Injetado"
            };

            // Act & Assert
            db.Customers.Add(customerB);
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            Assert.Contains("TENANT_WRITE_VIOLATION", ex.Message);
        }

        [Fact]
        public async Task SaveChanges_CrossTenantModification_ThrowsTenantWriteViolation()
        {
            // Arrange
            var tenantA = Guid.NewGuid();
            var tenantB = Guid.NewGuid();

            var stubTenantA = new StubCurrentTenant { TenantId = tenantA };
            using var db = CreateInMemoryDbContext(stubTenantA);

            // Grava entidade como Tenant B inicialmente sem guard ativo
            var customerB = new Customer
            {
                Id = Guid.NewGuid(),
                TenantId = tenantB,
                Name = "Cliente Empresa B"
            };
            db.Entry(customerB).State = EntityState.Unchanged;

            // Tentativa de alterar o cliente da Empresa B estando autenticado na Empresa A
            customerB.Name = "Cliente Empresa B Alterado por A";

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            Assert.Contains("TENANT_WRITE_VIOLATION", ex.Message);
        }

        [Fact]
        public async Task SaveChanges_EmptyTenant_ThrowsTenantWriteViolation()
        {
            using var db = CreateInMemoryDbContext(new StubCurrentTenant { TenantId = Guid.NewGuid() });
            db.Customers.Add(new Customer { Id = Guid.NewGuid(), TenantId = Guid.Empty, Name = "Invalid" });
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            Assert.Contains("TENANT_WRITE_VIOLATION", ex.Message);
        }

        [Fact]
        public async Task SaveChanges_CrossTenantDelete_ThrowsTenantWriteViolation()
        {
            using var db = CreateInMemoryDbContext(new StubCurrentTenant { TenantId = Guid.NewGuid() });
            var foreign = new Customer { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), Name = "Foreign" };
            db.Attach(foreign);
            db.Remove(foreign);
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            Assert.Contains("TENANT_WRITE_VIOLATION", ex.Message);
        }

        [Fact]
        public async Task SaveChanges_ReassignForeignTenant_ThrowsTenantWriteViolation()
        {
            var tenant = Guid.NewGuid();
            using var db = CreateInMemoryDbContext(new StubCurrentTenant { TenantId = tenant });
            var foreign = new Customer { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), Name = "Foreign" };
            db.Attach(foreign);
            foreign.TenantId = tenant;
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
            Assert.Contains("TENANT_WRITE_VIOLATION", ex.Message);
        }
    }
}
