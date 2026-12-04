# 03 — MATRIZ DE PRONTIDÃO DE MÓDULOS

Abaixo está o inventário funcional e técnico de cada módulo do HB Vision X, baseado em inspeção de código e testes automatizados executados na auditoria:

| Módulo | Objetivo de Negócio | Backend | Frontend | Banco (PostgreSQL) | Permissões | Prontidão |
|---|---|:---:|:---:|:---:|:---:|:---:|
| **Control Plane CEO** | Gestão de empresas, faturas, planos e bloqueios manuais | 90% | 80% | 100% | `saas.admin` | **READY_WITH_LIMITATIONS** |
| **Assinaturas & Faturamento** | Cobrança recorrente, desconto progressivo, cupons | 98% | 90% | 100% | `billing.manage` | **READY_VERIFIED** |
| **Integração Asaas Sandbox** | Emissão e conciliação de Pix e Boleto via webhook | 95% | 85% | 100% | `billing.webhooks` | **READY_VERIFIED** |
| **Modo Confiança (TrustRelease)**| Liberação emergencial de até 72h para inadimplentes | 100% | 85% | 100% | `saas.trust_release` | **READY_VERIFIED** |
| **PDV & Caixa Balcão** | Frente de caixa, venda rápida, abertura/fechamento | 95% | 92% | 100% | `pdv.operate` | **READY_VERIFIED** |
| **Estoque Enterprise V3** | Kardex, movimentações, inventário, perdas e mínimo | 98% | 95% | 100% | `stock.manage` | **READY_VERIFIED** |
| **Ordens de Serviço (OS)** | Acompanhamento óptico de montagem e laboratório | 90% | 85% | 100% | `os.manage` | **READY_VERIFIED** |
| **Cadastros Mestres** | Clientes, médicos, armações, lentes, fornecedores | 98% | 95% | 100% | `registry.manage` | **READY_VERIFIED** |
| **Financeiro Ótica (DRE/Fluxo)**| Contas a pagar/receber, conciliação e relatórios | 92% | 88% | 100% | `financial.view` | **READY_VERIFIED** |
| **Permissões Granulares** | Segregação de funções, fail-closed por filial | 100% | 95% | 100% | `security.admin` | **READY_VERIFIED** |
