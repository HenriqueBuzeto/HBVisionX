# Ledger Contábil, Concorrência Otimista (OCC) e Idempotência (Gate 04.1)

## 1. Imutabilidade do Razão Transacional (`gift_card_transactions`)

O módulo de vales-presente foi modelado com a arquitetura de **razão transacional contábil (ledger)**:
- Nenhuma alteração de saldo é realizada sem uma linha correspondente em `GiftCardTransaction`.
- Tipos de transação canônicos:
  - `ISSUE`: Valor positivo, abertura do saldo.
  - `REDEEM`: Valor negativo, abatimento por compra.
  - `REVERSAL`: Valor positivo, devolução de saldo por estorno de venda.
  - `CANCEL`: Valor negativo igual ao saldo remanescente, zeramento definitivo por cancelamento.
  - `EXPIRATION`: Expiração de validade.

### Configuração de Integridade no EF Core
Em `GiftCardConfiguration.cs` e `GiftCardTransactionConfiguration.cs`:
```csharp
builder.HasMany(g => g.Transactions)
       .WithOne(t => t.GiftCard)
       .HasForeignKey(t => t.GiftCardId)
       .OnDelete(DeleteBehavior.Restrict);
```
O uso de `DeleteBehavior.Restrict` garante que tentativas de exclusão da entidade principal `GiftCard` sejam bloqueadas pelo banco de dados enquanto houver histórico transacional, garantindo auditabilidade perene.

---

## 2. Concorrência Otimista (OCC) no PostgreSQL

Para prevenir corridas de resgate (exemplo: dois operadores em lojas diferentes resgatando simultaneamente o mesmo vale-presente antes que a transação finalize):

1. **Token de Concorrência Formal:**
   - A coluna `version` em `GiftCard` foi registrada explicitamente como token de concorrência:
     ```csharp
     builder.Property(g => g.Version).IsConcurrencyToken();
     ```
2. **Mecanismo de Verificação:**
   - Toda mutação (`Redeem`, `Reverse`, `Cancel`) incrementa `Version++`.
   - O EF Core gera no SQL emitido para o PostgreSQL:
     ```sql
     UPDATE gift_cards 
     SET available_balance = @p0, version = @p1, ...
     WHERE id = @p2 AND version = @p3;
     ```
   - Se duas requisições concorrentes tentarem atualizar a mesma versão, a segunda encontra 0 linhas afetadas e o EF Core lança `DbUpdateConcurrencyException`.
   - O handler captura `DbUpdateConcurrencyException` e converte em `ValidationException` amigável para o cliente: `"Ocorreu um conflito no resgate do Vale-presente. Saldo possivelmente foi consumido simultaneamente."`

---

## 3. Idempotência em Todas as Mutações

Todas as operações de alteração de saldo exigem o cabeçalho `Idempotency-Key` obrigatório:
- Em `POST /api/gift-cards/issue`, `POST /api/gift-cards/redeem`, `POST /api/gift-cards/reverse` e `POST /api/gift-cards/{id}/cancel`.
- A tabela `gift_card_transactions` possui índice exclusivo em `(tenant_id, idempotency_key)`.
- Se a requisição for reenviada (por falha de rede ou timeout do cliente), o handler detecta a transação preexistente e retorna o resultado sem duplicar débitos ou créditos.

