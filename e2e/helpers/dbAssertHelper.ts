import { Client } from "pg";

/**
 * Helper independente de asserção de banco de dados para os testes E2E do Gate 09-D.1
 * Conecta estritamente em hbvx_gate09_e2e (fail-closed se tentar conectar em otica_dev).
 */
export class DatabaseAssertHelper {
  private static connectionString =
    process.env.E2E_DB_CONNECTION ||
    "postgres://postgres:otica@localhost:5432/hbvx_gate09_e2e";

  private static validateTargetDatabase(connStr: string): void {
    if (connStr.toLowerCase().includes("otica_dev")) {
      throw new Error(
        "[PREFLIGHT_FAIL_CLOSED] Tentativa de conectar no banco proibido 'otica_dev' através do DatabaseAssertHelper!"
      );
    }
  }

  static async query<T = any>(sql: string, params: any[] = []): Promise<T[]> {
    this.validateTargetDatabase(this.connectionString);
    const client = new Client({
      connectionString: this.connectionString,
    });

    try {
      await client.connect();
      // Validar current_database() ativamente antes de qualquer consulta
      const dbCheck = await client.query("SELECT current_database() as db;");
      const currentDb = dbCheck.rows[0]?.db;
      if (currentDb !== "hbvx_gate09_e2e") {
        throw new Error(
          `[PREFLIGHT_FAIL_CLOSED] Banco incorreto detectado: ${currentDb}. Esperado: hbvx_gate09_e2e.`
        );
      }

      const res = await client.query(sql, params);
      return res.rows as T[];
    } finally {
      await client.end().catch(() => {});
    }
  }

  static async queryOne<T = any>(sql: string, params: any[] = []): Promise<T | null> {
    const rows = await this.query<T>(sql, params);
    return rows.length > 0 ? rows[0] : null;
  }
}

