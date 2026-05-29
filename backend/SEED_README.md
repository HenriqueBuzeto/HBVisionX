# Script de Seed para Banco de Dados

Este script popula o banco de dados com dados de teste interconectados para simulações.

## Estrutura dos Dados

### Parte 1: Tenants, Branches, Users, Seller Profiles, Customers
- **3 Tenants**: Ótica Demo, Ótica Centro, Ótica Shopping
- **4 Branches**: São Paulo (matriz), Campinas, Rio de Janeiro, Belo Horizonte
- **5 Users**: Admins e vendedores
- **4 Seller Profiles**: Perfis de vendedor com comissões e metas
- **20+ Customers**: Clientes com diferentes risk scores e lifetime values

### Parte 2: Products e Inventory
- **20 Products**: Óculos de sol, óculos de grau, lentes de contato, acessórios
- **30 Inventory**: Estoque em diferentes filiais

### Parte 3: Sales, Sale Items, Sale Payments, Accounts Receivable, Inventory Movements
- **10 Sales**: Vendas com mix de pagamentos (cash, credit_card, debit_card, pix, installment)
- **10 Sale Items**: Itens das vendas
- **10 Sale Payments**: Pagamentos das vendas
- **11 Accounts Receivable**: Contas a receber para vendas no crediário (algumas pagas, atrasadas, pendentes)
- **10 Inventory Movements**: Movimentos de saída de estoque

### Parte 4: CRM Campaigns e Targets
- **6 Campaigns**: Reativação, Aniversariantes, Promoção, VIP, etc.
- **18 Targets**: Targets com diferentes status (sent, responded, converted)

## Como Executar

### Opção 1: Executar arquivo principal
```bash
psql -U seu_usuario -d sua_database -f seed_database.sql
```

### Opção 2: Executar parte por parte
```bash
psql -U seu_usuario -d sua_database -f seed_part1.sql
psql -U seu_usuario -d sua_database -f seed_part2.sql
psql -U seu_usuario -d sua_database -f seed_part3.sql
psql -U seu_usuario -d sua_database -f seed_part4.sql
```

## Antes de Executar

**IMPORTANTE**: Faça backup do banco antes de executar!

Se quiser limpar o banco antes de popular, descomente os TRUNCATE statements no início do arquivo `seed_database.sql`.

## Dados Interconectados

O script cria dados interconectados para simular cenários reais:

1. **Vendas no crediário → Contas a receber**: Vendas com pagamento `installment` geram contas a receber com parcelas
2. **Vendas → Movimentos de estoque**: Cada venda gera movimento de saída no estoque
3. **Clientes → Campanhas CRM**: Clientes são selecionados como targets de campanhas
4. **Mix de pagamentos**: Vendas com diferentes formas de pagamento para testar dashboard

## Cenários para Testar

### 1. Pós-Venda / Contas a Receber
- Ver clientes com parcelas pendentes
- Ver clientes com parcelas atrasadas
- Testar envio de lembretes de pagamento

### 2. CRM / Campanhas
- Ver campanhas ativas
- Ver targets por status (enviados, respondidos, convertidos)
- Criar nova campanha
- Enviar mensagens para targets

### 3. Dashboard de Pagamentos
- Ver mix de pagamentos (cash, credit_card, debit_card, pix, installment)
- Ver total por forma de pagamento

### 4. Estoque
- Ver estoque por filial
- Ver movimentos de estoque
- Ver produtos com estoque baixo

## Dados de Login

### Tenant 1 (Ótica Demo)
- Email: admin@oticademo.com.br
- Código interno: 001
- Vendedores: joao@oticademo.com.br (002), maria@oticademo.com.br (003)

### Tenant 2 (Ótica Centro)
- Email: admin@oticacentro.com.br
- Código interno: 004

### Tenant 3 (Ótica Shopping)
- Email: admin@oticashopping.com.br
- Código interno: 005

## Verificação

O script inclui queries de verificação ao final para confirmar que os dados foram inseridos corretamente:
- Contagem de registros por tabela
- Mix de pagamentos
- Status das contas a receber
- Status das campanhas CRM
- Clientes com vendas no crediário
