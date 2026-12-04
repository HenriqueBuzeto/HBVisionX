# 09 — CÓDIGO MORTO, DUPLICADO E PLANO DE SANEAMENTO

---

## 1. DIRETRIZ FUNDAMENTAL DA DIRETORIA
Nenhum arquivo será excluído ou refatorado silenciosamente durante esta fase de auditoria. A remoção de qualquer item requer plano prévio e aprovação humana.

---

## 2. CANDIDATOS IDENTIFICADOS PARA SANEAMENTO POSTERIOR

1. **Scripts Temporários de Teste em Raiz:**
   - Alguns scripts `.bat` e `.ps1` pontuais em `scripts/testing/` que foram substituídos por testes unitários formais em xUnit.
   - *Ação sugerida após homologação:* Mover para `scripts/archive/`.
2. **Migrations Temporárias e Dry-Runs:**
   - `backend/src/OticaSaas.Infrastructure/Migrations/enterprise_migration_dryrun.sql`. Arquivo gerado para validação pontual de script SQL.
3. **Mocks Legados de Telas Iniciais:**
   - Mocks estáticos em `features/registry/entities/*/mocks.ts` que já foram substituídos por chamadas dinâmicas ao banco de dados via React Query.
