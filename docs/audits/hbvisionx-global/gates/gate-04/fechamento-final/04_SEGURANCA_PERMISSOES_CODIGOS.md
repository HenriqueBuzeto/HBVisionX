# Segurança, Permissões e Proteção de Códigos de Gift Cards (Gate 04.1)

## 1. Matriz de Autorização Reforçada

Para eliminar brechas de autorização em operações de crédito e saldo, as permissões canônicas foram revisadas e endurecidas em `GiftCardsApi.cs`:

| Rota / Endpoint | Ação | Permissão Canônica Anterior | Permissão Canônica Atual (Gate 04.1) | Justificativa de Segurança |
| :--- | :--- | :--- | :--- | :--- |
| `GET /api/gift-cards/summary` | Visualizar listagem e KPIs | `sales.view` | `sales.view` | Acesso somente-leitura restrito ao tenant/filial. |
| `GET /api/gift-cards/{id}` | Visualizar detalhes e extrato | `sales.view` | `sales.view` | Consulta auditada de movimentações. |
| `GET /api/gift-cards/balance` | Consulta rápida no PDV | `sales.view` | `sales.view` | Validação de saldo pelo operador de caixa. |
| `POST /api/gift-cards/issue` | Emissão de novo vale | `sales.create` | `sales.create` | Emissão vinculada a venda ou devolução. |
| `POST /api/gift-cards/redeem` | Resgate de saldo | `sales.create` | `sales.create` | Operação no momento da venda. |
| `POST /api/gift-cards/reverse` | **Estorno/Devolução de Resgate** | `sales.create` *(vulnerável)* | **`sales.cancel`** *(endurecido)* | Estorno devolve saldo ao cartão; deve ser restrito a quem tem autoridade para cancelar vendas. |
| `POST /api/gift-cards/{id}/cancel` | **Cancelamento Definitivo** | `sales.cancel` | `sales.cancel` | Zera o saldo e inutiliza o instrumento. |

---

## 2. Proteção e Mascaramento dos Códigos dos Vales

Por se tratarem de instrumentos ao portador comparáveis a vouchers e senhas financeiras, o código do cartão não deve ser livremente exposto em listas abertas a operadores comuns:

1. **Propriedade Computada `MaskedCode`:**
   - Na entidade `GiftCard.cs`, `MaskedCode` mascara todos os caracteres exceto os 4 últimos dígitos (ex: `********9218`).
   - A listagem geral `GiftCardListItemDto` trafega prioritariamente `MaskedCode` para exibição na grade operacional.
2. **Geração Criptográfica dos Códigos:**
   - A geração em `IssueGiftCardCommandHandler` utiliza `RandomNumberGenerator.Create()` (gerador de números pseudoaleatórios criptograficamente seguro do .NET), com alfabeto alfanumérico não-ambíguo (removidos `0, O, 1, I` para evitar erros de leitura humana) e 12 caracteres de entropia, tornando ataques de enumeração computacionalmente inviáveis.
3. **Escopo Filial vs Rede:**
   - O campo `RedeemScope` permite restringir o uso do vale apenas à filial emissora (`BRANCH`) ou liberar para qualquer loja do grupo ótico (`TENANT`).

