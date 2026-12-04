using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Common.Seeding;

public static class Gate09SyntheticSeeder
{
    public static async Task SeedAsync(AppDbContext db, ILogger logger, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[Gate09SyntheticSeeder] Iniciando seed idempotente das duas óticas sintéticas...");

        // 1. Garantir Catálogo de Permissões Canônicas no banco
        await PermissionCatalogSeed.SeedPermissionsAsync(db, logger, cancellationToken);

        // 2. Ótica A — Visão Nobre
        await SeedTenantAAsync(db, logger, cancellationToken);

        // 3. Ótica B — Rede Cristal
        await SeedTenantBAsync(db, logger, cancellationToken);

        logger.LogInformation("[Gate09SyntheticSeeder] Seed concluído com sucesso e isolamento estrito.");
    }

    private static async Task SeedTenantAAsync(AppDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        var tenantId = Gate09SyntheticTopology.TenantA_Id;
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant == null)
        {
            tenant = new Tenant
            {
                Id = tenantId,
                Name = "Ótica Visão Nobre",
                DomainSlug = "visao-nobre-test",
                Status = "active",
                SubscriptionStatus = "active",
                PlanCode = "ENTERPRISE",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Legal Entity / Company Profile
        var company = await db.CompanyProfiles.FirstOrDefaultAsync(c => c.TenantId == tenantId, cancellationToken);
        if (company == null)
        {
            company = new CompanyProfile
            {
                TenantId = tenantId,
                Cnpj = "11222333000199",
                CnpjRoot = "11222333",
                RazaoSocial = "Ótica Visão Nobre Ltda - E2E TEST",
                NomeFantasia = "Visão Nobre Homologação",
                InscricaoEstadual = "123456789",
                RegimeTributario = "SimplesNacional"
            };
            db.CompanyProfiles.Add(company);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Filial Matriz A1
        var branch = await db.Branches.FirstOrDefaultAsync(b => b.Id == Gate09SyntheticTopology.BranchA1_Id, cancellationToken);
        if (branch == null)
        {
            branch = new Branch
            {
                Id = Gate09SyntheticTopology.BranchA1_Id,
                TenantId = tenantId,
                Name = "Visão Nobre - Matriz Centro",
                Code = "VN-01",
                Cnpj = "11222333000199",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Branches.Add(branch);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Warehouse A1
        var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == Gate09SyntheticTopology.WarehouseA1_Id, cancellationToken);
        if (wh == null)
        {
            wh = new Warehouse
            {
                Id = Gate09SyntheticTopology.WarehouseA1_Id,
                TenantId = tenantId,
                BranchId = branch.Id,
                Name = "Depósito Matriz VN",
                Type = "STANDARD",
                IsActive = true
            };
            db.Warehouses.Add(wh);
            await db.SaveChangesAsync(cancellationToken);
        }

        // CashRegister A1
        var cr = await db.CashRegisters.FirstOrDefaultAsync(c => c.Id == Gate09SyntheticTopology.CashRegisterA1_Id, cancellationToken);
        if (cr == null)
        {
            cr = new CashRegister
            {
                Id = Gate09SyntheticTopology.CashRegisterA1_Id,
                TenantId = tenantId,
                BranchId = branch.Id,
                Code = "CX-VN-01",
                Name = "Caixa Balcão 1",
                Status = "active"
            };
            db.CashRegisters.Add(cr);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Perfis RBAC do Tenant A
        await ProfileSeed.SeedTenantProfilesAsync(db, tenantId, logger, cancellationToken);

        // Usuários Ótica A
        var pwHash = PasswordHasher.Hash(Gate09SyntheticTopology.DefaultSyntheticPassword);

        var gerente = await EnsureUserAsync(db, tenantId, branch.Id, Gate09SyntheticTopology.UserA_Gerente_Email, "Gerente Visão Nobre", "Gerente", pwHash, "Gerente de Loja", cancellationToken);
        var vendedor = await EnsureUserAsync(db, tenantId, branch.Id, Gate09SyntheticTopology.UserA_Vendedor_Email, "Vendedor Visão Nobre", "Vendedor", pwHash, "Vendedor / Consultor Óptico", cancellationToken);
        var caixa = await EnsureUserAsync(db, tenantId, branch.Id, Gate09SyntheticTopology.UserA_Caixa_Email, "Caixa Visão Nobre", "Caixa", pwHash, "Operador de Caixa", cancellationToken);
        var restrito = await EnsureUserAsync(db, tenantId, branch.Id, Gate09SyntheticTopology.UserA_Restrito_Email, "Usuário Sem Permissão Financeira", "Atendente", pwHash, "Atendente / Recepção", cancellationToken);

        // SellerProfile para o Vendedor
        var seller = await db.SellerProfiles.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.UserId == vendedor.Id, cancellationToken);
        if (seller == null)
        {
            seller = new SellerProfile
            {
                TenantId = tenantId,
                UserId = vendedor.Id,
                CommissionPercent = 2.5m,
                MonthlyGoalAmount = 50000m,
                Status = "active"
            };
            db.SellerProfiles.Add(seller);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Fornecedor A
        var supplier = await db.Suppliers.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Name == "Fornecedor Lux Óptica", cancellationToken);
        if (supplier == null)
        {
            supplier = new Supplier
            {
                TenantId = tenantId,
                Name = "Fornecedor Lux Óptica",
                Document = "22.333.444/0001-55",
                Email = "contato@luxoptica.test.example"
            };
            db.Suppliers.Add(supplier);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Marca A
        var brand = await db.ProductBrands.FirstOrDefaultAsync(b => b.TenantId == tenantId && b.Name == "Ray-Ban", cancellationToken);
        if (brand == null)
        {
            brand = new ProductBrand
            {
                TenantId = tenantId,
                Name = "Ray-Ban",
                NormalizedName = "RAY-BAN",
                Code = "RB",
                DefaultSupplierId = supplier.Id,
                IsActive = true
            };
            db.ProductBrands.Add(brand);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Categoria A
        var category = await db.ProductCategories.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Name == "Armações", cancellationToken);
        if (category == null)
        {
            category = new ProductCategory
            {
                TenantId = tenantId,
                Name = "Armações",
                NormalizedName = "ARMACOES",
                Code = "ARM",
                NodeType = "GROUP",
                IsActive = true
            };
            db.ProductCategories.Add(category);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Produtos Sintéticos Ótica A
        await EnsureProductWithStockAsync(db, tenantId, branch.Id, wh.Id, Gate09SyntheticTopology.ProductA_ArmacaoRayban_Id, "Armação Ray-Ban Aviator", "SKU-VN-RB-01", "frame", 650.00m, 280.00m, 15m, brand.Id, category.Id, cancellationToken);
        await EnsureProductWithStockAsync(db, tenantId, branch.Id, wh.Id, Gate09SyntheticTopology.ProductA_LenteEssilor_Id, "Lente Essilor Crizal 1.67", "SKU-VN-LEN-01", "lens", 890.00m, 320.00m, 20m, brand.Id, category.Id, cancellationToken);
        await EnsureProductWithStockAsync(db, tenantId, branch.Id, wh.Id, Gate09SyntheticTopology.ProductA_SolarOakley_Id, "Óculos Solar Oakley Holbrook", "SKU-VN-SOL-01", "frame", 750.00m, 310.00m, 10m, brand.Id, category.Id, cancellationToken);
        await EnsureProductWithStockAsync(db, tenantId, branch.Id, wh.Id, Gate09SyntheticTopology.ProductA_AcessorioLimpeza_Id, "Kit Limpeza Lentes Premium", "SKU-VN-ACE-01", "accessory", 45.00m, 12.00m, 50m, brand.Id, category.Id, cancellationToken);

        // Laboratório Ótica A
        var lab = await db.Laboratories.FirstOrDefaultAsync(l => l.Id == Gate09SyntheticTopology.LabA_Id, cancellationToken);
        if (lab == null)
        {
            lab = new Laboratory
            {
                Id = Gate09SyntheticTopology.LabA_Id,
                TenantId = tenantId,
                BranchId = branch.Id,
                Name = "Laboratório Óptico Master Visão",
                Document = "33.444.555/0001-66",
                Email = "lab.master@test.example",
                DefaultDeadlineDays = 5
            };
            db.Laboratories.Add(lab);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Médico Oftalmologista Ótica A
        var doc = await db.Doctors.FirstOrDefaultAsync(d => d.Id == Gate09SyntheticTopology.DoctorA_Id, cancellationToken);
        if (doc == null)
        {
            doc = new Doctor
            {
                Id = Gate09SyntheticTopology.DoctorA_Id,
                TenantId = tenantId,
                Name = "Dr. Carlos Eduardo Rocha",
                Crm = "CRM-SP 123456",
                Specialty = "Oftalmologia Geral",
                Email = "dr.carlos@test.example"
            };
            db.Doctors.Add(doc);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Tabela de Preços / Descontos
        var discountTable = await db.DiscountTables.FirstOrDefaultAsync(d => d.TenantId == tenantId && d.Name == "Tabela Padrão Visão Nobre", cancellationToken);
        if (discountTable == null)
        {
            discountTable = new DiscountTable
            {
                TenantId = tenantId,
                Name = "Tabela Padrão Visão Nobre",
                Scope = "commercial",
                DiscountType = "percentage",
                DiscountValue = 10.00m,
                Active = true
            };
            db.DiscountTables.Add(discountTable);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Clientes Sintéticos Ótica A: 1 com crédito aprovado (R$ 3.000), 1 sem crédito (0.00 fail-closed)
        await EnsureCustomerWithCreditAsync(db, tenantId, branch.Id, Gate09SyntheticTopology.CustomerA_ComCredito_Id, "Marcos Vinicius de Souza", "11122233344", "marcos.souza@test.example", 3000.00m, cancellationToken);
        await EnsureCustomerWithCreditAsync(db, tenantId, branch.Id, Gate09SyntheticTopology.CustomerA_SemCredito_Id, "Fernanda Lima de Oliveira", "22233344455", "fernanda.lima@test.example", 0.00m, cancellationToken);
    }

    private static async Task SeedTenantBAsync(AppDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        var tenantId = Gate09SyntheticTopology.TenantB_Id;
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant == null)
        {
            tenant = new Tenant
            {
                Id = tenantId,
                Name = "Rede Cristal Óticas",
                DomainSlug = "rede-cristal-test",
                Status = "active",
                SubscriptionStatus = "active",
                PlanCode = "ENTERPRISE",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Legal Entity B
        var company = await db.CompanyProfiles.FirstOrDefaultAsync(c => c.TenantId == tenantId, cancellationToken);
        if (company == null)
        {
            company = new CompanyProfile
            {
                TenantId = tenantId,
                Cnpj = "55666777000111",
                CnpjRoot = "55666777",
                RazaoSocial = "Rede Cristal Óptica e Cine Ltda - E2E TEST",
                NomeFantasia = "Rede Cristal Matriz",
                InscricaoEstadual = "987654321",
                RegimeTributario = "LucroPresumido"
            };
            db.CompanyProfiles.Add(company);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Filial 1: Matriz
        var branchB1 = await db.Branches.FirstOrDefaultAsync(b => b.Id == Gate09SyntheticTopology.BranchB1_Matriz_Id, cancellationToken);
        if (branchB1 == null)
        {
            branchB1 = new Branch
            {
                Id = Gate09SyntheticTopology.BranchB1_Matriz_Id,
                TenantId = tenantId,
                Name = "Rede Cristal - Filial Matriz",
                Code = "RC-01",
                Cnpj = "55666777000111",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Branches.Add(branchB1);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Warehouse B1
        var whB1 = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == Gate09SyntheticTopology.WarehouseB1_Id, cancellationToken);
        if (whB1 == null)
        {
            whB1 = new Warehouse
            {
                Id = Gate09SyntheticTopology.WarehouseB1_Id,
                TenantId = tenantId,
                BranchId = branchB1.Id,
                Name = "Depósito Central Cristal",
                Type = "STANDARD",
                IsActive = true
            };
            db.Warehouses.Add(whB1);
            await db.SaveChangesAsync(cancellationToken);
        }

        // CashRegister B1
        var crB1 = await db.CashRegisters.FirstOrDefaultAsync(c => c.Id == Gate09SyntheticTopology.CashRegisterB1_Id, cancellationToken);
        if (crB1 == null)
        {
            crB1 = new CashRegister
            {
                Id = Gate09SyntheticTopology.CashRegisterB1_Id,
                TenantId = tenantId,
                BranchId = branchB1.Id,
                Code = "CX-RC-01",
                Name = "Caixa Matriz Cristal",
                Status = "active"
            };
            db.CashRegisters.Add(crB1);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Filial 2: Shopping
        var branchB2 = await db.Branches.FirstOrDefaultAsync(b => b.Id == Gate09SyntheticTopology.BranchB2_Shopping_Id, cancellationToken);
        if (branchB2 == null)
        {
            branchB2 = new Branch
            {
                Id = Gate09SyntheticTopology.BranchB2_Shopping_Id,
                TenantId = tenantId,
                Name = "Rede Cristal - Filial Shopping",
                Code = "RC-02",
                Cnpj = "55666777000222",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Branches.Add(branchB2);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Warehouse B2
        var whB2 = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == Gate09SyntheticTopology.WarehouseB2_Id, cancellationToken);
        if (whB2 == null)
        {
            whB2 = new Warehouse
            {
                Id = Gate09SyntheticTopology.WarehouseB2_Id,
                TenantId = tenantId,
                BranchId = branchB2.Id,
                Name = "Depósito Loja Shopping",
                Type = "STANDARD",
                IsActive = true
            };
            db.Warehouses.Add(whB2);
            await db.SaveChangesAsync(cancellationToken);
        }

        // CashRegister B2
        var crB2 = await db.CashRegisters.FirstOrDefaultAsync(c => c.Id == Gate09SyntheticTopology.CashRegisterB2_Id, cancellationToken);
        if (crB2 == null)
        {
            crB2 = new CashRegister
            {
                Id = Gate09SyntheticTopology.CashRegisterB2_Id,
                TenantId = tenantId,
                BranchId = branchB2.Id,
                Code = "CX-RC-02",
                Name = "Caixa Shopping Cristal",
                Status = "active"
            };
            db.CashRegisters.Add(crB2);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Perfis RBAC do Tenant B
        await ProfileSeed.SeedTenantProfilesAsync(db, tenantId, logger, cancellationToken);

        // Usuários Ótica B
        var pwHash = PasswordHasher.Hash(Gate09SyntheticTopology.DefaultSyntheticPassword);

        // 1. Diretor com acesso total à rede (todas filiais)
        var diretor = await EnsureUserAsync(db, tenantId, branchB1.Id, Gate09SyntheticTopology.UserB_Diretor_Email, "Diretor Geral Cristal", "Diretoria", pwHash, "Diretor Executivo", cancellationToken);
        await EnsureBranchAccessAsync(db, tenantId, diretor.Id, branchB1.Id, cancellationToken);
        await EnsureBranchAccessAsync(db, tenantId, diretor.Id, branchB2.Id, cancellationToken);

        // 2. Gerente Matriz (restrito à Matriz)
        var gerenteMatriz = await EnsureUserAsync(db, tenantId, branchB1.Id, Gate09SyntheticTopology.UserB_GerenteMatriz_Email, "Gerente Matriz Cristal", "Gerência", pwHash, "Gerente de Loja", cancellationToken);
        await EnsureBranchAccessAsync(db, tenantId, gerenteMatriz.Id, branchB1.Id, cancellationToken);

        // 3. Gerente Shopping (restrito ao Shopping)
        var gerenteShopping = await EnsureUserAsync(db, tenantId, branchB2.Id, Gate09SyntheticTopology.UserB_GerenteShopping_Email, "Gerente Shopping Cristal", "Gerência", pwHash, "Gerente de Loja", cancellationToken);
        await EnsureBranchAccessAsync(db, tenantId, gerenteShopping.Id, branchB2.Id, cancellationToken);

        // 4. Vendedores por filial
        var vendB1 = await EnsureUserAsync(db, tenantId, branchB1.Id, Gate09SyntheticTopology.UserB_VendedorMatriz_Email, "Vendedor Matriz Cristal", "Vendas", pwHash, "Vendedor / Consultor Óptico", cancellationToken);
        await EnsureBranchAccessAsync(db, tenantId, vendB1.Id, branchB1.Id, cancellationToken);
        await EnsureSellerProfileAsync(db, tenantId, vendB1.Id, cancellationToken);

        var vendB2 = await EnsureUserAsync(db, tenantId, branchB2.Id, Gate09SyntheticTopology.UserB_VendedorShopping_Email, "Vendedor Shopping Cristal", "Vendas", pwHash, "Vendedor / Consultor Óptico", cancellationToken);
        await EnsureBranchAccessAsync(db, tenantId, vendB2.Id, branchB2.Id, cancellationToken);
        await EnsureSellerProfileAsync(db, tenantId, vendB2.Id, cancellationToken);

        // 5. Caixas por filial
        var caixaB1 = await EnsureUserAsync(db, tenantId, branchB1.Id, Gate09SyntheticTopology.UserB_CaixaMatriz_Email, "Caixa Matriz Cristal", "Caixa", pwHash, "Operador de Caixa", cancellationToken);
        await EnsureBranchAccessAsync(db, tenantId, caixaB1.Id, branchB1.Id, cancellationToken);

        var caixaB2 = await EnsureUserAsync(db, tenantId, branchB2.Id, Gate09SyntheticTopology.UserB_CaixaShopping_Email, "Caixa Shopping Cristal", "Caixa", pwHash, "Operador de Caixa", cancellationToken);
        await EnsureBranchAccessAsync(db, tenantId, caixaB2.Id, branchB2.Id, cancellationToken);

        // Fornecedor B
        var supplierB = await db.Suppliers.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Name == "Fornecedor Cristal Vision Lab", cancellationToken);
        if (supplierB == null)
        {
            supplierB = new Supplier
            {
                TenantId = tenantId,
                Name = "Fornecedor Cristal Vision Lab",
                Document = "66.777.888/0001-22",
                Email = "fornecedor@cristalvision.test.example"
            };
            db.Suppliers.Add(supplierB);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Marca B
        var brandB = await db.ProductBrands.FirstOrDefaultAsync(b => b.TenantId == tenantId && b.Name == "Prada Eyewear", cancellationToken);
        if (brandB == null)
        {
            brandB = new ProductBrand
            {
                TenantId = tenantId,
                Name = "Prada Eyewear",
                NormalizedName = "PRADA EYEWEAR",
                Code = "PRADA",
                DefaultSupplierId = supplierB.Id,
                IsActive = true
            };
            db.ProductBrands.Add(brandB);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Categoria B
        var catB = await db.ProductCategories.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Name == "Armações Griffe", cancellationToken);
        if (catB == null)
        {
            catB = new ProductCategory
            {
                TenantId = tenantId,
                Name = "Armações Griffe",
                NormalizedName = "ARMACOES GRIFFE",
                Code = "ARM-GRIFFE",
                NodeType = "GROUP",
                IsActive = true
            };
            db.ProductCategories.Add(catB);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Produtos Sintéticos B com estoques separados entre Matriz (B1) e Shopping (B2)
        await EnsureProductWithStockAsync(db, tenantId, branchB1.Id, whB1.Id, Gate09SyntheticTopology.ProductB_ArmacaoPrada_Id, "Armação Prada Cinema", "SKU-RC-PRD-01", "frame", 1450.00m, 620.00m, 25m, brandB.Id, catB.Id, cancellationToken);
        // Na filial shopping, estoque inicial menor para teste de transferência entre filiais
        await EnsureStockBalanceAsync(db, tenantId, branchB2.Id, whB2.Id, Gate09SyntheticTopology.ProductB_ArmacaoPrada_Id, 5m, 620.00m, cancellationToken);

        await EnsureProductWithStockAsync(db, tenantId, branchB1.Id, whB1.Id, Gate09SyntheticTopology.ProductB_LenteZeiss_Id, "Lente Zeiss Photofusion X", "SKU-RC-ZSS-01", "lens", 1250.00m, 480.00m, 30m, brandB.Id, catB.Id, cancellationToken);
        await EnsureStockBalanceAsync(db, tenantId, branchB2.Id, whB2.Id, Gate09SyntheticTopology.ProductB_LenteZeiss_Id, 8m, 480.00m, cancellationToken);

        await EnsureProductWithStockAsync(db, tenantId, branchB1.Id, whB1.Id, Gate09SyntheticTopology.ProductB_SolarRayban_Id, "Óculos Solar Ray-Ban Clubmaster", "SKU-RC-SOL-01", "frame", 820.00m, 350.00m, 18m, brandB.Id, catB.Id, cancellationToken);
        await EnsureProductWithStockAsync(db, tenantId, branchB1.Id, whB1.Id, Gate09SyntheticTopology.ProductB_AcessorioEstojo_Id, "Estojo Couro Rígido Cristal", "SKU-RC-ACE-01", "accessory", 65.00m, 18.00m, 40m, brandB.Id, catB.Id, cancellationToken);

        // Laboratório Ótica B
        var labB = await db.Laboratories.FirstOrDefaultAsync(l => l.Id == Gate09SyntheticTopology.LabB_Id, cancellationToken);
        if (labB == null)
        {
            labB = new Laboratory
            {
                Id = Gate09SyntheticTopology.LabB_Id,
                TenantId = tenantId,
                BranchId = branchB1.Id,
                Name = "Laboratório Industrial Zeiss Cristal",
                Document = "77.888.999/0001-33",
                Email = "lab.zeiss@test.example",
                DefaultDeadlineDays = 4
            };
            db.Laboratories.Add(labB);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Médico Oftalmologista Ótica B
        var docB = await db.Doctors.FirstOrDefaultAsync(d => d.Id == Gate09SyntheticTopology.DoctorB_Id, cancellationToken);
        if (docB == null)
        {
            docB = new Doctor
            {
                Id = Gate09SyntheticTopology.DoctorB_Id,
                TenantId = tenantId,
                Name = "Dra. Beatriz Helena Castro",
                Crm = "CRM-SP 654321",
                Specialty = "Cirurgia Refrativa e Lentes",
                Email = "dra.beatriz@test.example"
            };
            db.Doctors.Add(docB);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Clientes Sintéticos Ótica B
        await EnsureCustomerWithCreditAsync(db, tenantId, branchB1.Id, Gate09SyntheticTopology.CustomerB_ComCredito_Id, "Rodrigo Albuquerque Mendes", "33344455566", "rodrigo.mendes@test.example", 5000.00m, cancellationToken);
        await EnsureCustomerWithCreditAsync(db, tenantId, branchB1.Id, Gate09SyntheticTopology.CustomerB_SemCredito_Id, "Juliana Paes Fontes", "44455566677", "juliana.fontes@test.example", 0.00m, cancellationToken);

        // Contas a Receber e Pagar de Teste para o Tenant B
        await EnsureFinancialsBAsync(db, tenantId, branchB1.Id, cancellationToken);
    }

    private static async Task<User> EnsureUserAsync(
        AppDbContext db,
        Guid tenantId,
        Guid branchId,
        string email,
        string name,
        string jobTitle,
        string passwordHash,
        string profileTemplateName,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Email == email, cancellationToken);
        if (user == null)
        {
            user = new User
            {
                TenantId = tenantId,
                Email = email,
                Name = name,
                JobTitle = jobTitle,
                PrimaryBranchId = branchId,
                PasswordHash = passwordHash,
                MustChangePassword = false,
                Status = "active",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Users.Add(user);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Vincular ao perfil correspondente
        var profile = await db.Profiles.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Name == profileTemplateName, cancellationToken);
        if (profile != null)
        {
            var userProfile = await db.UserProfiles.FirstOrDefaultAsync(up => up.TenantId == tenantId && up.UserId == user.Id && up.ProfileId == profile.Id, cancellationToken);
            if (userProfile == null)
            {
                userProfile = new UserProfile
                {
                    TenantId = tenantId,
                    UserId = user.Id,
                    ProfileId = profile.Id,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                db.UserProfiles.Add(userProfile);
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        return user;
    }

    private static async Task EnsureBranchAccessAsync(AppDbContext db, Guid tenantId, Guid userId, Guid branchId, CancellationToken cancellationToken)
    {
        var access = await db.UserBranchAccesses.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.UserId == userId && a.BranchId == branchId, cancellationToken);
        if (access == null)
        {
            access = new UserBranchAccess
            {
                TenantId = tenantId,
                UserId = userId,
                BranchId = branchId,
                CreatedAt = DateTimeOffset.UtcNow
            };
            db.UserBranchAccesses.Add(access);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task EnsureSellerProfileAsync(AppDbContext db, Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        var seller = await db.SellerProfiles.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.UserId == userId, cancellationToken);
        if (seller == null)
        {
            seller = new SellerProfile
            {
                TenantId = tenantId,
                UserId = userId,
                CommissionPercent = 3.0m,
                MonthlyGoalAmount = 60000m,
                Status = "active"
            };
            db.SellerProfiles.Add(seller);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task EnsureProductWithStockAsync(
        AppDbContext db,
        Guid tenantId,
        Guid branchId,
        Guid warehouseId,
        Guid productId,
        string name,
        string sku,
        string productType,
        decimal price,
        decimal cost,
        decimal initialQty,
        Guid? brandId,
        Guid? categoryId,
        CancellationToken cancellationToken)
    {
        var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (prod == null)
        {
            prod = new Product
            {
                Id = productId,
                TenantId = tenantId,
                Name = name,
                Sku = sku,
                ProductType = productType,
                Price = price,
                Cost = cost,
                BrandId = brandId,
                CategoryId = categoryId,
                Status = "active",
                StockControl = true
            };
            db.Products.Add(prod);
            await db.SaveChangesAsync(cancellationToken);
        }

        await EnsureStockBalanceAsync(db, tenantId, branchId, warehouseId, productId, initialQty, cost, cancellationToken);
    }

    private static async Task EnsureStockBalanceAsync(
        AppDbContext db,
        Guid tenantId,
        Guid branchId,
        Guid warehouseId,
        Guid productId,
        decimal initialQty,
        decimal unitCost,
        CancellationToken cancellationToken)
    {
        var balance = await db.StockBalances.FirstOrDefaultAsync(b => b.TenantId == tenantId && b.BranchId == branchId && b.ProductId == productId, cancellationToken);
        if (balance == null)
        {
            balance = new StockBalance
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ProductId = productId,
                PhysicalQuantity = initialQty,
                ReservedQuantity = 0m,
                BlockedQuantity = 0m,
                QuarantineQuantity = 0m,
                AverageCost = unitCost,
                CostStatus = "FINAL",
                Status = "active"
            };
            db.StockBalances.Add(balance);

            // Registrar Kardex canônico inicial
            var movement = new StockMovement
            {
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ProductId = productId,
                MovementType = "INITIAL_BALANCE",
                PhysicalDelta = initialQty,
                PhysicalBefore = 0m,
                PhysicalAfter = initialQty,
                UnitCost = unitCost,
                Reason = "Saldo Inicial de Homologação Gate 09",
                Status = "posted"
            };
            db.StockMovements.Add(movement);

            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task EnsureCustomerWithCreditAsync(
        AppDbContext db,
        Guid tenantId,
        Guid branchId,
        Guid customerId,
        string name,
        string cpf,
        string email,
        decimal approvedLimit,
        CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == customerId, cancellationToken);
        if (customer == null)
        {
            customer = new Customer
            {
                Id = customerId,
                TenantId = tenantId,
                OriginBranchId = branchId,
                Name = name,
                Cpf = cpf,
                Email = email,
                CustomerType = "INDIVIDUAL"
            };
            db.Customers.Add(customer);
            await db.SaveChangesAsync(cancellationToken);
        }

        // CustomerCreditLimit (configuração)
        var limit = await db.CustomerCreditLimits.FirstOrDefaultAsync(l => l.TenantId == tenantId && l.CustomerId == customerId, cancellationToken);
        if (limit == null)
        {
            limit = new CustomerCreditLimit
            {
                TenantId = tenantId,
                CustomerId = customerId,
                CreditLimit = approvedLimit,
                AllowOverLimit = false,
                RequiresApprovalOverLimit = true,
                Active = true
            };
            db.CustomerCreditLimits.Add(limit);
            await db.SaveChangesAsync(cancellationToken);
        }

        // CustomerCreditProfile (motor de crédito fail-closed)
        var profile = await db.CustomerCreditProfiles.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CustomerId == customerId, cancellationToken);
        if (profile == null)
        {
            profile = new CustomerCreditProfile
            {
                TenantId = tenantId,
                CustomerId = customerId,
                ApprovedCreditLimit = approvedLimit,
                CachedCurrentExposure = 0m,
                CachedReservedExposure = 0m,
                Status = CreditStatus.ACTIVE,
                Score = 750,
                RiskClass = approvedLimit > 0 ? CreditRiskClass.LOW : CreditRiskClass.HIGH
            };
            db.CustomerCreditProfiles.Add(profile);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task EnsureFinancialsBAsync(AppDbContext db, Guid tenantId, Guid branchId, CancellationToken cancellationToken)
    {
        var rec = await db.FinancialReceivables.FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Description == "Duplicata Comercial Simulação Rede Cristal", cancellationToken);
        if (rec == null)
        {
            rec = new FinancialReceivable
            {
                TenantId = tenantId,
                BranchId = branchId,
                Description = "Duplicata Comercial Simulação Rede Cristal",
                Amount = 1500.00m,
                OriginalAmount = 1500.00m,
                PaidAmount = 0m,
                IssueDate = DateOnly.FromDateTime(DateTime.Today),
                DueDate = DateOnly.FromDateTime(DateTime.Today.AddDays(30)),
                Status = "OPEN",
                Source = "manual"
            };
            db.FinancialReceivables.Add(rec);
        }

        var pay = await db.FinancialPayables.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Description == "Fornecedor Lentes Cristal - Parcela 1", cancellationToken);
        if (pay == null)
        {
            pay = new FinancialPayable
            {
                TenantId = tenantId,
                BranchId = branchId,
                Description = "Fornecedor Lentes Cristal - Parcela 1",
                Amount = 2800.00m,
                OriginalAmount = 2800.00m,
                PaidAmount = 0m,
                IssueDate = DateOnly.FromDateTime(DateTime.Today),
                DueDate = DateOnly.FromDateTime(DateTime.Today.AddDays(15)),
                CompetenceDate = DateOnly.FromDateTime(DateTime.Today),
                Status = "OPEN",
                Source = "manual"
            };
            db.FinancialPayables.Add(pay);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}

