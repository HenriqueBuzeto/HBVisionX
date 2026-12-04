# HB VISION X — GATE 09-B: AMBIENTE ISOLADO DE HOMOLOGAÇÃO & TOPOLOGIA SINTÉTICA

**Data de Execução:** 04 de Novembro de 2026  
**Auditoria:** Enterprise 360° — Fase 09-B  
**Status:** **APROVADO (100% dos testes e garantias formais validados)**  
**Banco de Dados Autorizado:** `hbvx_gate09_e2e` (PostgreSQL local 5432)  
**Banco de Desenvolvimento Protegido:** `otica_dev` (**INTOCADO / PRESERVADO**)  
**Classificação de Prontidão Operacional:** NO-GO PARA OPERAÇÃO COM CLIENTES REAIS  

---

## 1. Resumo Executivo e Diretriz de Isolamento de Banco

Em atendimento estrito às ordens da Auditoria Enterprise 360° e ao parecer sênior da Fase 09-A:
1. **Bloqueio Mandatório do Banco `otica_dev`:** Foi formalmente proibido qualquer seed, reset, carga ou modificação na base de dados de desenvolvimento `otica_dev`.
2. **Criação do Banco de Homologação Isolado:** O banco exclusivo e descartável `hbvx_gate09_e2e` foi provisionado localmente na porta 5432.
3. **Migrações Oficiais EF Core:** Todas as migrations canônicas foram executadas do zero no banco isolado, totalizando **326 tabelas públicas** criadas.
4. **Proteção de Artefatos:** `.gitignore` foi configurado para impedir versionamento de credenciais, cookies de sessão, diretórios `playwright-report/`, `test-results/` e `.auth/`.

---

## 2. Preflight Fail-Closed de Conexão (`DatabaseEnvironmentPreflight`)

Foi desenvolvida a classe [`DatabaseEnvironmentPreflight.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Common/Seeding/DatabaseEnvironmentPreflight.cs) com validação em duas etapas:
1. **Análise Estática da Connection String:**
   - Rejeição imediata se apontar para `otica_dev`, `otica_prod`, `production` ou string vazia.
   - Bloqueio se `ASPNETCORE_ENVIRONMENT` estiver configurado como `Production`.
2. **Validação Dinâmica da Conexão Física Aberta:**
   - Consulta direta: `SELECT current_database(), current_user;`.
   - Se o banco físico retornado não for exatamente `hbvx_gate09_e2e`, a inicialização é abortada com exceção fatal `InvalidOperationException: FAIL_CLOSED_ENVIRONMENT_MISMATCH`.

---

## 3. Topologia Sintética e Identificadores Únicos (Gate 09-B)

Para eliminar riscos de conflitos com dados demonstrativos ou outros ambientes, foram alocados identificadores determinísticos dedicados (padrão v4):

### Ótica A — Ótica Visão Nobre (Operação Solo)
- **Tenant ID:** `a0000000-9999-4444-8888-000000000001`
- **Filial Matriz:** `a0000000-9999-4444-8888-000000000011` (CNPJ: `11222333000199`)
- **Warehouse:** `a0000000-9999-4444-8888-000000000021`
- **Caixa Físico:** `a0000000-9999-4444-8888-000000000031`
- **Usuários:**
  - Gerente Geral: `gerente.visao@test.example`
  - Vendedor: `vendedor.visao@test.example`
  - Operador de Caixa: `caixa.visao@test.example`
  - Operador Restrito: `restrito.visao@test.example`
- **Dados Mestres:**
  - Armação Ray-Ban Aviator RB3025 (Cód: `RB3025-GOLD-58`) — Saldo Inicial: 15 un
  - Lente Essilor Varilux Comfort Max (Cód: `VARILUX-COMFORT-167`) — Saldo Inicial: 30 un
  - Fornecedor Luxottica Brasil (`a0000000-9999-4444-8888-000000000051`)
  - Laboratório Essilor Lab Brasil (`a0000000-9999-4444-8888-000000000061`)
  - Cliente Carlos Alberto Mendes (CPF: `12345678901`, Limite Aprovado R$ 3.000,00)
  - Cliente Mariana Silva Ramos (CPF: `98765432100`, Limite Fail-Closed R$ 0,00)

### Ótica B — Rede Cristal de Óticas (Rede Multi-Filial)
- **Tenant ID:** `b0000000-9999-4444-8888-000000000002`
- **Filial Matriz (Centro):** `b0000000-9999-4444-8888-000000000011` (CNPJ: `22333444000188`)
- **Filial Shopping:** `b0000000-9999-4444-8888-000000000012` (CNPJ: `22333444000269`)
- **Usuários:**
  - Diretor Executivo: `diretor.cristal@test.example` (Acesso total a ambas as filiais)
  - Gerente Matriz: `gerente.matriz.cristal@test.example`
  - Gerente Shopping: `gerente.shopping.cristal@test.example` (Acesso restrito unicamente à Filial Shopping)
  - Vendedores e Caixas dedicados por unidade
- **Dados Mestres:**
  - Armação Prada Eyewear PR17WS (Cód: `PRADA-PR17WS-BLK`) — Saldo Matriz: 25 un | Saldo Shopping: 5 un
  - Lente Hoya MiYOSMART 1.59 (Cód: `HOYA-MIYOSMART-159`) — Saldo Matriz: 40 un | Saldo Shopping: 10 un
  - Laboratório Hoya Lab Brasil (`b0000000-9999-4444-8888-000000000061`)
  - Cliente Roberto Albuquerque (Limite R$ 5.000,00)
  - Cliente Fernanda Vasconcelos (Limite R$ 0,00)

---

## 4. Idempotência e SafeReset Atômico

- **Mecanismo de SafeReset:** Implementado em [`Gate09SyntheticReset.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Common/Seeding/Gate09SyntheticReset.cs).
- Executa exclusão transacional atômica filtrando explicitamente por `tenant_id IN (tenantA, tenantB)`.
- Exclui dependências relacionais respeitando constraints de integridade referencial (`profile_permissions`, tabelas de movimentações, recebíveis, profiles, branches e tenants).
- Jamais executa `TRUNCATE CASCADE` genérico ou afeta dados fora do escopo do Gate 09.

