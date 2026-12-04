# Diagnóstico dos Riscos Críticos do Módulo de Vales-Presente (Gate 04.1)

## 1. Contexto e Motivação
Na auditoria sênior de fechamento do **Gate 04-E**, foi reconhecida a conexão da rota `/comercial/vale-presente` com o backend real em .NET 10 e banco de dados PostgreSQL, consolidando a matriz técnica de rotas comerciais sem mocks (Classe A = 169, Classe E = 0, Classe F = 34, Total = 203).

Contudo, por se tratar de um instrumento com valor financeiro direto e fungibilidade de caixa ("instrumento equivalente a dinheiro"), a auditoria sênior condicionou a homologação à resolução de 5 riscos críticos de integridade, concorrência e autorização.

---

## 2. Inventário dos Riscos Identificados e Ações Técnicas Implementadas

| Risco / Severidade | Diagnóstico Técnico Pré-04.1 | Impacto Sistêmico / Vulnerabilidade | Medida Corretiva Implementada (Gate 04.1) |
| :--- | :--- | :--- | :--- |
| **P0: Emissão Arbitrária de Saldo** | O comando `IssueGiftCardCommand` permitia emitir cartões sem especificar ou validar a origem do lastro financeiro. | Criação descontrolada de passivo financeiro na ótica (geração de crédito artificial sem contrapartida contábil). | Inclusão de `OriginType` obrigatório (`PAID_SALE`, `RETURN_CREDIT`, `PROMOTIONAL`, `MANUAL_BACKED`), com validação de justificativa formal em emissões promocionais e vínculo no ledger. |
| **P0: Reversão com Permissão Genérica** | O endpoint `POST /api/gift-cards/reverse` exigia permissão genérica de venda `sales.create`. | Um operador com permissão básica de venda poderia estornar resgates e inflar saldos de vales-presente. | Elevação da permissão para `sales.cancel` e restrição estrita às transações que de fato possuem `TransactionType == "REDEEM"` vinculadas à venda cancelada/devolvida. |
| **P0: Desconexão do Checkout PDV** | O endpoint `POST /sales/{id}/payments/set` chamado pelo frontend `/api/sales/[id]/payments/set` não existia no backend `SalesController.cs`. | Erro de definição de pagamentos ao finalizar no balcão e ausência de dedução real dos GiftCards nos pagamentos do PDV. | Implementação de `POST /sales/{id}/payments/set` e atualização de `POST /sales/{id}/payments` com suporte a `gift_card`, validação de saldo e execução atômica via `RedeemGiftCardCommand`. |
| **P0: Imutabilidade do Ledger e Cancelamento** | O relacionamento entre `GiftCard` e `GiftCardTransaction` dependia de convenção sem bloqueio estrito de deleção. | Risco de cascata acidental em transações financeiras em caso de manipulação de entidades pai. | Configuração explícita de EF Core com `OnDelete(DeleteBehavior.Restrict)`, garantindo que transações do razão contábil sejam append-only e nunca sofram cascata ou deleção. Cancelamento gera transação de razão `CANCEL` com saldo zerado. |
| **P0/P1: OCC Concurrency Token & Exposição de Código** | A propriedade `Version` em `GiftCard` era incrementada em memória, mas não estava anotada com `IsConcurrencyToken()` no EF Core. | Possibilidade de corrida concorrente de atualização no PostgreSQL sem lançar `DbUpdateConcurrencyException`. | Registro formal de `builder.Property(g => g.Version).IsConcurrencyToken();` em `GiftCardConfiguration.cs`, validação por teste de concorrência com duas sessões simultâneas e mascaramento nativo de códigos na API e na listagem. |

---

## 3. Conclusão do Diagnóstico
Com as alterações efetuadas no backend e persistência, o ciclo de vida dos Vales-Presente passa a operar com garantias bancárias e contábeis:
1. Nenhuma emissão ocorre sem tipagem e justificativa de lastro.
2. Nenhum resgate é feito sem verificação atômica de saldo e lock de concorrência otimista (OCC).
3. Nenhuma reversão ocorre sem autorização de cancelamento e correlação exata com resgates anteriores.
4. O PDV conecta-se diretamente ao razão de Gift Cards.

