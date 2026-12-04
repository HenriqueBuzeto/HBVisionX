# HBVX — ROTEIRO DE ACEITE EXPLORATÓRIO PARA A DIRETORIA TÉCNICA
## Fase 09-D.1 — Homologação Operacional Enterprise com Duas Óticas Sintéticas
**Data de Emissão:** 04/11/2026  
**Ambiente Exclusivo:** `hbvx_gate09_e2e` (PostgreSQL local, porta 5432)  
**Banco `otica_dev`:** PRESERVADO E INTACTO (325 tabelas públicas preservadas)  
**Status Oficial:** HOMOLOGADO EM CHROMIUM (14/14 PASS) / AUDITORIA DE PROFUNDIDADE E2E CONCLUÍDA  
**Classificação Comercial:** NO-GO PARA OPERAÇÃO COM CLIENTES REAIS  

---

## 1. Instruções Gerais para a Diretoria Técnica

Este roteiro permite que a Diretoria Técnica ou o Time de Qualidade execute manualmente a conferência exploratória ou auditada das **12 Jornadas Operacionais Canônicas** (J01 a J12) no navegador, sincronizadas 1:1 com os testes automatizados Playwright (`e2e/jornadas/j01_...` a `j12_...`).

> [!IMPORTANT]
> **Segurança de Segredos e Credenciais:**
> Nenhuma chave privada ou segredo criptográfico JWT deve ser versionada em arquivos de texto plano. Utilize variáveis de ambiente ou o arquivo isolado `appsettings.Gate09E2E.json`.

### 1.1 Pré-requisitos de Inicialização Local
Para iniciar o sistema apontando estritamente para o ambiente de homologação isolado (`hbvx_gate09_e2e`), utilize os seguintes comandos em terminais separados:

**Terminal 1 — Backend ASP.NET Core (Modo Gate09E2E):**
```powershell
cd "c:\Users\HB Studio Dev\Documents\otica system\backend\src\OticaSaas.Api"
$env:ASPNETCORE_ENVIRONMENT="Gate09E2E"
# Carrega automaticamente a chave isolada de appsettings.Gate09E2E.json
dotnet run --no-launch-profile
```
*(O backend subirá em `http://localhost:5000`. O `DatabaseEnvironmentPreflight` garante fail-closed imediato se a conexão apontar acidentalmente para `otica_dev` ou base desconhecida).*

**Terminal 2 — Frontend Next.js:**
```powershell
cd "c:\Users\HB Studio Dev\Documents\otica system"
$env:NEXT_PUBLIC_API_URL="http://localhost:5000"
npm run dev -- -p 3000
```
*(O frontend estará acessível em `http://localhost:3000`).*

---

## 2. Matriz de Credenciais das Duas Óticas Sintéticas

| Ótica (Tenant) | Papel / Função | E-mail de Acesso | Senha Padrão | Escopo de Acesso |
| :--- | :--- | :--- | :--- | :--- |
| **Ótica Visão Total (Tenant A)** | Administrador Geral | `admin.visao@test.example` | `Gate09Admin@2026` | Acesso pleno ao Tenant A |
| **Ótica Visão Total (Tenant A)** | Vendedora de Balcão | `vendedora.visao@test.example` | `Gate09Admin@2026` | Vendas, OS, PDV, Clientes |
| **Ótica Visão Total (Tenant A)** | Técnico de Laboratório | `lab.visao@test.example` | `Gate09Admin@2026` | Kanban de Montagem, Surfaçagem |
| **Ótica Visão Total (Tenant A)** | Operador Restrito | `restrito.visao@test.example` | `Gate09Admin@2026` | Sem permissões financeiras (RBAC restrito) |
| **Ótica Bela Vista (Tenant B)** | Administrador Geral | `admin.belavista@test.example` | `Gate09Admin@2026` | Acesso pleno ao Tenant B |
| **SaaS Platform** | Super Admin | `superadmin@platform.example` | `Gate09Admin@2026` | Gestão de Tenants, Subscrições e Faturamento |

---

## 3. Roteiro Passo a Passo das 12 Jornadas Operacionais Canônicas (J01 a J12)

