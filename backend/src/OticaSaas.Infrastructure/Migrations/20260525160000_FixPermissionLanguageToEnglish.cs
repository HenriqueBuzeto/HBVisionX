using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations;

public partial class FixPermissionLanguageToEnglish : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Atualizar ações de português para inglês na tabela permissions
        migrationBuilder.Sql(@"
UPDATE public.permissions
SET action = CASE action
    WHEN 'visualizar' THEN 'view'
    WHEN 'criar' THEN 'create'
    WHEN 'editar' THEN 'edit'
    WHEN 'excluir' THEN 'delete'
    WHEN 'aprovar' THEN 'approve'
    WHEN 'exportar' THEN 'export'
    ELSE action
END,
code = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(code,
    '.visualizar', '.view'),
    '.criar', '.create'),
    '.editar', '.edit'),
    '.excluir', '.delete'),
    '.aprovar', '.approve'),
    '.exportar', '.export')
WHERE action IN ('visualizar', 'criar', 'editar', 'excluir', 'aprovar', 'exportar');
        ");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Reverter para português (não recomendado, mas necessário para rollback)
        migrationBuilder.Sql(@"
UPDATE public.permissions
SET action = CASE action
    WHEN 'view' THEN 'visualizar'
    WHEN 'create' THEN 'criar'
    WHEN 'edit' THEN 'editar'
    WHEN 'delete' THEN 'excluir'
    WHEN 'approve' THEN 'aprovar'
    WHEN 'export' THEN 'exportar'
    ELSE action
END,
code = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(code,
    '.view', '.visualizar'),
    '.create', '.criar'),
    '.edit', '.editar'),
    '.delete', '.excluir'),
    '.approve', '.aprovar'),
    '.export', '.exportar')
WHERE action IN ('view', 'create', 'edit', 'delete', 'approve', 'export');
        ");
    }
}
