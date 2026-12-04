# 04 — AUDITORIA DE ROTAS FRONTEND E UX

**Total de Páginas (`page.tsx`) Inventariadas:** 265  
**Total de Rotas BFF (`route.ts`):** 158  
**Framework:** Next.js 14 App Router

---

## 1. AGRUPAMENTO POR NÚCLEO FUNCIONAL

### 1.1. CADASTROS E MESTRES (`app/(app)/cadastros/`)
- `clientes/`: Listagem, detalhes, criação e histórico. Totalmente integrado com backend via `entityBackendMap.ts`.
- `produtos/`: Gestão de armações, lentes oftálmicas e acessórios com atributos ópticos técnicos.
- `fornecedores/` e `laboratorios/`: Telas funcionais com busca paginada e validação de CNPJ/CPF.

### 1.2. OPERAÇÃO DE BALCÃO E ATENDIMENTO
- `app/(app)/pdv/`: Frente de caixa com atalhos de teclado, integração com leitor de código de barras e seleção de cliente/médico.
- `app/(app)/caixa/`: Controle de turnos de operadores, sangrias e suprimentos.
- `app/comercial/os/`: Acompanhamento do ciclo de vida da Ordem de Serviço (Aguardando Laboratório, Em Produção, Pronto, Entregue).

### 1.3. GESTÃO DE ESTOQUE V3 (`app/(app)/estoque/`)
- Telas verificadas: `geral`, `por_filial`, `movimentacoes`, `ajustes`, `transferencias`, `reservas`, `inventario`, `condicional`, `consignacao`, `minimo`, `parados`, `giro`, `alertas` e `auditoria`.
- Todas cobertas com testes em Vitest (`test/*.test.tsx`) e capturas visuais em `docs/qa/screenshots/`.

### 1.4. CONTROL PLANE CEO SAAS (`app/admin-saas/`)
- `dashboard/`: Visão executiva de faturamento, MRR, churn e clientes ativos.
- `tenants/`: Gestão detalhada de empresas e filiais vinculadas.
- `finance/`: Faturas do SaaS com links de boleto/Pix emitidos via Asaas.