### J01 — Cadastro de Cliente e Associação de Prescrição Médica
* **Arquivo Automatizado:** `e2e/jornadas/j01_clientes_prescricoes.spec.ts`
* **Objetivo:** Criar cliente com CPF/Nome exclusivos, persistir no banco e associar receita óptica com CRM/Médico válido.
* **Usuário:** `admin.visao@test.example`
* **Passos no Navegador:**
  1. Acessar `http://localhost:3000/login` e efetuar login.
  2. Ir para **Clientes** (`/clientes`) -> Clicar em **Novo Cliente**.
  3. Preencher dados: Nome completo, CPF válido não repetido, Telefone e E-mail.
  4. Salvar cliente. Em seguida, na aba **Prescrições**, adicionar dados da receita (Médico, Esférico, Cilíndrico, Eixo, DNP).
* **Critério de Sucesso no Banco (`hbvx_gate09_e2e`):**
  - Registro inserido em `customers` com o CPF correspondente e `tenant_id` do Tenant A.
  - Registro inserido em `prescriptions` com `doctor_id` e dioptrias válidas.

---

### J02 — Catálogo de Produtos e Kardex de Movimentação de Estoque
* **Arquivo Automatizado:** `e2e/jornadas/j02_produtos_kardex.spec.ts`
* **Objetivo:** Registrar entrada física de armação em estoque, computar saldo antes/depois e gravar movimentação `PURCHASE_ENTRY` no Kardex.
* **Usuário:** `admin.visao@test.example`
* **Passos no Navegador:**
  1. Navegar até **Estoque & Produtos** (`/produtos`).
  2. Selecionar `Armação Ray-Ban Aviator` e acionar **Lançar Entrada de Estoque**.
  3. Lançar quantidade (ex.: 5 unidades), documento fiscal e lote de entrada.
  4. Salvar e abrir a aba de **Histórico / Kardex**.
* **Critério de Sucesso no Banco (`hbvx_gate09_e2e`):**
  - Registro em `stock_movements` com `movement_type = 'PURCHASE_ENTRY'`, `physical_delta > 0`, `physical_before` e `physical_after` consistentes.
  - `stock_balances.physical_quantity` atualizado exatamente com o somatório físico.

---

### J03 — Orçamentos Ópticos e Cálculo de Margens com Múltiplos Itens
* **Arquivo Automatizado:** `e2e/jornadas/j03_orcamentos_opticos.spec.ts`
* **Objetivo:** Montar orçamento complexo com Armação + Par de Lentes, validar cálculo de descontos, snapshots de preço e integridade referencial.
* **Usuário:** `vendedora.visao@test.example`
* **Passos no Navegador:**
  1. Ir para **Orçamentos** (`/orcamentos`) -> Clicar em **Novo Orçamento**.
  2. Selecionar o cliente `Marcos Vinicius de Souza`.
  3. Adicionar Item 1: `Armação Ray-Ban Aviator` (R$ 550,00).
  4. Adicionar Item 2: `Lente Essilor Crizal 1.67` (R$ 800,00).
  5. Aplicar desconto promocional de R$ 50,00.
  6. Salvar orçamento.
* **Critério de Sucesso no Banco (`hbvx_gate09_e2e`):**
  - Linha gerada em `quotes` com `total_amount = 1300.00`, `subtotal_amount = 1350.00` e `discount_amount = 50.00`.
  - Duas linhas inseridas em `quote_items` vinculadas ao `quote_id`.

---

### J04 — Conversão de Orçamento em Pedido e Venda com Idempotência
* **Arquivo Automatizado:** `e2e/jornadas/j04_conversao_pedido_venda.spec.ts`
* **Objetivo:** Converter Orçamento -> Pedido de Venda (`sales_orders`) -> Venda Faturada (`sales`), comprovando os 3 IDs distintos vinculados e bloqueando conversão duplicada por índice único de idempotência.
* **Usuário:** `vendedora.visao@test.example`
* **Passos no Navegador:**
  1. Localizar o orçamento aprovado em `/orcamentos`.
  2. Clicar no botão de ação **Converter em Pedido de Venda**.
  3. Confirmar a geração do pedido.
  4. Tentar submeter novamente a mesma conversão para testar tolerância e bloqueio a duplicidade.
