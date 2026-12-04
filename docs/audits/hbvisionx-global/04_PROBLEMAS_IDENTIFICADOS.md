# HBVisionX — 04 Problemas Identificados (Reconciliado)
**Classificação por Severidade:** Crítico, Alto, Médio e Baixo  
**Status de Execução:** Auditoria Estática e Diagnóstica (Sem correções)

---

## 1. Problemas Críticos (Severidade: CRÍTICO)
*Nenhuma vulnerabilidade comprovada de isolamento de tenant, vazamento de chaves ou risco direto de perda de dados persistidos foi identificada.*

---

## 2. Problemas Altos (Severidade: ALTO)

### PROB-ALT-01: Desconexão de Rotas do Módulo Óptica
- **Módulo:** Óptica
- **Rotas afetadas:** `/optica/receitas`, `/optica/historico-receitas`, `/optica/medidas-cliente`, `/optica/simulacao-lentes`, `/optica/adaptacao-lentes`, `/optica/garantias`, `/optica/retornos`.
- **Descrição:** O sidebar possui 7 links apontando para `/optica/*`, porém não existem diretórios ou arquivos `page.tsx` correspondentes sob `app/(app)/optica`. O backend possui controllers (`PrescriptionsController.cs`) e APIs prontas, mas os usuários encontram erro 404 ao navegar pelo menu.
- **Evidência:** Falta de arquivos em `app/(app)/optica/`.

### PROB-ALT-02: Desconexão de Rotas do Módulo Ordens e Laboratório
- **Módulo:** Ordens e Laboratório
- **Rotas afetadas:** `/ordens-laboratorio/ordens-servico`, `/ordens-laboratorio/itens-ordem`, `/ordens-laboratorio/pedidos-laboratorio`, `/ordens-laboratorio/acompanhamento`, etc.
- **Descrição:** O sidebar aponta para `/ordens-laboratorio/*`, enquanto a implementação real existente de Ordens de Serviço está localizada em `/comercial/ordens-servico` e `/laboratorio/ordens-servico`. O menu lateral está apontando para rotas inexistentes em vez dos caminhos reais já criados.
- **Evidência:** Rotas 404 ao clicar na sidebar; páginas reais existem em `app/(app)/comercial/ordens-servico/page.tsx`.

### PROB-ALT-03: Desconexão de Rotas do Módulo Fiscal
- **Módulo:** Fiscal
- **Rotas afetadas:** `/fiscal/configuracoes`, `/fiscal/natureza-operacao`, `/fiscal/cfop`, `/fiscal/ncm`, `/fiscal/regras-tributarias`, `/fiscal/nfce`, `/fiscal/nfe`, `/fiscal/cancelamentos`, etc.
- **Descrição:** O sidebar lista 13 páginas fiscais sob `/fiscal/*`. No entanto, no frontend só existem `app/(app)/fiscal/documentos` e `app/(app)/fiscal/jobs`, além de `app/(app)/settings/fiscal`. As rotas diretas do menu levam a 404.
- **Evidência:** Diretório `app/(app)/fiscal` possui apenas `documentos` e `jobs`.

### PROB-ALT-04: Identificadores Fixos (Mock / Demo / Zero GUID) em Chamadas de API Multi-Branch
- **Módulo:** Comercial & Financeiro
- **Rotas afetadas:**
  - `HBVX-AUD-055` (`/comercial/pricing`): presença de `const mockBranchId = "b1b2c3d4-e5f6-7890-1234-567890abcdef"` e `mockTenantId`.
  - `HBVX-AUD-104` (`/financeiro/dre`): presença de GUID zerado fixo `00000000-0000-0000-0000-000000000000` na chamada de accrual-statement.
  - `HBVX-AUD-106` (`/financeiro/forecast`): presença de `demoBranchId`, `demoScenarioId`, `demoRevisionId` fixos.
  - `HBVX-AUD-107` (`/financeiro/tesouraria`): presença de `const mockBranchId = "d3b07384-d113-4248-a6d0-e18e87d46811"`.
- **Descrição:** Variáveis de fallback fixas inseridas na montagem das URLs de endpoints, comprometendo a segregação dinâmica de filial se não substituídas pelo contexto do usuário.
- **Evidência:** Linhas com variáveis estáticas no código das páginas Next.js.

---

## 3. Problemas Médios (Severidade: MÉDIO)

### PROB-MED-01: Telas Operando Exclusivamente sobre Mock em Memória
- **Módulo:** Comercial
- **Rotas afetadas:** `/comercial/trocas-devolucoes`, `/comercial/comissoes`, `/comercial/metas`, `/comercial/convenios`, `/comercial/vale-presente`.
- **Descrição:** Páginas com interfaces visuais completas, mas operando estritamente sobre constantes mock em memória, sem chamadas a endpoints da API, apesar de existirem controllers no backend (`CommissionsApi.cs`, `ReturnsController.cs`, `GiftCardsApi.cs`, `ConventionsApi.cs`). Teto de 35% de completude técnica aplicado.
- **Evidência:** Códigos-fonte sem chamadas de `fetch` ou proxies.

### PROB-MED-02: Rota `/cadastros/servicos` sem Suporte na Rota Dinâmica
- **Módulo:** Cadastros
- **Descrição:** Enquanto `/cadastros/cargos`, `/cadastros/empresas`, `/cadastros/filiais` e `/cadastros/tabelas-preco` são atendidos por `app/(app)/cadastros/[entity]/page.tsx`, a entidade `servicos` não possui entrada no objeto `ENTITY_PERMISSIONS`.
- **Evidência:** `app/(app)/cadastros/[entity]/page.tsx` linhas 25-175.

### PROB-MED-03: Falhas no Teardown / Cleanup da Base E2E Local
- **Módulo:** Testes E2E / Infraestrutura de Teste
- **Descrição:** 2 dos 900 testes de integração (`Gate09BEnvironmentAndIsolationTests.Strict_Tenant_Isolation_CrossTenant_Query_And_Branch_Isolation_Passes` e `Seed_Is_Idempotent_And_SafeReset_Cleans_Only_Synthetic_Tenants`) falham devido a resíduos em banco de desenvolvimento (FK RESTRICT em `fiscal_document_items` e divergência de saldo `21.00M` vs `25M`).
- **Evidência:** Execução de `OticaSaas.Api.Tests` em 10/11/2026.

---

## 4. Problemas Baixos (Severidade: BAIXO)

### PROB-BAI-01: Módulo Ajuda e E-commerce Inexistentes no Frontend
- **Módulos:** Ajuda & E-commerce
- **Descrição:** Itens listados na Sidebar sem páginas criadas no frontend.
