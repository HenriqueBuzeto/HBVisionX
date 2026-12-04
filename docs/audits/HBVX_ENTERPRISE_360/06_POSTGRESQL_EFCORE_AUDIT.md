# 06 — AUDITORIA DO POSTGRESQL E EF CORE

**Banco de Dados:** PostgreSQL 16  
**ORM:** Entity Framework Core 10  
**Total de Entidades:** 341  
**Total de Migrations:** 130

---

## 1. ISOLAMENTO MULTI-TENANT
- O isolamento entre empresas concorrentes não depende do desenvolvedor lembrar de colocar `where(t => t.TenantId == tenantId)`.
- É configurado no `AppDbContext.cs` via **Global Query Filters** para todas as entidades derivadas de `BaseTenantEntity`.
- Chaves compostas incluem `TenantId` para impedir colisão de índices e garantir integridade referencial física.

---

## 2. INTEGRIDADE MONETÁRIA E PRECISÃO DECIMAL
- Todas as colunas financeiras (preços de produtos, faturas SaaS, juros, descontos e caixa) utilizam estritamente o tipo SQL `numeric(18,2)`.
- Não há uso de tipos de ponto flutuante (`float`/`double`) para moedas, eliminando erros de arredondamento.

---

## 3. MIGRATIONS E MODEL SNAPSHOT
- Todas as 130 migrations aplicam-se sequencialmente sem falhas.
- O `AppDbContextModelSnapshot.cs` está sincronizado com as classes de entidade do domínio.
- Nenhuma migration destrutiva ou remoção de coluna histórica foi detectada.