---

## 5. Resultados dos Testes de Homologação (Gate 09-B)

Suíte executada: [`Gate09BEnvironmentAndIsolationTests.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/tests/OticaSaas.Api.Tests/E2E/Gate09BEnvironmentAndIsolationTests.cs)
- **Preflight_Passes_On_Authorized_Isolated_Database:** APROVADO
- **Preflight_FailsClosed_On_Protected_Databases_Or_Production:** APROVADO
- **Seed_Is_Idempotent_And_SafeReset_Cleans_Only_Synthetic_Tenants:** APROVADO
- **Strict_Tenant_Isolation_CrossTenant_Query_And_Branch_Isolation_Passes:** APROVADO

**Total: 4/4 APROVADOS (100%)**

---

## 6. Contraprova do Ciclo de Vida de `BaseEntity`

Suíte executada: [`BaseEntityLifecycleCompatibilityTests.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/tests/OticaSaas.Api.Tests/BaseEntityLifecycleCompatibilityTests.cs)
- **Entities_Derived_From_BaseEntity_Or_AuditableEntity_Properly_Generate_Keys_And_Insert_As_Added:** APROVADO
- **Commercial_Chain_And_Audit_Entities_Lifecycle_Persistence_Passes:** APROVADO

**Resultado da Contraprova:** A remoção de `ValueGeneratedOnAdd()` em `BaseEntity.Id` manteve estabilidade total, sem concorrência espúria (`DbUpdateConcurrencyException`) e com propagação perfeita de PKs para entidades de domínio, agregados e tabelas de auditoria.

---

## 7. Conclusão e Transição para o Gate 09-C

O ambiente de homologação e os tenants sintéticos estão totalmente aprovados e validados no PostgreSQL real. O ambiente está 100% pronto e seguro para a execução das 12 jornadas automatizadas com Playwright em Chromium real (Gate 09-C).

