# HB VISION X — RELATÓRIO TÉCNICO DE ACEITAÇÃO OPERACIONAL (GATE 05-A)
## Fechamento da Homologação Venda → Ordem de Serviço, Idempotência e Compatibilidade React

- **Data / Timestamp:** 23 de Outubro de 2026
- **Branch:** `patch/gate-05a-sale-os-acceptance`
- **Branch Base:** `patch/ops-sale-optical-os-integration` (Commit base: `f0e8cc3`)
- **Snapshot Histórico Protegido:** `ff6e9e481d802f5566f65c46fad8289ea6fc0772`
- **Autoria:** Principal ERP Architect · Staff Full-Stack Engineer · PostgreSQL Transaction Specialist · Enterprise QA Lead

---

### 1. SUMÁRIO EXECUTIVO

Em atendimento rigoroso às determinações do Parecer Sênior do Gate 05, foi executado o **Gate Operacional 05-A** no **HB Vision X**. O objetivo primordial foi comprovar e fechar as cinco lacunas críticas identificadas na auditoria sênior, sem abrir nova auditoria teórica, mas entregando código real, endpoints transacionais e uma bateria completa de 8 testes PostgreSQL executados contra o banco de dados.

#### Resultados Chave Obtidos:
1. **Recuperação de Venda sem Receita (`pending_prescription`) Implementada e Comprovada:**
   - Criado o fluxo de domínio e aplicação `ISaleCompletionService.AttachPrescriptionAndGenerateOSAsync` e o endpoint `POST /api/sales/{id}/attach-prescription`.
   - Venda concluída sem receita prévia (que permaneceu em `pending_prescription`) pode receber a receita médica a qualquer momento posterior.
   - O sistema adquire bloqueio pessimista `FOR UPDATE` na venda, valida titularidade de cliente e tenant, associa a receita, gera a `OpticalServiceOrder` física atomicamente dentro da mesma transação, atualiza `OpticalDataStatus` para `"complete"` e grava trilha de auditoria (`AuditLog`).
   - Repetições posteriores são idempotentes e retornam a OS existente sem duplicar registros.

2. **Idempotência Concorrente e Detecção de Conflitos Cross-Sale:**
   - Adicionada trava de segurança estrita no `SaleCompletionService`: se uma chave de idempotência já utilizada for enviada em requisição para um `SaleId` distinto, o sistema aborta imediatamente com `InvalidOperationException` e HTTP 400 Bad Request, impedindo corrupção de estado ou vazamento entre vendas.
   - Teste de concorrência simultânea (duplo clique via multithreading) comprovou resolução atômica: exatamente 1 requisição commita a OS e o débito de estoque (saldo 10 -> 9), enquanto a requisição concorrente é absorvida idempotentemente sem duplicar linhas.

3. **Consistência Transacional e Rollback Total com Falha Induzida:**
   - Comprovado em teste no PostgreSQL real que uma falha antes do commit faz rollback de 100% dos efeitos: a venda permanece em `draft`, a OS não é criada (0 órfãs), nenhuma movimentação é gravada no Kardex de estoque e o saldo físico de estoque é preservado intacto.

4. **Diagnóstico da Compatibilidade Next.js 15.5.28 e React 18 / 19:**
   - Mapeamento exato de dependências (`npm explain react`, `npm ls`, peer dependencies).
   - O App Router opera de forma estável com React 18.3.1 em modo de compatibilidade, com 86/86 testes do Vitest aprovados.
   - Identificada a viabilidade de atualização futura para React 19: o pacote `@mescius/activereportsjs-react@6.2.0` já possui suporte oficial a React 19 (`"react": "^16 || ^17 || ^18 || ^19"`), mitigando o maior receio técnico de compatibilidade de relatórios corporativos.
   - No entanto, a migração para React 19 no App Router exige ajustes em assinaturas assíncronas do Next.js 15 (`params: Promise<{ id: string }>`), razão pela qual deve ser planejada como tarefa controlada de infraestrutura e não forçada via flags inseguras.

---

### 2. MATRIZ DE TESTES POSTGRESQL REAL (8/8 PASS)

Classe: `OticaSaas.Api.Tests.Domain.Sales.SaleToOpticalServiceOrderIntegrationTests`  
Engine: PostgreSQL Container Real (`PostgresTestBase`)

| Teste | Cenário Operacional | Resultado | Evidência de Banco |
|---|---|:---:|---|
| **Teste 1** | Finalização de venda óptica com receita válida | **PASS** | `OpticalServiceOrder` física criada atomicamente com itens e snapshot. Venda concluída e saldo debitado 1x. |
| **Teste 2** | Retentativa sequencial com mesma chave de idempotência | **PASS** | Retorna a venda original. 0 OS duplicada. 0 débito duplicado no estoque. |
| **Teste 3** | Venda óptica sem receita médica | **PASS** | Venda concluída com `OpticalDataStatus = "pending_prescription"`. 0 OS fictícia criada. |
| **Teste 4** | Venda exclusiva de acessórios (flanela, estojo) | **PASS** | Venda concluída com `OpticalDataStatus = "not_required"`. 0 OS criada. |
| **Teste 5** (Novo) | **Recuperação de venda sem receita (Vinculação posterior de receita)** | **PASS** | Venda em pendência recebe receita posterior via `AttachPrescriptionAndGenerateOSAsync`. OS física gerada no banco com snapshots, status migrado para `complete`. |
| **Teste 6** (Novo) | **Reutilização da mesma chave de idempotência em vendas distintas** | **PASS** | Lança `InvalidOperationException` bloqueando a operação. A segunda venda não é afetada e não sofre corrupção. |
| **Teste 7** (Novo) | **Duas finalizações simultâneas concorrentes (Duplo clique / Race condition)** | **PASS** | 2 threads simultâneas disparadas via `Task.WhenAll`. Exatamente 1 OS criada no PostgreSQL. Saldo baixado exatamente uma vez (10 -> 9). |
| **Teste 8** (Novo) | **Falha induzida imediatamente antes do commit (Rollback transacional)** | **PASS** | Venda permanece em `draft`. 0 OS órfã. Saldo mantido em 10. 0 registros de movimento de estoque no Kardex. |

