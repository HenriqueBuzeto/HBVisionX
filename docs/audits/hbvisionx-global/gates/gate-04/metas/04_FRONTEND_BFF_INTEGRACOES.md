# HBVisionX — Gate Global 04-C: Frontend, BFF e Integrações
## Módulo: Comercial / Metas de Vendedores

---

### 1. Camada BFF (Next.js 14 App Router)

A camada de interface conecta-se de forma segura à API através das rotas dedicadas em `app/api/sales-goals/`:

| Rota BFF | Método | Rota Backend (.NET) | Responsabilidade e Segurança |
| :--- | :--- | :--- | :--- |
| `app/api/sales-goals/route.ts` | `GET` | `GET /api/sales-goals` | Encaminha parâmetros de busca e competência repassando os cabeçalhos de autenticação e `X-Branch-Id`. |
| `app/api/sales-goals/route.ts` | `POST` | `POST /api/sales-goals` | Envia o comando de criação com injeção automática de `Idempotency-Key` via UUID v4. |
| `app/api/sales-goals/[id]/route.ts` | `GET` | `GET /api/sales-goals/{id}` | Busca os detalhes completos da meta e seu histórico de eventos de auditoria. |

---

### 2. Interface de Usuário Reativa (`/comercial/metas/page.tsx`)

A tela de metas foi integralmente desmockada, removendo a constante em memória `MOCK_GOALS` e adicionando recursos avançados de ERP:

1. **Cards de KPIs Consolidados Não-Paginados:**
   - **Meta Global Consolidada:** Total da soma dos alvos (`target_amount`) de todas as metas da competência.
   - **Faturamento Realizado:** Total faturado líquido deduzido de cancelamentos e devoluções.
   - **Taxa de Atingimento Médio:** Percentual ponderado global com barra de progresso visual.
   - **Metas Superadas:** Contagem de metas com atingimento $\ge 100\%$.
   - *Garantia:* Os valores refletem os dados agregados de todo o banco no backend, nunca limitados pelos 20 registros da página atual da tabela.

2. **Quadro Analítico de Metas:**
   - Visualização por vendedor (meta individual) ou filial (meta de equipe).
   - Barra de progresso reativa com destaque visual e badge "Bateu meta" para alvos alcançados.
   - Seletor de competência mensal (`YYYY-MM`), filtro de status e busca em tempo real.

3. **Modal de Auditoria de Eventos:**
   - Exibe a linha do tempo de mutações da meta.
   - Apresenta ícones contextuais de acréscimo (verde) ou dedução por devolução (vermelho), o valor anterior riscado e o novo saldo realizado, além da data/hora e justificativa.

4. **Modal de Definição de Nova Meta:**
   - Formulário operacional com validação de valor alvo superior a zero, vinculado à filial ativa e à competência selecionada.

