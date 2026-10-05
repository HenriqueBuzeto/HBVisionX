using Bogus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.Json;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Common;

public sealed class DemoDataService
{
    private const string DemoTenantName = "HB Studio Dev";
    private const string DemoPassword = "hique03@";

    private static readonly Guid DemoTenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly AppDbContext _db;
    private readonly DemoDataOptions _options;

    public DemoDataService(AppDbContext db, IOptions<DemoDataOptions> options)
    {
        _db = db;
        _options = options.Value;
    }

    private static string ToJson(object value)
    {
        return JsonSerializer.Serialize(value);
    }

    public async Task<DemoSeedResult> EnsureSeededForTenantAsync(Guid targetTenantId, CancellationToken cancellationToken)
    {
        Console.WriteLine($"[DemoDataService.EnsureSeededForTenantAsync] Starting seed process for Tenant {targetTenantId}...");

        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == targetTenantId, cancellationToken);
        if (tenant is null)
        {
            tenant = new Tenant
            {
                Id = targetTenantId,
                Name = "HB Studio Dev",
                Status = "active",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            _db.Tenants.Add(tenant);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var branches = await EnsureBranchesAsync(tenant.Id, cancellationToken);
        var users = await EnsureUsersAsync(tenant.Id, cancellationToken);
        await EnsureProfilesAndPermissionsAsync(tenant.Id, users, cancellationToken);

        var created = new DemoSeedCreatedCounts();

        created.Insurances = await EnsureInsurancesAsync(tenant.Id, cancellationToken);
        created.Suppliers = await EnsureSuppliersAsync(tenant.Id, cancellationToken);
        created.Laboratories = await EnsureLaboratoriesAsync(tenant.Id, cancellationToken);
        created.Doctors = await EnsureDoctorsAsync(tenant.Id, cancellationToken);
        created.Customers = await EnsureCustomersAsync(tenant.Id, cancellationToken);

        await EnsureCustomerGroupsAsync(tenant.Id, cancellationToken);
        await EnsureCustomerAgreementsAsync(tenant.Id, cancellationToken);

        var productData = await EnsureProductsAsync(tenant.Id, cancellationToken);
        created.ProductBrands = productData.brands;
        created.ProductCategories = productData.categories;
        created.ProductCollections = productData.collections;
        created.Products = productData.products;

        var now = DateTimeOffset.UtcNow;
        created.CashSessions = await EnsureCashSessionsAsync(tenant.Id, branches, users, now, cancellationToken);
        created.CashMovements = await EnsureCashMovementsAsync(tenant.Id, branches, users, now, cancellationToken);
        created.Sales = await EnsureSalesAsync(tenant.Id, branches, users, now, cancellationToken);

        await EnsureStockCoreAsync(tenant.Id, branches, users, now, cancellationToken);

        return new DemoSeedResult
        {
            TenantId = tenant.Id,
            TenantName = tenant.Name,
            BranchIds = branches.Select(b => b.Id).ToList(),
            UserEmails = users.Select(u => u.Email).ToList(),
            Password = DemoPassword,
            Created = created
        };
    }

    public async Task<DemoSeedResult> EnsureSeededAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("[DemoDataService.EnsureSeededAsync] Starting seed process...");
        EnsureEnabled();

        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == DemoTenantId, cancellationToken);
        if (tenant is null)
        {
            tenant = new Tenant
            {
                Id = DemoTenantId,
                Name = DemoTenantName,
                Status = "active",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            _db.Tenants.Add(tenant);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var branches = await EnsureBranchesAsync(tenant.Id, cancellationToken);
        var users = await EnsureUsersAsync(tenant.Id, cancellationToken);
        await EnsureProfilesAndPermissionsAsync(tenant.Id, users, cancellationToken);

        var created = new DemoSeedCreatedCounts();

        created.Insurances = await EnsureInsurancesAsync(tenant.Id, cancellationToken);
        created.Suppliers = await EnsureSuppliersAsync(tenant.Id, cancellationToken);
        created.Laboratories = await EnsureLaboratoriesAsync(tenant.Id, cancellationToken);
        created.Doctors = await EnsureDoctorsAsync(tenant.Id, cancellationToken);
        created.Customers = await EnsureCustomersAsync(tenant.Id, cancellationToken);

        await EnsureCustomerGroupsAsync(tenant.Id, cancellationToken);
        await EnsureCustomerAgreementsAsync(tenant.Id, cancellationToken);

        var productData = await EnsureProductsAsync(tenant.Id, cancellationToken);
        created.ProductBrands = productData.brands;
        created.ProductCategories = productData.categories;
        created.ProductCollections = productData.collections;
        created.Products = productData.products;

        var now = DateTimeOffset.UtcNow;
        created.CashSessions = await EnsureCashSessionsAsync(tenant.Id, branches, users, now, cancellationToken);
        created.CashMovements = await EnsureCashMovementsAsync(tenant.Id, branches, users, now, cancellationToken);
        created.Sales = await EnsureSalesAsync(tenant.Id, branches, users, now, cancellationToken);

        await EnsureStockCoreAsync(tenant.Id, branches, users, now, cancellationToken);

        return new DemoSeedResult
        {
            TenantId = tenant.Id,
            TenantName = tenant.Name,
            BranchIds = branches.Select(b => b.Id).ToList(),
            UserEmails = users.Select(u => u.Email).ToList(),
            Password = DemoPassword,
            Created = created
        };
    }

    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        EnsureEnabled();

        var tenantId = DemoTenantId;

        await _db.CustomerAgreementLinks.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.CustomerAgreements.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        // Comentado: tabela customer_group_members não existe
        // await _db.CustomerGroupMemberLinks.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.CustomerGroups.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await _db.SaleItems.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.Sales.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await _db.CashMovements.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.CashSessions.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await _db.EntityAttachments.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.Attachments.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await _db.CustomerChangeRequests.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await _db.Customers.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.Doctors.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.Insurances.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.Suppliers.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.Laboratories.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await _db.Products.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.ProductBrands.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.ProductCollections.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.ProductCategories.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await _db.RefreshTokens.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.UserProfiles.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.ProfilePermissions.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.Profiles.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.Users.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await _db.Branches.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await _db.AuditEvents.Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        await _db.Tenants.Where(x => x.Id == tenantId).ExecuteDeleteAsync(cancellationToken);
    }

