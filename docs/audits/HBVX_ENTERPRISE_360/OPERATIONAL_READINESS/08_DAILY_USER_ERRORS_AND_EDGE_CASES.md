# 08 — MATRIZ DE ERROS DO COTIDIANO DA ÓTICA E CASOS EXTREMOS

O sistema HB Vision X precisa ser à prova de erros humanos e falhas operacionais do balcão de atendimento. Esta matriz mapeia os cenários reais do dia a dia e o comportamento esperado:

| Módulo | Cenário de Falha Cotidiana | Comportamento Atual no Código | Comportamento Esperado (Padrão Enterprise) | Status |
|---|---|---|---|:---:|
| **PDV** | Duplo clique no botão "Finalizar Venda" | Trava no frontend via estado `isSubmitting` | Idempotência no backend via `X-Correlation-Id` impedindo venda duplicada | **ADEQUADO** |
| **PDV** | Queda de internet durante a finalização | Retorno de erro no fetch | Manter venda salva como Rascunho sem descontar estoque | **ADEQUADO** |
| **PDV** | Dois atendentes vendendo a última armação | Concorrência Otimista (OCC) no EF Core | O segundo operador recebe aviso: "Saldo esgotado por outro terminal" | **ADEQUADO** |
| **Estoque** | Transferência recebida duas vezes | Trava de estado em `StockTransfer` | Transição de estado de `Dispatched` para `Received` é irreversível | **ADEQUADO** |
| **Estoque** | Venda realizada durante contagem de inventário | O inventário congela a data de corte | Ajuste de inventário considera movimentações posteriores ao snapshot | **ADEQUADO** |
| **Cadastros**| Cliente com CPF inválido ou com pontuação errada | `BrazilianDocumentValidator.cs` valida dígito | Rejeita na digitação e bloqueia persistência no banco | **ADEQUADO** |
| **Cadastros**| Cadastro simultâneo do mesmo cliente por dois operadores | Unique Index em `(TenantId, DocumentNumber)` | Segundo operador é alertado com link para a ficha existente | **ADEQUADO** |
| **Financeiro**| Baixa de parcela com valor superior ao saldo devedor | Validação no `ReceivablesService` | Bloqueia baixa com mensagem: "Valor excede o saldo da parcela" | **ADEQUADO** |
| **Sessão** | Operador deixa o sistema aberto e o token expira | Redireciona para `/login` ao falhar refresh | Preserva o formulário em preenchimento para não perder a venda | **A MELHORAR** |
| **UI** | Modal de cliente fechado sem salvar dados | Fecha sem aviso se clicar fora | Exibe confirmação: "Deseja descartar as alterações não salvas?" | **A MELHORAR** |