* **Critério de Sucesso no Banco (`hbvx_gate09_e2e`):**
  - Inserção de `sales_orders` referenciando `quote_id` e gerando `order_number`.
  - Inserção de `sales` referenciando `sales_order_id`.
  - Índice único `ix_sales_orders_idempotency_key` ou regra de lock impede duplicação concorrente.

---

### J05 — Frente de Caixa (PDV), Liquidação à Vista e Baixa no Kardex
* **Arquivo Automatizado:** `e2e/jornadas/j05_pdv_caixa_avista.spec.ts`
* **Objetivo:** Abrir/verificar turno de caixa, registrar pagamento à vista em dinheiro, criar sessão de caixa, movimento em `cash_movements` e baixa `SALE_OUT` no estoque.
* **Usuário:** `vendedora.visao@test.example`
* **Passos no Navegador:**
  1. Acessar o **PDV** (`/vendas` ou `/pdv`).
  2. Selecionar produto pronta-entrega (ex.: Estojo ou Óculos de Sol).
  3. Escolher forma de pagamento: **Dinheiro**.
  4. Informar valor recebido e troco.
  5. Finalizar venda.
* **Critério de Sucesso no Banco (`hbvx_gate09_e2e`):**
  - Registro em `cash_sessions` ativo.
  - Registro em `cash_movements` com `movement_type = 'IN'` e `amount = total_da_venda`.
  - Registro em `stock_movements` com `movement_type = 'SALE_OUT'`, debitando as unidades vendidas.

---

### J06 — Análise de Crédito, Limite no Crediário Próprio e Reserva
* **Arquivo Automatizado:** `e2e/jornadas/j06_pdv_crediario_limite.spec.ts`
* **Objetivo:** Validar bloqueio determinístico para cliente com limite R$ 0,00 e autorização com gravação de reserva em `customer_credit_reservations` para cliente com limite disponível.
* **Usuário:** `vendedora.visao@test.example`
* **Passos no Navegador:**
  1. No PDV, selecionar cliente sem crédito (`Fernanda Lima`, limite 0,00) e tentar fechar venda a prazo no carnê/crediário.
  2. Verificar aviso em tela de **Crédito Negado**.
  3. Alterar para cliente com limite aprovado (`Marcos Vinicius`, limite 3.000,00) e aprovar parcela de R$ 350,00.
* **Critério de Sucesso no Banco (`hbvx_gate09_e2e`):**
  - Cliente com limite insuficiente tem a operação negada com exception ou status de rejeição.
  - Cliente aprovado gera linha em `customer_credit_reservations` com `status = 'COMMITTED'` vinculada ao `sale_id`.

---

### J07 — Gestão de Contas a Receber, Amortização Parcial e Estorno
* **Arquivo Automatizado:** `e2e/jornadas/j07_contas_receber_baixa.spec.ts`
* **Objetivo:** Criar título de R$ 600,00, efetuar amortização parcial de R$ 200,00 em `receivable_payment_allocations`, recalcular saldo devedor e realizar estorno auditado em `receivable_payment_reversals`.
* **Usuário:** `admin.visao@test.example`
* **Passos no Navegador:**
  1. Ir em **Financeiro -> Contas a Receber** (`/financeiro/contas-receber`).
  2. Localizar o título em aberto no valor de R$ 600,00.
  3. Clicar em **Baixar Parcial**, informando valor de R$ 200,00 em dinheiro/PIX.
  4. Observar a atualização do saldo devedor para R$ 400,00 com status `PARTIALLY_PAID`.
  5. Acionar a opção de estorno justificado do pagamento recente.
* **Critério de Sucesso no Banco (`hbvx_gate09_e2e`):**
  - Linha gravada em `receivable_payment_allocations` com `allocated_amount = 200.00`.
  - Linha gravada em `receivable_payment_reversals` com justificativa e recomposição do saldo devedor para R$ 600,00.

---

