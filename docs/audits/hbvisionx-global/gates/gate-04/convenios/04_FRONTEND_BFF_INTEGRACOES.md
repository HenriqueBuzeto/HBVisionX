# Frontend e Integração BFF — Convênios Comerciais (Gate Global 04-D)

## 1. Arquitetura do Frontend e BFF

### 1.1 Eliminação Definitiva do Mock
- A constante `MOCK_AGREEMENTS` e os dados simulados estáticos em `app/(app)/comercial/convenios/page.tsx` foram integralmente removidos.
- A página agora consome os dados reais fornecidos pelo backend via rotas BFF proxy Next.js.

### 1.2 Rotas BFF Desenvolvidas
1. `app/api/comercial/convenios/route.ts`:
   - Método: `GET`
   - Encaminha chamada para `/api/commercial/agreements/summary` utilizando `fetchBackendJson`.
   - Propaga headers de autenticação, cookie de sessão JWT e `x-tenant-id`.
2. `app/api/comercial/convenios/[id]/beneficiarios/route.ts`:
   - Método: `GET`
   - Encaminha chamada para `/api/customer-agreements/{id}/beneficiaries` com identificador de rota dinâmico.

### 1.3 Recursos da Interface Operacional (`/comercial/convenios`)
1. **Cards de KPIs Reais:**
   - **Convênios Vigentes:** Total de contratos ativos e não expirados no período.
   - **Beneficiários Vinculados:** Contagem real agregada de clientes cadastrados nos convênios.
   - **Total Descontos em Vendas:** Valor monetário real de descontos aplicados em vendas auditadas.
   - **Integração Pricing & Margem:** Status operacional da validação de piso de margem.
2. **Filtros e Busca em Tempo Real:**
   - Busca por nome, código ou descrição da entidade parceira.
   - Segmentação rápida por status: `Todos`, `Vigentes`, `Expirados` e `Inativos`.
3. **Diálogo de Inspeção de Beneficiários:**
   - Modal interativo acionado pelo clique na contagem de beneficiários, permitindo inspecionar clientes vinculados, CPF, número da carteirinha, vigência do benefício e indicador de titularidade primária.
4. **Governança de Navegação:**
   - Botões direcionais claros para o cadastro e edição de regras em `/cadastros/clientes/convenios`, preservando a responsabilidade de fonte da verdade de cadastros.

