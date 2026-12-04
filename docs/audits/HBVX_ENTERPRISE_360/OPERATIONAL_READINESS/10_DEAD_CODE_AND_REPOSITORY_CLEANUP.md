# 10 — INVENTÁRIO DE CÓDIGO MORTO, DUPLICIDADES E PLANO DE LIMPEZA DO REPOSITÓRIO

**Projeto:** HB Vision X — ERP SaaS Multi-Tenant & Multi-Branch para Óticas  
**Snapshot / Branch:** `audit/snapshot-commit-2026-10-22` (Commit: `ff6e9e481d802f5566f65c46fad8289ea6fc0772`)  
**Data:** 22/10/2026  
**Diretriz Primária:** NENHUM ARQUIVO SERÁ EXCLUÍDO NESTA FASE DE AUDITORIA.

---

## 1. CRITÉRIOS DE IDENTIFICAÇÃO DE CANDIDATOS À LIMPEZA

Para que um artefato seja classificado como candidato à limpeza posterior, avaliou-se:
1. **Presença de Referências no Código:** Busca estática e semântica por importações (`using`, `import`, `require`).
2. **Possível Uso Dinâmico:** Injeção de dependência via reflexão, DI do .NET ou rotas dinâmicas do Next.js.
3. **Risco de Quebra:** Impacto em builds de produção ou migrações históricas.
4. **Ganho Esperado:** Redução do tamanho do repositório, clareza arquitetural e velocidade de compilação.

---

## 2. INVENTÁRIO DOS ARQUIVOS CANDIDATOS À LIMPEZA CONTROLADA

| Caminho Completo do Arquivo | Tipo / Camada | Referências Encontradas | Motivo da Classificação | Risco | Ganho Estimado | Testes Necessários Pós-Remoção |
|---|---|:---:|---|:---:|:---:|---|
| `backend/src/OticaSaas.Infrastructure/Migrations/enterprise_migration_dryrun.sql` | SQL Dry-Run | Nenhuma (0) | Script gerado pontualmente para conferência de DDL. Não é executado em runtime. | Nulo | Redução de 85.000 linhas de código no Git. | Executar `dotnet ef database update --dry-run` para validar que o snapshot oficial é suficiente. |
| `scripts/testing/temp_test_runner.bat` | Script Batch | Nenhuma (0) | Script temporário de teste de build local. Substituído por tarefas formais do CI/CD. | Nulo | Limpeza do diretório de scripts. | Executar suíte de testes xUnit via CLI padrão. |
| `features/registry/entities/clients/mocks.ts` | Frontend Mocks | Legadas (substituídas) | Mocks estáticos de clientes utilizados antes da integração com o banco PostgreSQL. | Baixo | Elimina código que pode induzir desenvolvedores a testar contra dados falsos. | Validar carregamento da tela de clientes (`/cadastros/clientes`). |
| `features/registry/entities/products/mocks.ts` | Frontend Mocks | Legadas (substituídas) | Mocks estáticos de armações e lentes oftálmicas. | Baixo | Garante que o frontend use estritamente endpoints da API. | Validar listagem de produtos (`/cadastros/produtos`). |
| `app/api/admin-saas/transfer/route.ts` | Rota BFF | Apenas tela protótipo | Rota protótipo de transferência entre empresas não homologada no backend C#. | Médio | Previne tentativas de chamada de endpoints inexistentes no Core. | Testar painel de administração SaaS. |

---

## 3. PROTOCOLO DE SANEAMENTO FUTURO (PÓS-HOMOLOGAÇÃO)

A remoção dos arquivos listados acima deverá seguir o seguinte rito:
1. Criação de branch isolada `cleanup/safe-removal-candidates`.
2. Execução de build completo do backend (`dotnet build`) e frontend (`npm run build`).
3. Execução das suítes completas de testes automatizados (.NET 815 testes + Vitest 82 testes).
4. Submissão para revisão e aprovação formal da Diretoria antes de qualquer merge na branch principal.
