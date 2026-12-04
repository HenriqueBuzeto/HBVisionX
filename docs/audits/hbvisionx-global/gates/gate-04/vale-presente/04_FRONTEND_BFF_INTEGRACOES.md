# Frontend e Integração BFF — Vales-Presente (Gate Global 04-E)

## 1. Eliminação Definitiva do Mock Comercial
- A constante `MOCK_GIFT_CARDS` em `app/(app)/comercial/vale-presente/page.tsx` foi removida em sua totalidade.
- A tela agora consome endpoints reais persistidos via rotas BFF proxy Next.js.

---

## 2. Rotas BFF Next.js Criadas

1. `app/api/comercial/vale-presente/route.ts`:
   - `GET`: Encaminha para `/api/gift-cards/summary` repassando filtros de busca e status.
   - `POST`: Encaminha comando de emissão para `/api/gift-cards/issue` com cabeçalho `Idempotency-Key`.
2. `app/api/comercial/vale-presente/[id]/route.ts`:
   - `GET`: Encaminha para `/api/gift-cards/{id}` obtendo detalhes e extrato de transações.
3. `app/api/comercial/vale-presente/[id]/cancelar/route.ts`:
   - `POST`: Encaminha solicitação de cancelamento para `/api/gift-cards/{id}/cancel` com chave de idempotência.

---

## 3. Experiência de Usuário e Painel Operacional

1. **Cards de KPIs Reais:**
   - **Vales em Circulação:** Quantidade de cartões ativos em aberto e total histórico emitido.
   - **Saldo Total em Aberto:** Montante monetário passivo acumulado disponível para consumo.
   - **Resgates Concluídos:** Quantidade de amortizações em vendas e valor total já utilizado.
   - **Integridade Concorrente:** Indicação da proteção via EF Core OCC e banco transacional.
2. **Segurança e Privacidade:**
   - A listagem exibe códigos mascarados (`********1234`), protegendo o segredo do cartão contra operadores não autorizados.
3. **Diálogos Operacionais Interativos:**
   - **Diálogo de Emissão:** Permite criar novos vales definindo valor monetário, escopo (`Rede Geral` vs. `Filial`) e mensagem.
   - **Diálogo de Extrato:** Exibe a trilha de auditoria completa com cada movimentação (`ISSUE`, `REDEEM`, `REVERSAL`, `CANCEL`), data/hora, venda correlacionada, valor e saldo resultante.
   - **Diálogo de Cancelamento:** Permite estornar o saldo disponível de um vale com justificativa operacional.

