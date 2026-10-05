# ERP ÓticaSaaS - Production Operational Audit (Rotina Real de Ótica)

## 1. Introdução e Escopo
Esta auditoria valida o alinhamento das rotinas do sistema **ÓticaSaaS** com a operação diária real de uma ótica física. O objetivo é garantir a integridade financeira, fiscal, operacional e de estoque do sistema quando submetido ao estresse do balcão de atendimento.

---

## 2. A Rotina Real Completa do Dia de Trabalho (Macro-Fluxo)

O sistema deve dar suporte à sequência lógica que ocorre diariamente nas lojas físicas:

```mermaid
graph TD
    A[1. Abertura do Caixa] --> B[2. Busca de Cliente e Dívidas]
    B --> C[3. Venda Fiscal PDV + Receita de Grau]
    C --> D[4. Sangria de Dinheiro]
    D --> E[5. Pagamento de Fornecedor via Caixa]
    E --> F[6. Fechamento de Caixa Cego]
    F --> G[7. Backup (Configurável)]
    G --> H[8. Entrada de Mercadoria via XML]
    H --> I[9. Ajuste e Contagem de Estoque]
```

### 2.1. Passo 1: Abertura do Caixa
*   O operador insere o saldo de abertura físico. O sistema registra a `CashSession` vinculada a: `TenantId`, `BranchId`, `UserId` e `TerminalId`.
*   *Idempotência*: Impede abertura dupla no mesmo terminal por clique duplo ou concorrência.

### 2.2. Passo 2: Busca de Cliente e Dívidas
*   O operador busca o cliente no balcão por Nome, CPF, WhatsApp ou ID interno.
*   A tela exibe a ficha completa: limite de crédito, total vencido/a vencer, receitas óticas anteriores e alertas de atraso.

### 2.3. Passo 3: Venda Fiscal (PDV) + Vinculação de Receita
*   Lançamento dos itens. Abertura dos parâmetros de montagem (DNP, eixo, adição) e médico (CRM).
*   Finalização com emissão da NFC-e (Contingência offline automatizada `tpEmis=9` caso o fisco estadual caia).
*   Impressão do cupom térmico e Ordem de Serviço (OS) de fabricação.

### 2.4. Passo 4: Sangria de Dinheiro (Gaveta)
*   Caso o caixa acumule muito dinheiro em espécie, é efetuada sangria de segurança.
*   Exige justificativa e validação de limite. Sangrias volumosas pedem autenticação do Gerente.

### 2.5. Passo 5: Pagamento de Fornecedor (Contas a Pagar)
*   Baixa de contas operacionais pequenas da loja (ex: lanche, material de limpeza) diretamente com o dinheiro do caixa da filial.
*   Reduz o saldo físico esperado na gaveta.

### 2.6. Passo 6: Fechamento Cego de Caixa
*   Fim do expediente. O operador declara o que contou de dinheiro físico de gaveta e meios eletrônicos separadamente.
*   O gerente valida e aprova qualquer divergência na conciliação.

### 2.7. Passo 7: Backup (Configurável e Opcional)
*   O backup não deve ser disparado de forma síncrona obrigatória em todo encerramento de caixa. Ele deve obedecer às diretrizes do Settings Hub:
    1.  *Por Horário*: Dump automático em horários de baixo uso (ex: 03:00 da manhã).
    2.  *Manual*: Botão de backup sob demanda no painel de administração.
    3.  *Agendado por Worker*: Processo isolado diário no servidor PostgreSQL.

### 2.8. Passo 8: Entrada de Mercadoria por XML
*   O gerente de estoque faz o upload da NFe emitida pelo fabricante da armação/lente. O sistema valida contra chave de acesso única para evitar importação dupla.

### 2.9. Passo 9: Ajuste e Contagem de Estoque
*   Inventário de controle para bater estoque lógico do sistema com o físico das gavetas. Todas as movimentações geram trilha histórica associada ao `UserId` do operador de estoque.

---

## 3. Diretrizes de Infraestrutura e UX
*   **Segurança SaaS**: Toda operação obrigatoriamente valida o escopo de `TenantId` e `BranchId` nas queries do banco de dados (Global Query Filters do Entity Framework).
*   **Ações Não-Destrutivas**: Nenhuma alteração financeira, fiscal ou de estoque pode apagar dados. Ajustes são feitos exclusivamente via estornos, lançamentos reverso e auditoria detalhada de histórico.
*   **UX Consistente**: Toda nova tela deve herdar a identidade visual e as classes CSS atualmente instaladas no projeto, permitindo operação ágil de balcão com suporte completo a atalhos de teclado.
