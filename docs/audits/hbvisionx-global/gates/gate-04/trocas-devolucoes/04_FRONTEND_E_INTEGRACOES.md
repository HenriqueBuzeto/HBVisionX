# HBVisionX — Gate Global 04-A: Frontend, BFF e Integrações
## Módulo: Comercial / Trocas e Devoluções

---

### 1. Camada BFF (Backend For Frontend — Next.js 14 App Router)

A integração entre o navegador e a API C# do backend ocorre através de rotas dedicadas no Next.js, utilizando o helper corporativo `fetchBackendJson`:

| Rota BFF Next.js | Método | Rota Backend (.NET) | Encaminhamento de Cabeçalhos e Contexto |
| :--- | :--- | :--- | :--- |
| `app/api/returns/route.ts` | `GET` | `GET /api/returns` | Repassa `query params` (`status`, `search`, `page`, `pageSize`) e cabeçalho `X-Branch-Id`. |
| `app/api/returns/route.ts` | `POST` | `POST /api/returns` | Repassa body JSON, cabeçalhos de autenticação, `X-Branch-Id` e `Idempotency-Key`. |
| `app/api/returns/[id]/route.ts` | `GET` | `GET /api/returns/{id}` | Busca os detalhes completos com itens e logs da devolução selecionada. |
| `app/api/returns/[id]/process/route.ts` | `POST` | `POST /api/returns/{id}/process` | Envia comando de efetivação de estoque com repasse de `Idempotency-Key`. |
| `app/api/returns/[id]/cancel/route.ts` | `POST` | `POST /api/returns/{id}/cancel` | Envia comando de cancelamento com motivo e notas registradas. |
| `app/api/returns/sales/lookup/route.ts` | `GET` | `GET /api/returns/sales/lookup` | Busca vendas com saldo disponível para alimentar a criação. |

**Tratamento de Erros e Banners:**
Caso a API retorne erros de validação (ex: HTTP 400 por quantidade acima do disponível) ou HTTP 403 por permissão insuficiente, o BFF preserva o código e payload de erro originais, permitindo que a interface do usuário exiba mensagens claras em vez de falhas silenciosas.

---

### 2. Tela Principal de Trocas e Devoluções (`/comercial/trocas-devolucoes`)

A tela de listagem (`app/(app)/comercial/trocas-devolucoes/page.tsx`) foi completamente reescrita, substituindo o array em memória `MOCK_RETURNS` por chamadas à API real:

1. **Contexto Ativo de Filial:**
   - Integração com `useSecurity()` para obter `primaryBranchId` e as filiais ativas do usuário logado.
   - Envio automático do `X-Branch-Id` em todas as requisições de listagem.

2. **Indicadores e Métricas Dinâmicas:**
   - Os cards de topo (KPIs) são calculados reativamente com base nos dados reais retornados da API:
     - *Em Análise:* Contagem de registros com `status === 'PENDING_REVIEW'`.
     - *Concluídas:* Contagem de registros com `status === 'COMPLETED'`.
     - *Volume Restituído:* Soma do valor total dos itens devolvidos efetivados (`R$`).
     - *Itens em Movimento:* Quantidade total física de unidades devolvidas.

3. **Filtragem e Busca Textual em Tempo Real:**
   - Filtro dropdown por status: Todos, Em Análise, Concluídas, Canceladas, Rejeitadas.
   - Campo de busca textual por número da devolução (`DEV-XXXXXX`), cliente ou filial, com efeito *debounce* e atualização imediata via API.

4. **Modal / Dialog de Detalhamento e Ações:**
   - Visualização da data de criação, motivo, método de restituição e notas adicionais.
   - Tabela de itens com produto, quantidade, valor unitário e badge com a destinação de estoque (`RESTOCK`, `QUARANTINE`, `BLOCKED`, `NO_RETURN_TO_STOCK`).
   - Linha do tempo de auditoria (*Timeline*) renderizando os eventos gravados no backend (`Created`, `Processed`, `Cancelled`).
   - Botões operacionais:
     - **Processar e Efetivar Estoque:** Dispara `POST /api/returns/{id}/process`, com confirmação e atualização reativa do grid.
     - **Cancelar Solicitação:** Dispara `POST /api/returns/{id}/cancel`, solicitando o motivo do cancelamento e atualizando a interface.

---

### 3. Tela de Cadastro de Devolução (`/comercial/trocas-devolucoes/nova`)

O formulário em `app/(app)/comercial/trocas-devolucoes/nova/page.tsx` foi transformado de um protótipo visual em uma aplicação interativa:

1. **Busca e Resolução de Venda Original:**
   - O usuário digita o número da venda (ex: `VEN-001`) ou nome do cliente.
   - A chamada a `/api/returns/sales/lookup?query=...` retorna as vendas do tenant e calcula automaticamente a **quantidade máxima devolvível** de cada produto (descontando devoluções ativas anteriores).

2. **Seleção Inteligente de Itens:**
   - Exibição clara da quantidade vendida originalmente e da quantidade já devolvida no passado.
   - Validação reativa de formulário: o input numérico é limitado estritamente entre `1` e o saldo remanescente disponível.
   - Seleção da destinação de estoque individual por item: *Retornar ao Estoque Venda*, *Quarentena / Análise Técnica*, *Bloqueado / Avaria* ou *Não Retorna ao Estoque*.

3. **Envio Transacional e Idempotência:**
   - O formulário gera um UUID v4 no cabeçalho `Idempotency-Key` antes de disparar o `POST /api/returns`.
   - Ao concluir a criação, exibe notificação de sucesso e redireciona o usuário para a listagem principal, onde a nova solicitação surge em estado `PENDING_REVIEW`.

