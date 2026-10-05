# Performance e Otimização no Pipeline de Migração

Este documento define os limites operacionais, arquitetura de paginação em streaming e táticas de bulk insert necessárias para processamento de alto desempenho (>1 milhão de registros).

---

## ⚡ 1. Arquitetura de Streaming e Paginação

Para evitar estouro de memória (Out Of Memory - OOM) no servidor da API, o processador de arquivos e conexões remotas adota:
* **Leitura com IAsyncEnumerable**: Os dados não são carregados inteiramente em listas em memória (`List<T>`). Em vez disso, o parser de CSV lê e transmite dados em blocos sequenciais (batches) de forma assíncrona.
* **Paginação Backend**: Leituras no banco de dados legados usam cursores lógicos em vez de `Offset` clássico, eliminando a lentidão em contagens profundas.

---

## 🏎️ 2. Bulk Inserts de Alto Desempenho

Em cargas definitivas no banco Postgres, o ORM (Entity Framework) é ignorado em prol de inserções nativas de alta velocidade:

```csharp
// Exemplo de Bulk Copy nativo usado no Migration Engine
using (var writer = conn.BeginBinaryImport("COPY customers (id, tenant_id, name, document) FROM STDIN (FORMAT BINARY)"))
{
    foreach (var row in batch)
    {
        writer.StartRow();
        writer.Write(row.Id, NpgsqlDbType.Uuid);
        writer.Write(row.TenantId, NpgsqlDbType.Uuid);
        writer.Write(row.Name, NpgsqlDbType.Text);
        writer.Write(row.Document, NpgsqlDbType.Varchar);
    }
    writer.Complete();
}
```

> [!TIP]
> O uso do `BeginBinaryImport` (protocolo COPY do PostgreSQL) reduz o tempo de inserção de 1 milhão de registros de **~45 minutos** (via ORM convencional) para **menos de 30 segundos**.

---

## 📊 3. Limites e Regras Operacionais

* **Tamanho de Batch**: 2.000 registros por bloco para transações Postgres.
* **Limite do Arquivo CSV**: 50MB (aproximadamente 350.000 registros de clientes).
* **Paralelismo**: Máximo de **2 migrações simultâneas por Tenant** para preservar a saúde do pool de conexões do banco de dados operacional.
