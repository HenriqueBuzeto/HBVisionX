using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Common;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("admin/demo")]
[Route("api/admin/demo")]
public sealed class AdminDemoController : ControllerBase
{
    private readonly DemoDataService _demo;
    private readonly AppDbContext _db;

    public AdminDemoController(DemoDataService demo, AppDbContext db)
    {
        _demo = demo;
        _db = db;
    }

    [HttpPost("seed")]
    public async Task<ActionResult> Seed(CancellationToken cancellationToken)
    {
        var result = await _demo.EnsureSeededAsync(cancellationToken);
        return Ok(new { success = true, message = "Dados demo criados com sucesso.", result });
    }

    [HttpPost("reset")]
    public async Task<ActionResult> Reset(CancellationToken cancellationToken)
    {
        await _demo.ResetAsync(cancellationToken);
        return Ok(new { success = true, message = "Dados demo resetados com sucesso." });
    }

    [HttpGet("permissions")]
    public async Task<ActionResult> GetPermissions(CancellationToken cancellationToken)
    {
        var permissions = await _db.Permissions
            .AsNoTracking()
            .OrderBy(p => p.SortOrder)
            .Select(p => new
            {
                p.Id,
                p.Code,
                p.Module,
                p.Resource,
                p.Action,
                p.DisplayName
            })
            .ToListAsync(cancellationToken);

        return Ok(permissions);
    }

    [HttpGet("profile-permissions")]
    public async Task<ActionResult> GetProfilePermissions(CancellationToken cancellationToken)
    {
        var profilePermissions = await _db.ProfilePermissions
            .AsNoTracking()
            .Include(pp => pp.Permission)
            .Include(pp => pp.Profile)
            .OrderBy(pp => pp.ProfileId)
            .Select(pp => new
            {
                pp.ProfileId,
                pp.PermissionId,
                ProfileName = pp.Profile.Name,
                PermissionCode = pp.Permission.Code,
                PermissionModule = pp.Permission.Module,
                PermissionResource = pp.Permission.Resource,
                PermissionAction = pp.Permission.Action,
                pp.AccessMode
            })
            .ToListAsync(cancellationToken);

        return Ok(profilePermissions);
    }

