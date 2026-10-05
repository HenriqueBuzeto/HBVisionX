# Arquitetura do Pipeline de Migração de Dados (Migration Engine)

Este documento descreve a arquitetura de processamento em lote, as transformações e a máquina de estados que governa a migração de dados no ecossistema Ótica SaaS.

---

## 🧭 1. Fluxo do Pipeline

O processamento é dividido em etapas síncronas e assíncronas para garantir que grandes volumes de dados não causem estouro de memória ou bloqueios prolongados de banco de dados.

```mermaid
graph TD
    A[Upload do CSV/Origem] --> B[Ingestão Staging - Raw]
    B --> C[Mapeamento Semântico de Tabelas/Colunas]
    C --> D[Simulação Dry-Run - Validação Lógica]
    D --> E[Execução em Sandbox - Validação Física de FKs/Constraints]
    E --> F[Aprovação do Supervisor]
    F --> G[Backup de Checkpoint de Rollback]
    G --> H[Carga de Produção - Bulk Copy]
    H --> I[Conclusão e Registro de Auditoria]
```

---

## 🚦 2. Máquina de Estados do Job

Cada `MigrationJob` segue um ciclo de vida rígido baseado em estados determinados no backend:

| Estado | Descrição |
| :--- | :--- |
| `Draft` | O Job foi criado, mas os mapeamentos e origens ainda estão sendo estruturados. |
| `WaitingValidation` | Os arquivos foram enviados e estão aguardando o trigger de análise. |
| `Mapping` | O motor de similaridade semântica está sugerindo e salvando correspondências. |
| `Ready` | O mapeamento de tabelas/colunas foi confirmado pelo administrador. Pronto para Dry-run/Sandbox. |
| `Running` | Processo físico de importação em andamento no worker de segundo plano. |
| `Completed` | Todos os registros válidos foram inseridos e confirmados com sucesso. |
| `Failed` | Ocorreu um erro crítico durante a importação. Estado atual inalterado no banco real. |
| `RollbackRequired` | Erro referencial forçou a sinalização de reversão automática. |
| `ManualReview` | Registros retidos na quarentena aguardam intervenção humana. |

---

## 🧬 3. Motor de Similaridade Semântica

A sugestão de mapeamentos automáticos calcula o Score de Confiança com base em dois pesos principais:
1. **Similaridade Léxica (distância de Levenshtein)**: Mede a proximidade de grafia dos nomes de colunas e tabelas (ex: `cliente` vs `clientes`).
2. **Dicionário Semântico**: Chaveamento de sinônimos pré-definidos no banco (ex: `pessoa` ➔ `customers`, `cod_prod` ➔ `sku`).

> [!NOTE]
> Para scores abaixo de **80% de confiança**, a validação e mapeamento manual pelo operador é estritamente exigida pelo sistema na interface.
