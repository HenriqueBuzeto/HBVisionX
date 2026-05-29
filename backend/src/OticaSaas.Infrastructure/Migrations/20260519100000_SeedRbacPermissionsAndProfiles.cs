using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations;

public partial class SeedRbacPermissionsAndProfiles : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Criar os 5 perfis padrão
        migrationBuilder.Sql(@"
INSERT INTO public.profiles (id, tenant_id, name, description, status, type, hierarchy_level, is_system, requires_approval_for_sensitive_actions, created_at, updated_at)
VALUES
('00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000000', 'Administrador', 'Acesso total a todo o sistema', 'active', 'system', 1, true, false, now(), now()),
('00000000-0000-0000-0000-000000000002', '00000000-0000-0000-0000-000000000000', 'Gerente', 'Acesso quase total, exceto configurações do sistema', 'active', 'system', 2, true, true, now(), now()),
('00000000-0000-0000-0000-000000000003', '00000000-0000-0000-0000-000000000000', 'Vendedor', 'Foco em comercial, óptica e clientes', 'active', 'system', 3, true, false, now(), now()),
('00000000-0000-0000-0000-000000000004', '00000000-0000-0000-0000-000000000000', 'Financeiro', 'Foco em financeiro, fiscal e relatórios', 'active', 'system', 3, true, false, now(), now()),
('00000000-0000-0000-0000-000000000005', '00000000-0000-0000-0000-000000000000', 'Operacional', 'Foco em estoque, compras e ordens de serviço', 'active', 'system', 3, true, false, now(), now())
ON CONFLICT (id) DO NOTHING;
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Remove os perfis padrão
        migrationBuilder.Sql(@"
DELETE FROM public.profile_permissions WHERE profile_id IN (
    '00000000-0000-0000-0000-000000000001',
    '00000000-0000-0000-0000-000000000002',
    '00000000-0000-0000-0000-000000000003',
    '00000000-0000-0000-0000-000000000004',
    '00000000-0000-0000-0000-000000000005'
);

DELETE FROM public.profiles WHERE id IN (
    '00000000-0000-0000-0000-000000000001',
    '00000000-0000-0000-0000-000000000002',
    '00000000-0000-0000-0000-000000000003',
    '00000000-0000-0000-0000-000000000004',
    '00000000-0000-0000-0000-000000000005'
);
");
    }
}