    [HttpGet("user-profiles")]
    public async Task<ActionResult> GetUserProfiles(CancellationToken cancellationToken)
    {
        var userProfiles = await _db.UserProfiles
            .AsNoTracking()
            .Include(up => up.User)
            .Include(up => up.Profile)
            .OrderBy(up => up.UserId)
            .Select(up => new
            {
                up.UserId,
                UserEmail = up.User.Email,
                up.ProfileId,
                ProfileName = up.Profile.Name,
                up.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(userProfiles);
    }

    [HttpGet("tables")]
    public async Task<ActionResult> GetTables(CancellationToken cancellationToken)
    {
        var tables = await _db.Database
            .SqlQueryRaw<string>("SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' ORDER BY table_name")
            .ToListAsync(cancellationToken);

        return Ok(tables);
    }

    [HttpPost("seed-sales")]
    public async Task<ActionResult> SeedSales(CancellationToken cancellationToken)
    {
        var tenantId = DemoDataService.GetDemoTenantId();
        var now = DateTimeOffset.UtcNow;
        var faker = new Bogus.Faker("pt_BR");
        var random = new Random();

        // Verificar se já existem branches
        var branches = await _db.Branches
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .ToListAsync(cancellationToken);

        if (branches.Count == 0)
        {
            // Criar branch de teste
            var branch = new OticaSaas.Domain.Entities.Branch
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Matriz Centro",
                Code = "MATRIZ",
                Address = System.Text.Json.JsonSerializer.Serialize(new { city = "São Paulo", state = "SP", street = "Av. Paulista", number = "1000" }),
                CreatedAt = now,
                UpdatedAt = now,
                DeletedAt = null
            };
            _db.Branches.Add(branch);
            await _db.SaveChangesAsync(cancellationToken);
            branches = new List<OticaSaas.Domain.Entities.Branch> { branch };
        }

        // Verificar se já existem usuários
        var users = await _db.Users
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .ToListAsync(cancellationToken);

        if (users.Count == 0)
        {
            // Criar usuário de teste
            var passwordHash = OticaSaas.Api.Common.PasswordHasher.Hash("Admin@123456");
            var user = new OticaSaas.Domain.Entities.User
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Email = "admin@oticasaas.com",
                Name = "Admin Demo",
                PasswordHash = passwordHash,
                MustChangePassword = false,
                Status = "active",
                CreatedAt = now,
                UpdatedAt = now,
                DeletedAt = null
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync(cancellationToken);
            users = new List<OticaSaas.Domain.Entities.User> { user };
        }

        // Verificar se já existem produtos
        var products = await _db.Products
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .Select(x => new { x.Id, x.Name, x.Price })
            .ToListAsync(cancellationToken);

        if (products.Count == 0)
        {
            // Criar produtos de teste
            for (var i = 0; i < 20; i++)
            {
                var price = faker.Random.Decimal(99, 1599);
                var cost = Math.Round(price * faker.Random.Decimal(0.45m, 0.75m), 2);

                _db.Products.Add(new OticaSaas.Domain.Entities.Product
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    Sku = $"SKU-{faker.Random.AlphaNumeric(8).ToUpperInvariant()}",
                    Name = $"{faker.Commerce.ProductName()} {faker.Random.Word()}",
                    Description = faker.Lorem.Sentence(),
                    Price = price,
                    Cost = cost,
                    BrandId = null,
                    CategoryId = null,
                    CollectionId = null,
                    Status = "active",
                    CreatedAt = now.AddDays(-faker.Random.Int(0, 365)),
                    UpdatedAt = now,
                    DeletedAt = null
                });
            }
            await _db.SaveChangesAsync(cancellationToken);

            // Recarregar produtos
            products = await _db.Products
                .AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
                .Select(x => new { x.Id, x.Name, x.Price })
                .ToListAsync(cancellationToken);
        }

        // Verificar se já existem clientes
        var customers = await _db.Customers
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (customers.Count == 0)
        {
            // Criar clientes de teste
            for (var i = 0; i < 15; i++)
            {
                _db.Customers.Add(new OticaSaas.Domain.Entities.Customer
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    Name = faker.Name.FullName(),
                    Cpf = faker.Random.ReplaceNumbers("###.###.###-##"),
                    Phone = faker.Phone.PhoneNumber(),
                    Email = faker.Internet.Email(),
                    Address = System.Text.Json.JsonSerializer.Serialize(new { city = faker.Address.City(), state = faker.Address.StateAbbr(), street = faker.Address.StreetAddress() }),
                    Tags = new[] { "cliente" },
                    Notes = "Cliente demo",
                    CustomerType = "individual",
                    BirthDate = new DateOnly(faker.Random.Int(1950, 2005), faker.Random.Int(1, 12), faker.Random.Int(1, 28)),
                    CreatedAt = now.AddDays(-faker.Random.Int(0, 365)),
                    UpdatedAt = now,
                    DeletedAt = null
                });
            }
            await _db.SaveChangesAsync(cancellationToken);

            // Recarregar clientes
            customers = await _db.Customers
                .AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
        }

        if (branches.Count == 0 || customers.Count == 0 || products.Count == 0 || users.Count == 0)
        {
            return BadRequest(new { success = false, message = "Dados insuficientes para criar vendas" });
        }