### J08 — Ordem de Serviço Óptica (OS) e Máquina de Estados do Laboratório
* **Arquivo Automatizado:** `e2e/jornadas/j08_ordem_servico_laboratorio.spec.ts`
* **Objetivo:** Criar OS óptica detalhada e executar o ciclo de transição de status: `DRAFT` -> `READY_FOR_LAB` -> `IN_LAB` -> `COMPLETED`, auditando a trilha em `service_order_event_logs`.
* **Usuário:** `lab.visao@test.example`
* **Passos no Navegador:**
  1. Acessar o módulo de **Laboratório / Kanban** (`/laboratorio` ou `/os`).
  2. Visualizar a OS gerada na coluna de entrada.
  3. Mover o cartão para a coluna **Em Produção / Montagem**.
  4. Registrar início dos processos de corte e bisote.
  5. Mover para a coluna **Concluído / Controle de Qualidade Aprovado**.
* **Critério de Sucesso no Banco (`hbvx_gate09_e2e`):**
  - Tabela `service_orders` com `status = 'COMPLETED'`.
  - Mínimo de 4 registros em `service_order_event_logs` documentando a transição de cada etapa com timestamp e usuário executor.

---

### J09 — Reprovação, Refação no Laboratório e Registro de Perda no Kardex
* **Arquivo Automatizado:** `e2e/jornadas/j09_refacao_kardex_integridade.spec.ts`
* **Objetivo:** Registrar incidente de refação com motivo técnico (`FRAME_BREAKAGE` ou `LENS_CHIPPED`), atribuir responsabilidade e dar baixa automática de descarte no Kardex via `REMAKE_OUT`.
* **Usuário:** `lab.visao@test.example`
* **Passos no Navegador:**
  1. No módulo de Laboratório, abrir os detalhes de uma OS em montagem.
  2. Clicar em **Registrar Refação / Avaria**.
  3. Selecionar o motivo: `Quebra de Armação no Ajuste` e responsabilidade: `Laboratório Próprio`.
  4. Solicitar peça de reposição.
* **Critério de Sucesso no Banco (`hbvx_gate09_e2e`):**
  - Registro inserido em `service_order_remakes` com detalhes do incidente.
  - Registro correspondente em `stock_movements` com `movement_type = 'REMAKE_OUT'`, abatendo o item danificado do inventário.

---

### J10 — Transferência entre Filiais e Segregação de Inventário
* **Arquivo Automatizado:** `e2e/jornadas/j10_transferencia_filiais_inventario.spec.ts`
* **Objetivo:** Transferir produtos entre filiais distintas do mesmo tenant (Matriz -> Shopping), gerando movimentações físicas `TRANSFER_OUT` e `TRANSFER_IN` no Kardex.
* **Usuário:** `admin.belavista@test.example` (Tenant B)
* **Passos no Navegador:**
  1. Acessar **Estoque -> Transferência entre Depósitos** (`/produtos/transferencias`).
  2. Origem: Depósito Matriz (Filial 1). Destino: Loja Shopping (Filial 2).
  3. Produto: `Armação Prada Cinema`. Quantidade: 2 unidades.
  4. Confirmar envio e recebimento físico.
* **Critério de Sucesso no Banco (`hbvx_gate09_e2e`):**
  - `stock_movements` contém 1 linha de `TRANSFER_OUT` debitando o depósito de origem.
  - `stock_movements` contém 1 linha de `TRANSFER_IN` creditando o depósito de destino.
  - Os saldos em `stock_balances` refletem exatamente a nova distribuição física.

---

### J11 — Segurança em Profundidade: RBAC e Blindagem Multi-Tenant
* **Arquivo Automatizado:** `e2e/jornadas/j11_seguranca_rbac_isolamento.spec.ts`
* **Objetivo:** Validar que requisições anônimas são rejeitadas, usuários restritos não acessam rotas confidenciais e usuários do Tenant B recebem `404 Not Found` ao tentar acessar dados do Tenant A.
* **Usuários:** `restrito.visao@test.example` (Tenant A) e `admin.belavista@test.example` (Tenant B)
* **Passos no Navegador:**
  1. Efetuar login com o operador restrito e tentar navegar para `/financeiro/contas-receber`.
  2. Constatar mensagem de acesso negado e tabela de faturamento bloqueada.
  3. Em outra janela com o usuário do Tenant B, forçar na URL o ID de um cliente exclusivo do Tenant A (`a0000000-aaaa-4444-8888-000000000001`).
