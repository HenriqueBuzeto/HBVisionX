using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api;

public static class TenantCleanupUtility
{
    public static async Task RunCleanupAsync(IHost host, string targetTenantEmailOrName = "")
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Console.WriteLine("=== INICIANDO HIGIENIZAÇÃO DE TENANTS MOCK ===");

        try
        {
            await db.Database.ExecuteSqlRawAsync(@"
                ALTER TABLE products ADD COLUMN IF NOT EXISTS origin_system text NULL;
                ALTER TABLE products ADD COLUMN IF NOT EXISTS origin_id text NULL;
                ALTER TABLE sales ADD COLUMN IF NOT EXISTS customer_optical_prescription_id uuid NULL;
                ALTER TABLE sales ADD COLUMN IF NOT EXISTS optical_data_status text NULL;
                ALTER TABLE sales ADD COLUMN IF NOT EXISTS optical_service_required boolean NOT NULL DEFAULT false;
            ");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SCHEMA GUARD] Notice: {ex.Message}");
        }

        // Encontrar o tenant da última conta criada ou por critério de data de criação
        var tenants = await db.Tenants.OrderBy(t => t.CreatedAt).ToListAsync();
        Console.WriteLine($"Total de Tenants no banco: {tenants.Count}");

        foreach (var t in tenants)
        {
            Console.WriteLine($"-> Tenant: {t.Name} | ID: {t.Id} | Criado Em: {t.CreatedAt}");
        }

        // Manter a empresa padrão do sistema (22222222-2222-2222-2222-222222222222) ou a mais recente criada no signup
        var tenantToKeep = tenants
            .Where(t => t.Id != Guid.Parse("22222222-2222-2222-2222-222222222222"))
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefault();

        if (tenantToKeep == null)
        {
            Console.WriteLine("Nenhum tenant novo para manter. Mantendo tenant padrão.");
            return;
        }

        Console.WriteLine($"\n[MANTER]: Tenant Escolhido -> '{tenantToKeep.Name}' (ID: {tenantToKeep.Id})");

        var tenantsToRemove = tenants
            .Where(t => t.Id != tenantToKeep.Id && t.Id != Guid.Parse("22222222-2222-2222-2222-222222222222"))
            .ToList();

        if (tenantsToRemove.Count == 0)
        {
            Console.WriteLine("Nenhum tenant antigo/mock para remover.");
            return;
        }

        var removeIds = tenantsToRemove.Select(t => t.Id).ToList();

        // 1. Remover tokens e sessões associados aos usuários dos tenants antigos
        var userIds = await db.Users.Where(u => removeIds.Contains(u.TenantId)).Select(u => u.Id).ToListAsync();

        var refreshTokens = await db.RefreshTokens.Where(rt => userIds.Contains(rt.UserId)).ToListAsync();
        db.RefreshTokens.RemoveRange(refreshTokens);

        var userSessions = await db.UserSessions.Where(us => userIds.Contains(us.UserId)).ToListAsync();
        db.UserSessions.RemoveRange(userSessions);

        var sellerProfiles = await db.SellerProfiles.Where(sp => removeIds.Contains(sp.TenantId)).ToListAsync();
        db.SellerProfiles.RemoveRange(sellerProfiles);

        // 2. Remover filiais dos tenants antigos
        var branches = await db.Branches.Where(b => removeIds.Contains(b.TenantId)).ToListAsync();
        db.Branches.RemoveRange(branches);
        Console.WriteLine($"Removidas {branches.Count} filiais vinculadas aos tenants antigos.");

        // 3. Remover usuários dos tenants antigos
        var users = await db.Users.Where(u => removeIds.Contains(u.TenantId)).ToListAsync();
        db.Users.RemoveRange(users);
        Console.WriteLine($"Removidos {users.Count} usuários vinculados aos tenants antigos.");

        // 4. Remover os tenants
        db.Tenants.RemoveRange(tenantsToRemove);
        await db.SaveChangesAsync();

        Console.WriteLine($"\nSUCCESS: Limpeza concluída! Removidos {tenantsToRemove.Count} tenants mock.");
    }
}
