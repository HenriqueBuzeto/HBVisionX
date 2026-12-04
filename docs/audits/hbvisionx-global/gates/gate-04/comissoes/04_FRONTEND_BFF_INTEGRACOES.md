# HBVisionX — Gate Global 04-B: Frontend, BFF e Integrações
## Módulo: Comercial / Comissões de Vendedores

---

### 1. Camada BFF (Next.js 14 App Router)

A interface em Next.js comunica-se com a API corporativa através dos endpoints dedicados em `app/api/commissions/`:

| Rota BFF | Método | Rota Backend (.NET) | Responsabilidade |
| :--- | :--- | :--- | :--- |
| `app/api/commissions/route.ts` | `GET` | `GET /api/commissions` | Encaminha parâmetros de busca e competência, repassando autenticação e cabeçalho `X-Branch-Id`. |
| `app/api/commissions/[id]/route.ts` | `GET` | `GET /api/commissions/{id}` | Busca os detalhes analíticos da comissão e histórico de estornos. |
| `app/api/commissions/approve/route.ts` | `POST` | `POST /api/commissions/approve` | Dispara aprovação da competência ativa com `Idempotency-Key` automática. |
| `app/api/commissions/settle/route.ts` | `POST` | `POST /api/commissions/settle` | Submete a liquidação e pagamento com referência de liquidação. |

Todos os proxies utilizam `fetchBackendJson` (`app/api/_proxy/backendFetch`), garantindo integridade de sessão, renovação de tokens JWT e propagação segura de cabeçalhos.

---

### 2. Interface do Usuário (`/comercial/comissoes/page.tsx`)

A tela de comissões foi desmockada integralmente, removendo o array estático `MOCK_COMMISSIONS` e conectando-se a dados persistidos:

1. **Painel de Indicadores (KPIs Globais Não-Paginados):**
   - **Comissão Total Gerada:** Soma das comissões brutas originais da competência.
   - **Pendente de Conferência:** Total líquido aguardando aprovação do gestor.
   - **Estornos e Devoluções:** Deduções acumuladas por devoluções do Gate 04-A.
   - **Líquido a Pagar:** Saldo líquido final a ser repassado aos vendedores.
   - *Garantia:* Os valores refletem todo o universo filtrado no backend, não apenas os registros da página atual do grid.

2. **Filtros e Controles Operacionais:**
   - Seletor de mês/ano de competência (`type="month"`, padrão mês corrente).
   - Dropdown por status: Todos, Pendentes, Aprovadas, Liquidadas, Estornadas.
   - Busca textual por número da venda ou nome do vendedor.
   - Botão **"Aprovar Competência"**: Transiciona as comissões pendentes para o status aprovado.
   - Botão **"Recarregar"**: Atualiza a listagem com spinner de carregamento.

3. **Dialog de Detalhamento Analítico:**
   - Visualização da venda, cliente, filial e data.
   - Composição matemática do cálculo (base elegível, alíquota %, comissão bruta, deduções e líquido).
   - Card dedicado com o **Histórico de Estornos e Ajustes**, exibindo tipo do estorno, motivo, data/hora e o ID da devolução originária (`SourceReturnId`).

4. **Tratamento Resiliente de Estados:**
   - Estado de carregamento com feedback visual (*skeleton / spinner*).
   - Banner de erro em caso de falha de comunicação com o servidor.
   - Estado vazio quando não houver registros para o período selecionado.