* **Critério de Sucesso no Banco e API:**
  - Endpoint financeiro recusa acesso anônimo/restrito.
  - Consulta multi-tenant cruzada retorna `HTTP 404 Not Found` com isolamento absoluto no schema.

---

### J12 — SaaS Control Plane, Ciclo de Vida do Tenant e Planos
* **Arquivo Automatizado:** `e2e/jornadas/j12_saas_control_plane.spec.ts`
* **Objetivo:** Acessar a retaguarda de governança da plataforma SaaS, consultar métricas de clientes corporativos e atualizar contratos/assinaturas em `subscriptions`.
* **Usuário:** `superadmin@platform.example`
* **Passos no Navegador:**
  1. Efetuar login com as credenciais corporativas do SaaS Control Plane.
  2. Acessar a visão global de instâncias ativas (`/admin/tenants`).
  3. Localizar o Tenant B (`Ótica Bela Vista`) e realizar upgrade de plano para `ENTERPRISE_PREMIUM`.
* **Critério de Sucesso no Banco (`hbvx_gate09_e2e`):**
  - Linha em `tenants` atualizada.
  - Linha em `subscriptions` gravada com `tier = 'ENTERPRISE_PREMIUM'`, data de vigência e status `ACTIVE`.

---

## 4. Testes Exploratórios Manuais Complementares (M01 a M03)

Para cenários estritamente visuais ou de tolerância a eventos de hardware/rede, utilize os roteiros exploratórios abaixo:

### M01 — Responsividade de Tela e Abertura em Dispositivos Móveis
* **Objetivo:** Conferir adaptação dos menus colapsáveis e visualização de tabelas em viewport móvel (375x812).
* **Passo:** No DevTools do navegador (F12), ativar emulação mobile e navegar no catálogo de produtos e PDV.

### M02 — Resiliência de Conexão e Tolerância a Refresh (F5)
* **Objetivo:** Conferir manutenção do token de sessão JWT em `localStorage` e integridade do carrinho em tela durante refresh de página.
* **Passo:** No PDV com itens adicionados, pressionar F5 e atestar que a sessão não faz logoff automático indesejado.

### M03 — Impressão de Cupom Não Fiscal / Ficha de Laboratório
* **Objetivo:** Acionar a caixa de diálogo de impressão nativa (`window.print`) em uma OS aprovada para conferir CSS de impressão e layout sem corte de texto.

---

## 5. Checklist de Aceite e Assinatura da Diretoria Técnica

| Item de Verificação | Responsável | Status Avaliado | Parecer da Diretoria |
| :--- | :--- | :--- | :--- |
| **Preservação de `otica_dev`** | DBA / Arquiteto | PRESERVADO (325 tabelas públicas) | [ ] APROVADO [ ] RESSALVA |
| **Banco `hbvx_gate09_e2e`** | DevOps | ISOLADO (100% Funcional) | [ ] APROVADO [ ] RESSALVA |
| **Segurança dos Segredos** | Arquiteto Sênior | SANEADO (Zero credenciais expostas) | [ ] APROVADO [ ] RESSALVA |
| **Playwright J01 a J12 (14/14 PASS)** | QA Engineer | APROVADO COM MUTAÇÕES REAIS | [ ] APROVADO [ ] RESSALVA |
| **Conferência das 12 Jornadas** | Diretoria Técnica | AUDITADO E ALINHADO 1:1 | [ ] APROVADO [ ] RESSALVA |

> **Declaração Formal de Encerramento do Gate 09-D.1:**  
> A aprovação deste roteiro atesta que as 12 jornadas foram auditadas e comprovaram mutações reais no PostgreSQL isolado e no Chromium real. A transição para qualquer ambiente de produção ou piloto com usuários reais segue mantida com a diretriz comercial: **NO-GO PARA OPERAÇÃO COM CLIENTES REAIS** até homologação formal pela diretoria executiva.