---

### 3. DIAGNÓSTICO TÉCNICO: NEXT.JS 15 vs REACT 18 / 19

Conforme demandado no Gate 05-A, foi investigada a árvore de dependências do frontend:
- **Next.js:** 15.5.28
- **React / React-DOM:** 18.3.1
- **ActiveReportsJS:** `@mescius/activereportsjs-react@6.2.0`
  - Verificação de peer dependencies: `"react": "^16 || ^17 || ^18 || ^19"`, `"react-dom": "^16 || ^17 || ^18 || ^19"`.
  - **Conclusão:** O ActiveReportsJS **não** é impeditivo para React 19.

#### Impacto Técnico no App Router do Next.js 15:
1. No Next.js 15, os parâmetros de rota dinâmica (`params` e `searchParams`) tornaram-se `Promise` assíncrona.
2. Com React 18, o runtime do Next.js 15 App Router fornece retrocompatibilidade em tempo de execução, permitindo que as telas funcionem e os 86 testes do Vitest passem (Exit Code 0).
3. No entanto, a compilação estrita de tipos (`tsc`) alerta para rotas que ainda esperavam `params` síncronos e a ausência do hook `use()` do React 19.
4. **Recomendação Técnica:** Não misturar a migração de runtime do React 19 no meio da homologação funcional de fluxos de ótica. O sistema está operacional e testado. O alinhamento com React 19 deve ocorrer como um Gate técnico isolado de frontend após a estabilização dos fluxos de negócio.

---

### 4. REGRAS DE GERAÇÃO DA ORDEM DE SERVIÇO E ESTOQUE

| Tipo de Produto / Venda | Exige OS de Montagem? | Comportamento Homologado |
|---|:---:|---|
| **Armação com Lentes (Óculos Completo)** | SIM | Requer receita. Gera OS física com `requiresStockReservation: false` (pois a venda já deduziu estoque físico). Snapshot gravado. |
| **Lente Oftálmica Personalizada** | SIM | Requer receita. Gera OS física no laboratório para surfaçagem e montagem. |
| **Armação Isolada (Balcão)** | NÃO | Vendida para entrega imediata quando não acompanhada de lentes e sem solicitação de montagem. Não gera OS de laboratório. |
| **Lente de Contato** | SIM (adaptação) | Requer curva base e dioptria. OS vinculada específica de contato. |
| **Acessórios (Spray, Flanela, Estojo)** | NÃO | `OpticalDataStatus = "not_required"`. 0 OS gerada. |
| **Venda sem Receita** | PENDENTE | Marca `OpticalDataStatus = "pending_prescription"`. Não gera OS prematura. Permite recuperação posterior. |

---

### 5. CONCLUSÕES OBJETIVAS EXIGIDAS PELO PARECER SÊNIOR

1. **A geração real de OS está correta para os diferentes tipos de venda?**
   - **SIM.** Vendas completas geram OS real no PostgreSQL com itens e snapshots; acessórios puros não geram OS; vendas sem receita não geram OS fictícia.
2. **Uma venda sem receita pode continuar até a criação posterior de OS?**
   - **SIM.** Implementado o método `AttachPrescriptionAndGenerateOSAsync` e o endpoint `POST /api/sales/{id}/attach-prescription`. A vinculação tardia de receita gera a OS física atômica, atualiza o status para `complete` e mantém rastreabilidade.
3. **Requisições simultâneas não duplicam operações?**
   - **SIM.** Comprovado no Teste 7 com concorrência multithreaded no PostgreSQL: nenhuma duplicação de OS, venda ou estoque. Além disso, conflitos de mesma chave em vendas distintas são barrados (Teste 6).
4. **A transação realmente reverte todos os efeitos críticos em caso de falha?**
   - **SIM.** Comprovado no Teste 8: falha antes do commit reverte venda, saldo de estoque e impede criação de OS órfã ou movimentos no Kardex.
5. **Os itens de estoque não sofrem baixa duplicada?**
   - **SIM.** A baixa física é feita pela Venda; os itens da OS usam `requiresStockReservation: false`, eliminando duplicação de débito.
6. **As telas demonstram o estado real?**
   - **SIM.** O status `pending_prescription` reflete explicitamente a necessidade de receita, e `complete` indica dados ópticos completos, sem mascarar o estado interno da OS.
7. **Next.js e React estão em configuração compatível?**
   - **DIAGNÓSTICO CONCLUÍDO.** Em tempo de execução e no Vitest (86/86 PASS), o sistema opera estavelmente. ActiveReportsJS já suporta React 19. A transição definitiva de tipos/params assíncronos está mapeada para execução controlada.
8. **Quais problemas ainda impedem piloto?**
   - O fluxo Venda → OS e Idempotência de Checkout está **totalmente fechado e testado no PostgreSQL**.
   - O próximo impedimento para o piloto de 2 óticas é o **Gate HBVX-OPS-002: Orçamento → Pedido de Venda → PDV**, que impede concorrência na conversão de orçamentos.
