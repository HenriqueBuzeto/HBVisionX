# 06 — MATRIZ MESTRE DE PRONTIDÃO DOS MÓDULOS

Esta matriz avalia os módulos funcionais sob a ótica da **operação real do cotidiano de uma ótica**, além da conformidade técnica de código:

| Módulo Funcional | Backend C# | Frontend Next.js | PostgreSQL | Permissões | Integração E2E | Status Operacional | Pendência para Homologação |
|---|:---:|:---:|:---:|:---:|:---:|:---:|---|
| **Cadastros (Clientes/Médicos)** | 100% | 95% | 100% | `registry.manage` | Chromium E2E (J01) | **BROWSER_VERIFIED** | Validação de CPF/CNPJ e prescrições ópticas estruturadas validadas em tela. |
| **Produtos (Armações/Lentes)** | 98% | 95% | 100% | `products.manage` | Chromium E2E (J02) | **BROWSER_VERIFIED** | Atributos ópticos modelados e catálogo verificado via navegador e Kardex. |
| **Orçamentos** | 100% | 95% | 100% | `quotes.manage` | Chromium E2E (J03/J04) | **BROWSER_VERIFIED** | Conversão atômica Quote $\rightarrow$ SalesOrder $\rightarrow$ Sale $\rightarrow$ PDV com lock pessimista PostgreSQL `FOR UPDATE` e idempotência testada. |
| **PDV & Caixa Balcão** | 95% | 92% | 100% | `pdv.operate` | Chromium E2E (J05/J06) | **BROWSER_VERIFIED** | Venda à vista e crediário com trava fail-closed (0.00 para não aprovados). |
| **Estoque & Kardex (V3)** | 98% | 95% | 100% | `stock.manage` | Chromium E2E (J02/J10) | **BROWSER_VERIFIED** | Movimentações, transferências e inventário multi-filial com travas de auditoria. |
| **Ordens de Serviço (OS)** | 100% | 95% | 100% | `os.manage` | Chromium E2E (J08/J09) | **BROWSER_VERIFIED** | Integração Venda ➔ OS atômica e Reconciliação canônica OS ➔ Laboratório ➔ Refação ➔ Kardex Enterprise V3 com baixas de material próprio (`REMAKE_OUT`), substituição de armação preservando snapshots. |
| **Financeiro da Loja** | 100% | 92% | 100% | `financial.view` | Chromium E2E (J07) | **BROWSER_VERIFIED** | Núcleo transacional de baixas, amortizações, estornos, anti-overbooking entre filiais (`FOR UPDATE`), criação concorrente com `ON CONFLICT DO NOTHING`, eliminação de dupla exposição reserva $\rightarrow$ recebível e limite fail-closed. |
| **CRM & Pós-Venda** | 85% | 80% | 100% | `crm.view` | Parcial | **PARTIAL** | Segmentação e histórico operacionais; mensagens automáticas simuladas. |
| **Control Plane CEO (SaaS)** | 95% | 88% | 100% | `saas.admin` | Chromium E2E (J12) | **BROWSER_VERIFIED** | Ficha 360°, Descontos e Cupons reais; rota `/transfer` é protótipo isolado. |
| **SaaS Billing & Asaas** | 98% | 90% | 100% | `billing.manage` | Validado | **READY_VERIFIED** | Cobrança recorrente, webhooks idempotentes e Modo Confiança. |
