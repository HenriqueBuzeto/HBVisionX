using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OticaSaas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReconcileMigrationChildForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 FROM pg_constraint
                        WHERE conname = 'fk_migration_rollback_points_migration_projects_migration_project_id'
                    ) THEN
                        ALTER TABLE migration_rollback_points
                            ADD CONSTRAINT fk_migration_rollback_points_migration_projects_migration_project_id
                            FOREIGN KEY (migration_project_id)
                            REFERENCES migration_projects (id)
                            ON DELETE CASCADE;
                    END IF;

                    IF NOT EXISTS (
                        SELECT 1 FROM pg_constraint
                        WHERE conname = 'fk_migration_table_mappings_migration_projects_migration_project_id'
                    ) THEN
                        ALTER TABLE migration_table_mappings
                            ADD CONSTRAINT fk_migration_table_mappings_migration_projects_migration_project_id
                            FOREIGN KEY (migration_project_id)
                            REFERENCES migration_projects (id)
                            ON DELETE CASCADE;
                    END IF;
                END $$;

                CREATE INDEX IF NOT EXISTS ix_migration_rollback_points_migration_project_id
                    ON migration_rollback_points (migration_project_id);

                CREATE INDEX IF NOT EXISTS ix_migration_table_mappings_migration_project_id
                    ON migration_table_mappings (migration_project_id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS ix_migration_table_mappings_migration_project_id;
                DROP INDEX IF EXISTS ix_migration_rollback_points_migration_project_id;
                ALTER TABLE migration_table_mappings
                    DROP CONSTRAINT IF EXISTS fk_migration_table_mappings_migration_projects_migration_project_id;
                ALTER TABLE migration_rollback_points
                    DROP CONSTRAINT IF EXISTS fk_migration_rollback_points_migration_projects_migration_project_id;
                """);
        }
    }
}