        // Criar sessões de caixa para cada branch
        var cashSessions = await _db.CashSessions
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        if (cashSessions.Count == 0)
        {
            foreach (var branch in branches)
            {
                var cashSession = new OticaSaas.Domain.Entities.CashSession
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = branch.Id,
                    CashId = $"CAIXA-{faker.Random.AlphaNumeric(6).ToUpperInvariant()}",
                    CashLabel = "Caixa Principal",
                    OperatorUserId = users[0].Id.ToString(),
                    OperatorName = users[0].Name,
                    Shift = "manha",
                    OpenedBy = users[0].Id,
                    Status = "open",
                    OpeningAmount = 0,
                    OpenedAt = now.AddDays(-30),
                    ClosedAt = null
                };
                _db.CashSessions.Add(cashSession);
                cashSessions.Add(cashSession);
            }
            await _db.SaveChangesAsync(cancellationToken);
        }

        // Criar vendas dos últimos 30 dias
        var sales = new List<OticaSaas.Domain.Entities.Sale>();
        var saleItems = new List<OticaSaas.Domain.Entities.SaleItem>();
        var salePayments = new List<OticaSaas.Domain.Entities.SalePayment>();
        var start = now.AddDays(-30);

        var currentSaleSeq = 1000;
        for (var day = 0; day < 30; day++)
        {
            var dayDate = start.AddDays(day);
            var salesCount = random.Next(3, 10); // 3 a 10 vendas por dia

            for (var i = 0; i < salesCount; i++)
            {
                currentSaleSeq++;
                var branch = branches[random.Next(branches.Count)];
                var customer = customers[random.Next(customers.Count)];
                var user = users[random.Next(users.Count)];
                var cashSession = cashSessions[random.Next(cashSessions.Count)];

                var sale = new OticaSaas.Domain.Entities.Sale
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = branch.Id,
                    CustomerId = customer,
                    SellerUserId = user.Id,
                    CashSessionId = cashSession.Id,
                    SaleNumber = currentSaleSeq.ToString(),
                    Status = "completed",
                    SubtotalAmount = 0,
                    DiscountAmount = 0,
                    TotalAmount = 0,
                    SoldAt = dayDate.AddHours(random.Next(8, 18)).AddMinutes(random.Next(0, 60)),
                    CreatedAt = dayDate.AddHours(random.Next(8, 18)).AddMinutes(random.Next(0, 60)),
                    UpdatedAt = dayDate.AddHours(random.Next(8, 18)).AddMinutes(random.Next(0, 60))
                };

                // Adicionar itens à venda
                var itemCount = random.Next(1, 4);
                for (var j = 0; j < itemCount; j++)
                {
                    var product = products[random.Next(products.Count)];
                    var quantity = random.Next(1, 3);
                    var price = product.Price ?? 0;

                    var saleItem = new OticaSaas.Domain.Entities.SaleItem
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        SaleId = sale.Id,
                        BranchId = branch.Id,
                        ProductId = product.Id,
                        Description = product.Name,
                        Quantity = quantity,
                        UnitPrice = price,
                        LineTotal = price * quantity,
                        DiscountPercentage = 0,
                        DiscountValue = 0
                    };

                    sale.TotalAmount += saleItem.LineTotal;
                    sale.SubtotalAmount += saleItem.LineTotal;
                    saleItems.Add(saleItem);
                }

                // Adicionar pagamento à venda
                var paymentMethods = new[] { "pix", "card", "cash" };
                var paymentMethod = paymentMethods[random.Next(paymentMethods.Length)];
                var salePayment = new OticaSaas.Domain.Entities.SalePayment
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    SaleId = sale.Id,
                    BranchId = branch.Id,
                    CashSessionId = cashSession.Id,
                    Method = paymentMethod,
                    Amount = sale.TotalAmount,
                    PaidAt = dayDate.AddHours(random.Next(8, 18)).AddMinutes(random.Next(0, 60)),
                    CreatedAt = dayDate.AddHours(random.Next(8, 18)).AddMinutes(random.Next(0, 60))
                };
                salePayments.Add(salePayment);

                sales.Add(sale);
            }
        }

        _db.Sales.AddRange(sales);
        _db.SaleItems.AddRange(saleItems);
        _db.SalePayments.AddRange(salePayments);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true, message = $"Criadas {sales.Count} vendas de teste nos últimos 30 dias." });
    }
}