    public void AuthorizeAdminKey(string? adminKey)
    {
        EnsureEnabled();

        if (string.IsNullOrWhiteSpace(_options.AdminKey))
        {
            throw new InvalidOperationException("DemoData:AdminKey não configurado.");
        }

        if (!string.Equals(_options.AdminKey, adminKey, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("Chave administrativa inválida.");
        }
    }

    public static Guid GetDemoTenantId()
    {
        return DemoTenantId;
    }

    private void EnsureEnabled()
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException("Demo data está desabilitado. Habilite DemoData:Enabled.");
        }
    }

    private async Task<List<Branch>> EnsureBranchesAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var existing = await _db.Branches
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        if (existing.Count >= 1)
        {
            return existing;
        }

        var now = DateTimeOffset.UtcNow;
        var branches = new List<Branch>
        {
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Matriz Centro",
                Code = "MATRIZ",
                Address = ToJson(new { city = "São Paulo", state = "SP", street = "Av. Paulista", number = "1000" }),
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Unidade Shopping",
                Code = "SHOP",
                Address = ToJson(new { city = "São Paulo", state = "SP", street = "Rua Augusta", number = "250" }),
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Unidade Bairro",
                Code = "BAIRRO",
                Address = ToJson(new { city = "São Paulo", state = "SP", street = "Rua Harmonia", number = "45" }),
                CreatedAt = now,
                UpdatedAt = now
            }
        };

        _db.Branches.AddRange(branches);
        await _db.SaveChangesAsync(cancellationToken);

        return branches;
    }

    private async Task<List<User>> EnsureUsersAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var passwordHash = PasswordHasher.Hash(DemoPassword);

        var desired = new List<(string email, string name)>
        {
            ("admin@hbstudiodev.com", "Henrique Buzeto"),
            ("gerente@hbstudiodev.com", "Gerente"),
            ("vendedor@hbstudiodev.com", "Vendedor"),
            ("caixa@hbstudiodev.com", "Operador de Caixa"),
            ("financeiro@hbstudiodev.com", "Financeiro"),
            ("estoque@hbstudiodev.com", "Estoque"),
            ("compras@hbstudiodev.com", "Compras"),
            ("atendimento1@hbstudiodev.com", "Atendimento 1"),
            ("atendimento2@hbstudiodev.com", "Atendimento 2"),
            ("leitura@hbstudiodev.com", "Somente Leitura"),
            ("marina@hbstudiodev.com", "Marina Rocha"),
            ("joao@hbstudiodev.com", "João Silva")
        };

        var existing = await _db.Users
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var createdAny = false;

        foreach (var (email, name) in desired)
        {
            if (existing.Any(x => string.Equals(x.Email, email, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var user = new User
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Email = email,
                Name = name,
                PasswordHash = passwordHash,
                MustChangePassword = false,
                Status = "active",
                CreatedAt = now,
                UpdatedAt = now
            };

            _db.Users.Add(user);
            createdAny = true;
        }

        // Criar usuário admin de teste específico para QA
        var adminTestEmail = "admin@oticasaas.com";
        if (!existing.Any(x => string.Equals(x.Email, adminTestEmail, StringComparison.OrdinalIgnoreCase)))
        {
            var adminTestPasswordHash = PasswordHasher.Hash("Admin@123456");
            var adminTestUser = new User
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Email = adminTestEmail,
                Name = "Admin QA",
                FirstName = "Admin",
                LastName = "QA",
                PasswordHash = adminTestPasswordHash,
                MustChangePassword = false,
                Status = "active",
                IsPdvUser = true,
                IsBackofficeUser = true,
                CreatedAt = now,
                UpdatedAt = now
            };

            _db.Users.Add(adminTestUser);
            createdAny = true;
        }

        if (createdAny)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return await _db.Users
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .OrderBy(x => x.Email)
            .ToListAsync(cancellationToken);
    }

    private async Task EnsureProfilesAndPermissionsAsync(Guid tenantId, List<User> users, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var profileNames = new[]
        {
            "Admin Master",
            "Admin",
            "Gerente",
            "Supervisor",
            "Vendedor",
            "Balconista",
            "Caixa",
            "Financeiro",
            "Estoque",
            "Compras",
            "Fiscal",
            "Auditor",
            "Leitura"
        };

        foreach (var name in profileNames)
        {
            var exists = await _db.Profiles.AnyAsync(x => x.TenantId == tenantId && x.Name.ToLower() == name.ToLower(), cancellationToken);
            if (!exists)
            {
                _db.Profiles.Add(new Profile
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    Name = name,
                    Description = null,
                    Status = "active",
                    Type = "mixed",
                    HierarchyLevel = name == "Admin Master" ? 999 : 0,
                    IsSystem = name == "Admin Master",
                    RequiresApprovalForSensitiveActions = name is "Gerente" or "Supervisor",
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        var profiles = await _db.Profiles
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var existingPermissions = await _db.Permissions
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var permissionByCode = existingPermissions
            .GroupBy(p => p.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        void EnsurePermission(string code, string displayName, string module, string resource, string action, int sortOrder)
        {
            if (permissionByCode.ContainsKey(code))
            {
                var existing = permissionByCode[code];
                // Atualizar campos se estiverem NULL (caso a permissão tenha sido criada antes da migração RbacEnterpriseCore)
                if (existing.Module == null || existing.Resource == null || existing.Action == null || existing.DisplayName == null)
                {
                    existing.Module = module;
                    existing.Resource = resource;
                    existing.Action = action;
                    existing.DisplayName = displayName;
                    existing.SortOrder = sortOrder;
                    _db.Permissions.Update(existing);
                    Console.WriteLine($"[DemoDataService.EnsurePermission] Updated permission {code}: Module={module}, Resource={resource}, Action={action}");
                }
                return;
            }

            var entity = new Permission
            {
                Id = Guid.NewGuid(),
                Code = code,
                DisplayName = displayName,
                Description = displayName,
                Module = module,
                Resource = resource,
                Action = action,
                SortOrder = sortOrder
            };

            _db.Permissions.Add(entity);
            permissionByCode[code] = entity;
        }

        EnsurePermission("admin.access", "Acesso administrativo", "admin", "access", "view", 10);
        EnsurePermission("admin.users.manage", "Gerenciar usuários", "admin", "users", "manage", 20);
        EnsurePermission("admin.profiles.manage", "Gerenciar grupos/perfis", "admin", "groups", "manage", 30);
        EnsurePermission("admin.permissions.manage", "Gerenciar permissões", "admin", "permissions", "manage", 40);
        EnsurePermission("admin.audit.view", "Ver auditoria", "admin", "audit", "view", 50);
        EnsurePermission("admin.logs.view", "Ver logs", "admin", "logs", "view", 60);
        EnsurePermission("admin.security.policies.manage", "Gerenciar políticas de segurança", "admin", "security_policies", "manage", 70);
        EnsurePermission("admin.sessions.manage", "Gerenciar sessões/dispositivos", "admin", "sessions", "manage", 80);
        EnsurePermission("admin.user.overrides.manage", "Gerenciar exceções de permissão por usuário", "admin", "user_overrides", "manage", 90);
        EnsurePermission("admin.permission.changes.view", "Ver histórico de permissões", "admin", "permission_changes", "view", 100);

        EnsurePermission("admin.data.migration.manage", "Gerenciar migração de dados", "admin", "data_migration", "manage", 110);

        // CRM permissions
        EnsurePermission("crm.campaigns.create", "Criar campanhas", "crm", "campaigns", "create", 115);
        EnsurePermission("crm.campaigns.start", "Disparar campanhas", "crm", "campaigns", "start", 116);
        EnsurePermission("crm.campaigns.view", "Ver campanhas", "crm", "campaigns", "view", 117);
        EnsurePermission("crm.inbox.view", "Ver inbox", "crm", "inbox", "view", 118);
        EnsurePermission("crm.inbox.send", "Responder cliente", "crm", "inbox", "send", 119);
        EnsurePermission("crm.roi.view", "Ver ROI", "crm", "roi", "view", 120);
        EnsurePermission("crm.playbooks.create", "Criar playbooks", "crm", "playbooks", "create", 121);
        EnsurePermission("crm.playbooks.enroll", "Inscrever cliente em playbook", "crm", "playbooks", "enroll", 122);
        EnsurePermission("crm.playbooks.view", "Ver playbooks", "crm", "playbooks", "view", 123);

        EnsurePermission("dashboard.view", "Ver dashboard", "dashboard", null, "view", 200);
        EnsurePermission("customers.view", "Ver clientes", "crm", "customers", "view", 210);
        EnsurePermission("customers.manage", "Gerenciar clientes", "crm", "customers", "manage", 220);
        EnsurePermission("doctors.view", "Ver médicos", "registry", "doctors", "view", 230);
        EnsurePermission("doctors.manage", "Gerenciar médicos", "registry", "doctors", "manage", 240);
        EnsurePermission("products.view", "Ver produtos", "catalog", "products", "view", 250);
        EnsurePermission("products.manage", "Gerenciar produtos", "catalog", "products", "manage", 260);
        EnsurePermission("finance.cash.view", "Ver caixa", "finance", "cash", "view", 270);
        EnsurePermission("finance.cash.manage", "Gerenciar caixa", "finance", "cash", "manage", 280);
        EnsurePermission("finance.assinaturas.visualizar", "Ver assinaturas", "finance", "assinaturas", "visualizar", 285);
        EnsurePermission("finance.assinaturas.editar", "Editar assinaturas", "finance", "assinaturas", "editar", 286);
        EnsurePermission("finance.assinaturas.cancelar", "Cancelar assinaturas", "finance", "assinaturas", "cancelar", 287);
        EnsurePermission("suppliers.view", "Ver fornecedores", "registry", "suppliers", "view", 290);
        EnsurePermission("suppliers.manage", "Gerenciar fornecedores", "registry", "suppliers", "manage", 300);
        EnsurePermission("laboratories.view", "Ver laboratórios", "registry", "laboratories", "view", 310);
        EnsurePermission("laboratories.manage", "Gerenciar laboratórios", "registry", "laboratories", "manage", 320);

        await _db.SaveChangesAsync(cancellationToken);

        Profile? GetProfile(string name) => profiles.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        Permission? GetPerm(string code) => permissionByCode.TryGetValue(code, out var p) ? p : null;

        void EnsureProfilePerm(Profile? profile, params string[] codes)
        {
            if (profile is null) return;
            foreach (var code in codes)
            {
                var perm = GetPerm(code);
                if (perm is null)
                {
                    Console.WriteLine($"[DemoDataService.EnsureProfilePerm] Permission not found: {code}");
                    continue;
                }
                Console.WriteLine($"[DemoDataService.EnsureProfilePerm] Permission found: {code} (Module={perm.Module}, Resource={perm.Resource}, Action={perm.Action})");
                var exists = _db.ProfilePermissions.Any(x => x.TenantId == tenantId && x.ProfileId == profile.Id && x.PermissionId == perm.Id);
                if (!exists)
                {
                    _db.ProfilePermissions.Add(new ProfilePermission
                    {
                        TenantId = tenantId,
                        ProfileId = profile.Id,
                        PermissionId = perm.Id
                    });
                    Console.WriteLine($"[DemoDataService.EnsureProfilePerm] Added permission {code} to profile {profile.Name}");
                }
            }
        }

        var admin = GetProfile("Admin");
        var adminMaster = GetProfile("Admin Master");
        var gerente = GetProfile("Gerente");
        var supervisor = GetProfile("Supervisor");
        var vendedor = GetProfile("Vendedor");
        var balconista = GetProfile("Balconista");
        var caixa = GetProfile("Caixa");
        var financeiro = GetProfile("Financeiro");
        var estoque = GetProfile("Estoque");
        var compras = GetProfile("Compras");
        var fiscal = GetProfile("Fiscal");
        var auditor = GetProfile("Auditor");
        var leitura = GetProfile("Leitura");

        Console.WriteLine($"[DemoDataService] Admin profile found: {admin is not null}");
        Console.WriteLine($"[DemoDataService] Admin Master profile found: {adminMaster is not null}");
        Console.WriteLine($"[DemoDataService] Permissions count: {permissionByCode.Count}");
        Console.WriteLine($"[DemoDataService] dashboard.view permission found: {permissionByCode.ContainsKey("dashboard.view")}");

        EnsureProfilePerm(adminMaster,
            "admin.access",
            "admin.users.manage",
            "admin.profiles.manage",
            "admin.permissions.manage",
            "admin.audit.view",
            "admin.logs.view",
            "admin.security.policies.manage",
            "admin.sessions.manage",
            "admin.user.overrides.manage",
            "admin.permission.changes.view",
            "admin.data.migration.manage",
            "dashboard.view",
            "customers.view", "customers.manage",
            "doctors.view", "doctors.manage",
            "products.view", "products.manage",
            "finance.cash.view", "finance.cash.manage",
            "finance.assinaturas.visualizar", "finance.assinaturas.editar", "finance.assinaturas.cancelar",
            "suppliers.view", "suppliers.manage",
            "laboratories.view", "laboratories.manage",
            "crm.campaigns.create", "crm.campaigns.start", "crm.campaigns.view",
            "crm.inbox.view", "crm.inbox.send",
            "crm.roi.view",
            "crm.playbooks.create", "crm.playbooks.enroll", "crm.playbooks.view");

        EnsureProfilePerm(admin,
            "admin.access",
            "admin.audit.view",
            "dashboard.view",
            "customers.view", "customers.manage",
            "doctors.view", "doctors.manage",
            "products.view", "products.manage",
            "finance.cash.view", "finance.cash.manage",
            "finance.assinaturas.visualizar", "finance.assinaturas.editar", "finance.assinaturas.cancelar",
            "suppliers.view", "suppliers.manage",
            "laboratories.view", "laboratories.manage",
            "crm.campaigns.create", "crm.campaigns.start", "crm.campaigns.view",
            "crm.inbox.view", "crm.inbox.send",
            "crm.roi.view",
            "crm.playbooks.create", "crm.playbooks.enroll", "crm.playbooks.view");

        EnsureProfilePerm(gerente,
            "dashboard.view",
            "customers.view", "customers.manage",
            "products.view", "products.manage",
            "finance.cash.view",
            "suppliers.view", "laboratories.view",
            "crm.campaigns.create", "crm.campaigns.start", "crm.campaigns.view",
            "crm.inbox.view", "crm.inbox.send",
            "crm.roi.view",
            "crm.playbooks.create", "crm.playbooks.enroll", "crm.playbooks.view");

        EnsureProfilePerm(supervisor,
            "dashboard.view",
            "customers.view", "customers.manage",
            "products.view", "products.manage",
            "finance.cash.view", "finance.cash.manage",
            "admin.audit.view",
            "admin.logs.view");

        EnsureProfilePerm(vendedor,
            "dashboard.view",
            "customers.view",
            "products.view");

        EnsureProfilePerm(balconista,
            "dashboard.view",
            "customers.view",
            "products.view");

        EnsureProfilePerm(caixa,
            "dashboard.view",
            "finance.cash.view", "finance.cash.manage");

        EnsureProfilePerm(financeiro,
            "dashboard.view",
            "finance.cash.view");

        EnsureProfilePerm(estoque,
            "dashboard.view",
            "products.view", "products.manage");

        EnsureProfilePerm(compras,
            "dashboard.view",
            "suppliers.view", "suppliers.manage",
            "laboratories.view", "laboratories.manage");

        EnsureProfilePerm(leitura,
            "dashboard.view",
            "customers.view",
            "doctors.view",
            "products.view",
            "suppliers.view",
            "laboratories.view",
            "finance.cash.view");

        EnsureProfilePerm(fiscal,
            "dashboard.view",
            "customers.view",
            "products.view");

        EnsureProfilePerm(auditor,
            "dashboard.view",
            "customers.view",
            "doctors.view",
            "products.view",
            "suppliers.view",
            "laboratories.view",
            "finance.cash.view",
            "admin.audit.view",
            "admin.logs.view",
            "admin.permission.changes.view");

        await _db.SaveChangesAsync(cancellationToken);

        var userEmails = users.ToDictionary(x => x.Email, x => x, StringComparer.OrdinalIgnoreCase);

        void EnsureUserProfile(string email, Profile? profile)
        {
            if (profile is null) return;
            if (!userEmails.TryGetValue(email, out var user)) return;
            var exists = _db.UserProfiles.Any(x => x.TenantId == tenantId && x.UserId == user.Id && x.ProfileId == profile.Id);
            if (!exists)
            {
                _db.UserProfiles.Add(new UserProfile
                {
                    TenantId = tenantId,
                    UserId = user.Id,
                    ProfileId = profile.Id,
                    CreatedAt = now
                });
            }
        }

        EnsureUserProfile("admin@hbstudiodev.com", admin);
        EnsureUserProfile("admin@hbstudiodev.com", adminMaster);
        EnsureUserProfile("admin@oticasaas.com", admin);
        EnsureUserProfile("admin@oticasaas.com", adminMaster);
        EnsureUserProfile("gerente@hbstudiodev.com", gerente);
        EnsureUserProfile("atendimento1@hbstudiodev.com", balconista);
        EnsureUserProfile("atendimento2@hbstudiodev.com", balconista);
        EnsureUserProfile("vendedor@hbstudiodev.com", vendedor);
        EnsureUserProfile("caixa@hbstudiodev.com", caixa);
        EnsureUserProfile("financeiro@hbstudiodev.com", financeiro);
        EnsureUserProfile("estoque@hbstudiodev.com", estoque);
        EnsureUserProfile("compras@hbstudiodev.com", compras);
        EnsureUserProfile("leitura@hbstudiodev.com", leitura);
        EnsureUserProfile("marina@hbstudiodev.com", vendedor);
        EnsureUserProfile("joao@hbstudiodev.com", vendedor);

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<int> EnsureInsurancesAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var count = await _db.Insurances.CountAsync(x => x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
        if (count >= 10) return 0;

        var now = DateTimeOffset.UtcNow;
        var names = new[]
        {
            "Amil", "Bradesco Saúde", "SulAmérica", "Unimed", "NotreDame Intermédica",
            "Porto Seguro Saúde", "Hapvida", "São Cristóvão Saúde", "Care Plus", "Golden Cross"
        };

        var created = 0;
        foreach (var name in names)
        {
            if (await _db.Insurances.AnyAsync(x => x.TenantId == tenantId && x.Name.ToLower() == name.ToLower() && x.DeletedAt == null, cancellationToken))
            {
                continue;
            }

            _db.Insurances.Add(new Insurance
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = name,
                Contact = ToJson(new { phone = "(11) 4000-0000" }),
                Address = ToJson(new { city = "São Paulo", state = "SP" }),
                Tags = ["convênio"],
                Notes = "Convênio demo",
                CreatedAt = now,
                UpdatedAt = now,
                DeletedAt = null
            });
            created++;
        }

        if (created > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return created;
    }

    private async Task<int> EnsureSuppliersAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var count = await _db.Suppliers.CountAsync(x => x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
        if (count >= 10) return 0;

        var now = DateTimeOffset.UtcNow;
        var faker = new Faker("pt_BR");

        var suppliers = new List<Supplier>();
        for (var i = 0; i < 10; i++)
        {
            suppliers.Add(new Supplier
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = $"{faker.Company.CompanyName()} Distribuidora",
                Document = faker.Random.ReplaceNumbers("##############"),
                Email = faker.Internet.Email(),
                Phone = faker.Phone.PhoneNumber(),
                Address = ToJson(new { city = faker.Address.City(), state = faker.Address.StateAbbr() }),
                Tags = ["fornecedor"],
                Notes = "Fornecedor demo",
                CreatedAt = now.AddDays(-faker.Random.Int(0, 365)),
                UpdatedAt = now,
                DeletedAt = null
            });
        }

        _db.Suppliers.AddRange(suppliers);
        await _db.SaveChangesAsync(cancellationToken);
        return suppliers.Count;
    }

    private async Task<int> EnsureLaboratoriesAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var count = await _db.Laboratories.CountAsync(x => x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
        if (count >= 10) return 0;

        var now = DateTimeOffset.UtcNow;
        var faker = new Faker("pt_BR");

        var labs = new List<Laboratory>();
        for (var i = 0; i < 10; i++)
        {
            labs.Add(new Laboratory
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = $"Laboratório {faker.Company.CompanyName()}",
                Email = faker.Internet.Email(),
                Phone = faker.Phone.PhoneNumber(),
                Address = ToJson(new { city = faker.Address.City(), state = faker.Address.StateAbbr() }),
                Tags = ["laboratório"],
                Notes = "Laboratório demo",
                CreatedAt = now.AddDays(-faker.Random.Int(0, 365)),
                UpdatedAt = now,
                DeletedAt = null
            });
        }

        _db.Laboratories.AddRange(labs);
        await _db.SaveChangesAsync(cancellationToken);
        return labs.Count;
    }

    private async Task<int> EnsureDoctorsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var count = await _db.Doctors.CountAsync(x => x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
        if (count >= 20) return 0;

        var now = DateTimeOffset.UtcNow;
        var faker = new Faker("pt_BR");

        var doctors = new List<Doctor>();
        for (var i = 0; i < 20; i++)
        {
            var createdAt = now.AddDays(-faker.Random.Int(0, 900));
            doctors.Add(new Doctor
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = $"Dr(a). {faker.Name.FullName()}",
                Crm = faker.Random.ReplaceNumbers("CRM-#######"),
                Specialty = faker.PickRandom(new[] { "Oftalmologia", "Optometria", "Clínico" }),
                Cpf = faker.Random.Bool(0.2f) ? null : faker.Random.ReplaceNumbers("###########"),
                Email = faker.Internet.Email(),
                Phone = faker.Phone.PhoneNumber(),
                Address = ToJson(new { city = faker.Address.City(), state = faker.Address.StateAbbr() }),
                Tags = faker.Random.Bool(0.3f) ? ["parceiro"] : null,
                Notes = faker.Random.Bool(0.4f) ? faker.Lorem.Sentence() : null,
                CreatedAt = createdAt,
                UpdatedAt = createdAt,
                CreatedBy = null,
                UpdatedBy = null,
                DeletedAt = null
            });
        }

        _db.Doctors.AddRange(doctors);
        await _db.SaveChangesAsync(cancellationToken);
        return doctors.Count;
    }

    private async Task<int> EnsureCustomersAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var count = await _db.Customers.CountAsync(x => x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
        if (count >= 300) return 0;

        var now = DateTimeOffset.UtcNow;
        var faker = new Faker("pt_BR");

        var insurances = await _db.Insurances
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var customers = new List<Customer>();
        var cpfs = new HashSet<string>(StringComparer.Ordinal);

        var startBirthDay = DateOnly.FromDateTime(DateTime.UtcNow.Date);

        for (var i = 0; i < 300; i++)
        {
            var createdAt = now.AddDays(-faker.Random.Int(0, 900));
            var cpf = faker.Random.Bool(0.15f) ? null : GenerateUniqueCpf(cpfs, faker);

            // 3 aniversariantes por dia nos próximos 100 dias
            var offsetDays = i / 3;
            var birthdayThisYear = startBirthDay.AddDays(offsetDays);
            var birthYear = faker.Random.Int(1960, 2006);
            var birthDate = new DateOnly(birthYear, birthdayThisYear.Month, birthdayThisYear.Day);

            customers.Add(new Customer
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = faker.Name.FullName(),
                Cpf = cpf,
                Rg = faker.Random.Bool(0.4f) ? faker.Random.ReplaceNumbers("#########") : null,
                BirthDate = birthDate,
                Gender = faker.PickRandom(new[] { "M", "F" }),
                Email = faker.Random.Bool(0.65f) ? faker.Internet.Email() : null,
                Phone = faker.Random.Bool(0.7f) ? faker.Phone.PhoneNumber("(##) ####-####") : null,
                Whatsapp = faker.Random.Bool(0.75f) ? faker.Phone.PhoneNumber("(##) 9####-####") : null,
                Address = faker.Random.Bool(0.7f)
                    ? ToJson(new
                    {
                        street = faker.Address.StreetName(),
                        number = faker.Address.BuildingNumber(),
                        district = faker.Address.SecondaryAddress(),
                        city = faker.Address.City(),
                        state = faker.Address.StateAbbr(),
                        zip = faker.Address.ZipCode()
                    })
                    : null,
                Tags = faker.Random.Bool(0.35f) ? new[] { faker.PickRandom(new[] { "vip", "lentes", "armações", "retorno" }) } : null,
                Notes = faker.Random.Bool(0.2f) ? faker.Lorem.Sentence(8) : null,
                InsuranceId = insurances.Count == 0 ? null : (faker.Random.Bool(0.35f) ? faker.PickRandom(insurances).Id : null),
                CustomerType = faker.Random.Bool(0.8f) ? "pessoa_fisica" : "pessoa_juridica",
                CreatedAt = createdAt,
                UpdatedAt = createdAt,
                CreatedBy = null,
                UpdatedBy = null,
                DeletedAt = null
            });
        }

        _db.Customers.AddRange(customers);
        await _db.SaveChangesAsync(cancellationToken);
        return customers.Count;
    }

    private async Task EnsureCustomerGroupsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var any = await _db.CustomerGroups.AnyAsync(x => x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
        if (any) return;

        var now = DateTimeOffset.UtcNow;

        var groups = new List<CustomerGroup>
        {
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "VIP",
                Description = "Clientes com alta recorrência",
                DefaultDiscountPercentage = 10m,
                IsActive = true,
                CreatedAt = now.UtcDateTime,
                UpdatedAt = now.UtcDateTime,
                DeletedAt = null
            },
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Funcionários",
                Description = "Equipe interna",
                DefaultDiscountPercentage = 15m,
                IsActive = true,
                CreatedAt = now.UtcDateTime,
                UpdatedAt = now.UtcDateTime,
                DeletedAt = null
            },
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Empresa",
                Description = "Compras corporativas",
                DefaultDiscountPercentage = 8m,
                IsActive = true,
                CreatedAt = now.UtcDateTime,
                UpdatedAt = now.UtcDateTime,
                DeletedAt = null
            },
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Aniversariantes",
                Description = "Campanha de aniversário",
                DefaultDiscountPercentage = 5m,
                IsActive = true,
                CreatedAt = now.UtcDateTime,
                UpdatedAt = now.UtcDateTime,
                DeletedAt = null
            },
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Primeira Compra",
                Description = "Clientes novos",
                DefaultDiscountPercentage = 7m,
                IsActive = true,
                CreatedAt = now.UtcDateTime,
                UpdatedAt = now.UtcDateTime,
                DeletedAt = null
            }
        };

        _db.CustomerGroups.AddRange(groups);
        await _db.SaveChangesAsync(cancellationToken);

        var customers = await _db.Customers
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.Id)
            .Take(120)
            .ToListAsync(cancellationToken);

        if (customers.Count == 0) return;

        var faker = new Faker("pt_BR");
        var members = new List<CustomerGroupMemberLink>();

        foreach (var group in groups)
        {
            var n = faker.Random.Int(12, 35);
            var chosen = customers.OrderBy(_ => faker.Random.Int()).Take(Math.Min(n, customers.Count)).ToList();
            foreach (var customerId in chosen)
            {
                members.Add(new CustomerGroupMemberLink
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    GroupId = group.Id,
                    CustomerId = customerId,
                    CreatedAt = now,
                    CreatedBy = null,
                    DeletedAt = null
                });
            }
        }

        _db.CustomerGroupMemberLinks.AddRange(members);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureCustomerAgreementsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var any = await _db.CustomerAgreements.AnyAsync(x => x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
        if (any) return;

        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var agreements = new List<CustomerAgreement>
        {
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Convênio Unimed",
                Code = "UNIMED",
                Description = "Convênio demo",
                DiscountType = "percentage",
                DiscountValue = 12m,
                RequiresAuthorization = false,
                RequiresCardNumber = true,
                ValidityStart = today.AddMonths(-6),
                ValidityEnd = today.AddYears(1),
                MaxDiscountPercentage = 20m,
                Active = true,
                CreatedAt = now,
                UpdatedAt = now,
                DeletedAt = null
            },
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Convênio Bradesco Saúde",
                Code = "BRADESCO",
                Description = "Convênio demo",
                DiscountType = "percentage",
                DiscountValue = 10m,
                RequiresAuthorization = true,
                RequiresCardNumber = true,
                ValidityStart = today.AddMonths(-3),
                ValidityEnd = today.AddYears(1),
                MaxDiscountPercentage = 18m,
                Active = true,
                CreatedAt = now,
                UpdatedAt = now,
                DeletedAt = null
            },
            new()
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Convênio SulAmérica",
                Code = "SULAMERICA",
                Description = "Convênio demo",
                DiscountType = "percentage",
                DiscountValue = 8m,
                RequiresAuthorization = false,
                RequiresCardNumber = false,
                ValidityStart = today.AddMonths(-12),
                ValidityEnd = today.AddYears(2),
                MaxDiscountPercentage = 15m,
                Active = true,
                CreatedAt = now,
                UpdatedAt = now,
                DeletedAt = null
            }
        };

        _db.CustomerAgreements.AddRange(agreements);
        await _db.SaveChangesAsync(cancellationToken);

        var customers = await _db.Customers
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => x.Id)
            .Take(80)
            .ToListAsync(cancellationToken);

        if (customers.Count == 0) return;

        var faker = new Faker("pt_BR");
        var links = new List<CustomerAgreementLink>();

        foreach (var agreement in agreements)
        {
            var n = faker.Random.Int(12, 30);
            var chosen = customers.OrderBy(_ => faker.Random.Int()).Take(Math.Min(n, customers.Count)).ToList();
            foreach (var customerId in chosen)
            {
                links.Add(new CustomerAgreementLink
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    CustomerId = customerId,
                    AgreementId = agreement.Id,
                    CardNumber = agreement.RequiresCardNumber ? faker.Random.ReplaceNumbers("############") : null,
                    IsPrimary = false,
                    Active = true,
                    CreatedAt = now,
                    UpdatedAt = now,
                    CreatedBy = null,
                    UpdatedBy = null,
                    DeletedAt = null
                });
            }
        }

        // marca o primeiro link como primary por cliente
        var byCustomer = links.GroupBy(x => x.CustomerId);
        foreach (var g in byCustomer)
        {
            var first = g.FirstOrDefault();
            if (first is not null) first.IsPrimary = true;
        }

        _db.CustomerAgreementLinks.AddRange(links);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<(int brands, int categories, int collections, int products)> EnsureProductsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var existingProducts = await _db.Products.CountAsync(x => x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
        if (existingProducts >= 150)
        {
            return (0, 0, 0, 0);
        }

        var brands = await EnsureProductBrandsAsync(tenantId, now, cancellationToken);
        var categories = await EnsureProductCategoriesAsync(tenantId, now, cancellationToken);
        var collections = await EnsureProductCollectionsAsync(tenantId, now, cancellationToken);

        var brandList = await _db.ProductBrands.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null).ToListAsync(cancellationToken);
        var categoryList = await _db.ProductCategories.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null).ToListAsync(cancellationToken);
        var collectionList = await _db.ProductCollections.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null).ToListAsync(cancellationToken);

        var faker = new Faker("pt_BR");

        var products = new List<Product>();
        for (var i = 0; i < 150; i++)
        {
            var price = faker.Random.Decimal(99, 1599);
            var cost = Math.Round(price * faker.Random.Decimal(0.45m, 0.75m), 2);

            products.Add(new Product
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Sku = $"SKU-{faker.Random.AlphaNumeric(8).ToUpperInvariant()}",
                Name = faker.PickRandom(new[] { "Armação", "Óculos Solar", "Lente" }) + " " + faker.Commerce.ProductName(),
                Description = faker.Random.Bool(0.6f) ? faker.Commerce.ProductDescription() : null,
                BrandId = brandList.Count == 0 ? null : faker.PickRandom(brandList).Id,
                CategoryId = categoryList.Count == 0 ? null : faker.PickRandom(categoryList).Id,
                CollectionId = collectionList.Count == 0 ? null : faker.Random.Bool(0.5f) ? faker.PickRandom(collectionList).Id : null,
                Status = faker.Random.Bool(0.92f) ? "active" : "inactive",
                Price = Math.Round(price, 2),
                Cost = cost,
                StockControl = faker.Random.Bool(0.9f),
                TaxProfile = faker.Random.Bool(0.4f) ? "{\"icms\":0}" : null,
                Attributes = faker.Random.Bool(0.6f) ? "{\"material\":\"acetato\"}" : null,
                CreatedAt = now.AddDays(-faker.Random.Int(0, 365)),
                UpdatedAt = now,
                DeletedAt = null
            });
        }

        _db.Products.AddRange(products);
        await _db.SaveChangesAsync(cancellationToken);

        return (brands, categories, collections, products.Count);
    }

    private async Task<int> EnsureProductBrandsAsync(Guid tenantId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var names = new[] { "Ray-Ban", "Oakley", "Prada", "Vogue", "Chilli Beans", "HB", "Persol", "Armani" };
        var created = 0;

        foreach (var name in names)
        {
            if (await _db.ProductBrands.AnyAsync(x => x.TenantId == tenantId && x.Name.ToLower() == name.ToLower() && x.DeletedAt == null, cancellationToken))
            {
                continue;
            }

            _db.ProductBrands.Add(new ProductBrand
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = name,
                CreatedAt = now,
                UpdatedAt = now
            });
            created++;
        }

        if (created > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return created;
    }

    private async Task<int> EnsureProductCategoriesAsync(Guid tenantId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var names = new[] { "Armações", "Óculos de Sol", "Lentes", "Acessórios" };
        var created = 0;

        foreach (var name in names)
        {
            if (await _db.ProductCategories.AnyAsync(x => x.TenantId == tenantId && x.Name.ToLower() == name.ToLower() && x.DeletedAt == null, cancellationToken))
            {
                continue;
            }

            _db.ProductCategories.Add(new ProductCategory
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = name,
                ParentId = null,
                CreatedAt = now,
                UpdatedAt = now
            });
            created++;
        }

        if (created > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return created;
    }

    private async Task<int> EnsureProductCollectionsAsync(Guid tenantId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var names = new[] { "Coleção Verão", "Coleção Inverno", "Premium", "Básicos" };
        var created = 0;

        foreach (var name in names)
        {
            if (await _db.ProductCollections.AnyAsync(x => x.TenantId == tenantId && x.Name.ToLower() == name.ToLower() && x.DeletedAt == null, cancellationToken))
            {
                continue;
            }

            _db.ProductCollections.Add(new ProductCollection
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = name,
                CreatedAt = now,
                UpdatedAt = now
            });
            created++;
        }

        if (created > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return created;
    }

    private async Task<int> EnsureCashSessionsAsync(Guid tenantId, List<Branch> branches, List<User> users, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var count = await _db.CashSessions.CountAsync(x => x.TenantId == tenantId, cancellationToken);
        if (count >= 90) return 0;

        if (branches.Count == 0) return 0;

        var faker = new Faker("pt_BR");
        var sessions = new List<CashSession>();

        for (var i = 0; i < 90; i++)
        {
            var branch = faker.PickRandom(branches);
            var openedAt = now.AddDays(-faker.Random.Int(0, 150)).AddHours(faker.Random.Int(7, 11));
            var isClosed = faker.Random.Bool(0.85f);

            sessions.Add(new CashSession
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branch.Id,
                CashId = "caixa-1",
                CashLabel = "Caixa Principal",
                OperatorUserId = users.Count == 0 ? null : faker.PickRandom(users).Id.ToString(),
                OperatorName = users.Count == 0 ? null : faker.PickRandom(users).Name,
                Shift = faker.PickRandom(new[] { "manhã", "tarde", "noite" }),
                InitialByMethodCents = new Dictionary<string, long>
                {
                    ["cash"] = faker.Random.Long(10000, 50000),
                    ["card"] = 0,
                    ["pix"] = 0
                },
                OpenedAt = openedAt,
                OpenedBy = null,
                Status = isClosed ? "closed" : "open",
                OpeningAmount = 0,
                ClosedAt = isClosed ? openedAt.AddHours(faker.Random.Int(6, 10)) : null,
                ClosingAmount = null,
                Notes = faker.Random.Bool(0.2f) ? faker.Lorem.Sentence() : null
            });
        }

        _db.CashSessions.AddRange(sessions);
        await _db.SaveChangesAsync(cancellationToken);
        return sessions.Count;
    }

    private async Task<int> EnsureCashMovementsAsync(Guid tenantId, List<Branch> branches, List<User> users, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var count = await _db.CashMovements.CountAsync(x => x.TenantId == tenantId, cancellationToken);
        if (count >= 1500) return 0;

        var sessions = await _db.CashSessions
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .OrderByDescending(x => x.OpenedAt)
            .Take(90)
            .ToListAsync(cancellationToken);

        if (sessions.Count == 0) return 0;

        var faker = new Faker("pt_BR");
        var methods = new[] { "cash", "pix", "card" };

        var movements = new List<CashMovement>();
        foreach (var s in sessions)
        {
            var n = faker.Random.Int(10, 25);
            for (var i = 0; i < n; i++)
            {
                var isOut = faker.Random.Bool(0.25f);
                var method = faker.PickRandom(methods);

                movements.Add(new CashMovement
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = s.BranchId,
                    CashSessionId = s.Id,
                    Type = isOut ? "out" : "in",
                    PaymentMethod = method,
                    Amount = Math.Round(faker.Random.Decimal(15, 650), 2),
                    Description = isOut ? "Sangria/Despesa" : "Recebimento",
                    CreatedAt = s.OpenedAt.AddHours(faker.Random.Int(0, 10)).AddMinutes(faker.Random.Int(0, 59)),
                    CreatedBy = users.Count == 0 ? null : faker.PickRandom(users).Id
                });
            }
        }

        _db.CashMovements.AddRange(movements);
        await _db.SaveChangesAsync(cancellationToken);
        return movements.Count;
    }

    private async Task<int> EnsureSalesAsync(Guid tenantId, List<Branch> branches, List<User> users, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var start = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero).AddMonths(-5);
        var days = (int)Math.Max(0, (now - start).TotalDays);

        var existingDayCount = await _db.Sales
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.CreatedAt >= start)
            .Select(x => x.CreatedAt.Date)
            .Distinct()
            .CountAsync(cancellationToken);

        if (existingDayCount >= days) return 0;

        var faker = new Faker("pt_BR");

        var customers = await _db.Customers
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var doctors = await _db.Doctors
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var products = await _db.Products
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .Select(x => new { x.Id, x.Name, x.Price })
            .ToListAsync(cancellationToken);

        if (branches.Count == 0) return 0;

        var sales = new List<Sale>();
        var items = new List<SaleItem>();
        var payments = new List<SalePayment>();
        var statusHistory = new List<SaleStatusHistory>();

        var paymentMethods = new[] { "pix", "card", "cash", "transfer" };

        var existingDays = await _db.Sales
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.CreatedAt >= start)
            .Select(x => x.CreatedAt.Date)
            .Distinct()
            .ToListAsync(cancellationToken);

        var existingSet = existingDays.ToHashSet();

        var cashSessionByBranch = await _db.CashSessions
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Status == "open")
            .OrderByDescending(x => x.OpenedAt)
            .GroupBy(x => x.BranchId)
            .Select(g => new { BranchId = g.Key, CashSessionId = g.Select(x => x.Id).FirstOrDefault() })
            .ToDictionaryAsync(x => x.BranchId, x => x.CashSessionId, cancellationToken);

        for (var i = 0; i < days; i++)
        {
            var createdAt = start.AddDays(i).AddHours(10).AddMinutes(faker.Random.Int(0, 59));
            if (existingSet.Contains(createdAt.Date))
            {
                continue;
            }
            var branch = faker.PickRandom(branches);

            var customerId = customers.Count == 0 ? (Guid?)null : (faker.Random.Bool(0.85f) ? faker.PickRandom(customers) : null);
            var doctorId = doctors.Count == 0 ? (Guid?)null : (faker.Random.Bool(0.35f) ? faker.PickRandom(doctors) : null);
            var sellerId = users.Count == 0 ? (Guid?)null : (faker.Random.Bool(0.9f) ? faker.PickRandom(users).Id : null);

            cashSessionByBranch.TryGetValue(branch.Id, out var cashSessionId);
            var isCompleted = cashSessionId != Guid.Empty;

            var sale = new Sale
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branch.Id,
                CustomerId = customerId,
                DoctorId = doctorId,
                SellerUserId = sellerId,
                CashSessionId = isCompleted ? cashSessionId : null,
                Type = "sale",
                Status = isCompleted ? "completed" : "draft",
                SubtotalAmount = 0,
                DiscountAmount = 0,
                TotalAmount = 0,
                SoldAt = createdAt,
                CreatedAt = createdAt,
                UpdatedAt = createdAt,
                CreatedBy = sellerId,
                UpdatedBy = sellerId,
                DeletedAt = null
            };
            sales.Add(sale);

            if (products.Count > 0)
            {
                var itemsCount = faker.Random.Int(1, 4);
                for (var j = 0; j < itemsCount; j++)
                {
                    var p = faker.PickRandom(products);
                    var qty = Math.Round(faker.Random.Decimal(1, 3), 0);
                    var unit = p.Price ?? Math.Round(faker.Random.Decimal(35, 480), 2);
                    var lineTotal = Math.Round(unit * qty, 2);

                    items.Add(new SaleItem
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        SaleId = sale.Id,
                        BranchId = sale.BranchId,
                        ProductId = p.Id,
                        Description = p.Name,
                        Quantity = qty,
                        UnitPrice = unit,
                        LineTotal = lineTotal,
                        CreatedAt = sale.CreatedAt,
                        UpdatedAt = sale.CreatedAt,
                        CreatedBy = sale.CreatedBy,
                        UpdatedBy = sale.UpdatedBy,
                        DeletedAt = null
                    });
                }
            }

            // recalcula total
            var sum = items.Where(x => x.SaleId == sale.Id).Sum(x => x.LineTotal);
            sale.SubtotalAmount = Math.Round(sum, 2);
            sale.TotalAmount = Math.Round(sum, 2);

            // 1 pagamento por venda
            payments.Add(new SalePayment
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = sale.BranchId,
                SaleId = sale.Id,
                CashSessionId = isCompleted ? cashSessionId : null,
                Method = faker.PickRandom(paymentMethods),
                Amount = sale.TotalAmount,
                PaidAt = sale.CreatedAt,
                ProviderRef = null,
                Notes = null,
                CreatedAt = sale.CreatedAt,
                CreatedBy = sale.CreatedBy,
            });

            if (isCompleted)
            {
                statusHistory.Add(new SaleStatusHistory
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = sale.BranchId,
                    SaleId = sale.Id,
                    FromStatus = "draft",
                    ToStatus = "completed",
                    Reason = null,
                    ChangedAt = sale.CreatedAt,
                    ChangedBy = sale.CreatedBy,
                });
            }
        }

        _db.Sales.AddRange(sales);
        _db.SaleItems.AddRange(items);
        _db.SalePayments.AddRange(payments);
        _db.SaleStatusHistories.AddRange(statusHistory);
        await _db.SaveChangesAsync(cancellationToken);

        return sales.Count;
    }

    private async Task EnsureStockCoreAsync(Guid tenantId, List<Branch> branches, List<User> users, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (branches.Count == 0) return;

        var existingAny = await _db.StockBalances
            .AsNoTracking()
            .AnyAsync(x => x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);

        if (existingAny) return;

        var products = await _db.Products
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new { x.Id, x.StockControl })
            .ToListAsync(cancellationToken);

        if (products.Count == 0) return;

        var faker = new Faker("pt_BR");

        var createdBy = users.FirstOrDefault()?.Id;

        var balances = new List<StockBalance>();
        var movements = new List<StockMovement>();

        foreach (var branch in branches)
        {
            foreach (var product in products)
            {
                var physical = product.StockControl
                    ? Math.Round(faker.Random.Decimal(0, 18), 0)
                    : 0m;

                if (physical <= 0) continue;

                var seedRefId = Guid.NewGuid();

                balances.Add(new StockBalance
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = branch.Id,
                    ProductId = product.Id,
                    PhysicalQuantity = physical,
                    ReservedQuantity = 0,
                    LegacyInTransferQuantity = 0,
                    LegacyInConditionalQuantity = 0,
                    BlockedQuantity = 0,
                    LegacyConsignedQuantity = 0,
                    Status = "active",
                    CreatedAt = now,
                    UpdatedAt = now,
                    CreatedBy = createdBy,
                    UpdatedBy = createdBy,
                    DeletedAt = null
                });

                movements.Add(new StockMovement
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = branch.Id,
                    ProductId = product.Id,
                    PhysicalDelta = physical,
                    PhysicalBefore = 0,
                    PhysicalAfter = physical,
                    MovementType = "initial_load",
                    ReferenceType = "demo_seed",
                    ReferenceId = seedRefId,
                    Reason = "Carga inicial (demo)",
                    Notes = null,
                    UserId = createdBy,
                    Status = "posted",
                    CreatedAt = now,
                    UpdatedAt = now,
                    CreatedBy = createdBy,
                    UpdatedBy = createdBy,
                    DeletedAt = null
                });
            }
        }

        if (balances.Count == 0) return;

        _db.StockBalances.AddRange(balances);
        _db.StockMovements.AddRange(movements);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static string GenerateUniqueCpf(HashSet<string> used, Faker faker)
    {
        while (true)
        {
            var cpf = faker.Random.ReplaceNumbers("###########");
            if (used.Add(cpf)) return cpf;
        }
    }
}
