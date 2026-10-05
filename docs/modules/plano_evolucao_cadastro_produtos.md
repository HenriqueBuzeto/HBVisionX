# Diagnóstico e Plano de Implementação — Evolução Enterprise do Cadastro de Produtos (Detalhes)

## 1. Visão Geral e Escopo
- **Módulo Alvo**: `Cadastro > Produtos > Detalhes` (`/cadastros/produtos/[id]`) e fluxos de edição/criação correspondentes.
- **Não afetado (Intocado)**: Listagem de Produtos (`/cadastros/produtos/page.tsx`), que já se encontra validada e homologada.
- **Objetivo**: Elevar o nível funcional, técnico e estético do Detalhe de Produtos para o padrão Enterprise (ERP Ótico Especializado), integrando regras ópticas reais (medidas A, B, DBL, ED, Haste, tratamentos de lentes), múltiplos códigos de barras (GTIN/EAN com validação GS1 e preservação de zeros à esquerda), segregação fiscal profissional, histórico/Kardex do Estoque V2 e fornecedores vinculados, sem violar a arquitetura multi-tenant, OCC e o catálogo de permissões canonical.

---

## 2. Matriz de GAP (Diagnóstico Completo)

| Domínio / Recurso | Status Atual no Repositório | GAP / O que falta implementar |
| :--- | :--- | :--- |
| **Listagem de Produtos** | ✅ Existente e Aprovada | Nenhuma alteração necessária. |
| **Entidade `Product` Base** | ✅ Existente no Backend (`Product.cs`) | `Attributes` (jsonb) e `TaxProfile` funcionais; falta padronizar o payload de detalhes. |
| **Códigos de Barras / GTIN** | ✅ Entidade `ProductBarcode.cs` presente | Validar regra GS1 check-digit e garantir tipo `string` com zeros à esquerda nas APIs e UI. |
| **Dados Ópticos (Armações)** | ⚠️ Parcial (`Frame.cs` tem `Bridge`, `Temple`, `EyeSize`) | Faltam `MeasureB` (Aro B) e `Ed` (Diagonal Maior) para 100% de paridade com as medições de OS (`ServiceOrderFrame.cs`). |
| **Dados Ópticos (Lentes)** | ⚠️ Parcial (`Lens.cs` presente) | Expor campos completos de tratamentos, fotossensível, índice de refração e garantias no DTO e na UI. |
| **Estoque & Kardex** | ⚠️ UI simula movimentações em memória | Conectar diretamente ao módulo Estoque V2 (`/api/stock`), exibindo saldos multi-filiais reais e histórico do Ledger. |
| **Perfil Fiscal** | ⚠️ Parcial (`ProductFiscalProfile.cs`) | Adicionar CEST, Origem da Mercadoria (0..8) e segregação visual clara entre enquadramento fixo e regras operacionais. |
| **Fornecedores & Laboratórios** | ✅ Entidades `Supplier` e `Laboratory` no Backend | Falta exibir na tela de Detalhes o vínculo com fornecedor padrão, histórico de custos e laboratórios parceiros. |
| **UI / UX Detalhes** | ⚠️ Monolítico e básico | Criar layout rico em abas especializadas (Geral, Dados Ópticos com ilustração interativa do Aro/Ponte/Haste, Estoque V2, Fiscal, Preços & Fornecedores, Histórico). |

---

## 3. Arquitetura e Estrutura Técnica da Solução

### 3.1 Backend (.NET 9 / EF Core)
1. **Evolução de Entidade `Frame.cs`**:
   - Adicionar propriedades `MeasureB` (altura vertical mm) e `Ed` (diagonal efetiva mm).
2. **Evolução de `ProductFiscalProfile.cs`**:
   - Incluir `Cest`, `OrigemMercadoria` e `CstCsosnPadrao`.
3. **Novo DTO Enriquecido (`ProductDetailDto.cs`)**:
   - Retornar objeto completo unificado: Produto + Categoria/Marca/Coleção + Frame/Lens + Barcodes + Perfil Fiscal + Saldos de Estoque por Loja + Fornecedores vinculados.
4. **Atualização em `CatalogController.cs`**:
   - Endpoint `GET /api/catalog/products/{id}/detail` com projeção otimizada e validação de tenant isolado.

### 3.2 Frontend (Next.js 15 / React / Tailwind / Lucide Icons)
1. **Proxy Next.js API Routes** (`/app/api/cadastros/produtos/[id]/route.ts`):
   - Mapear com precisão o novo payload enterprise sem perda de campos ópticos/fiscais.
2. **Componente Visual Técnico de Armação (`FrameTechnicalSchematic.tsx`)**:
   - Ilustração vetorial SVG interativa com cotas das medidas ópticas (Aro A, Aro B, Ponte DBL, Haste, Diagonal ED).
3. **Página de Detalhes (`/cadastros/produtos/[id]/page.tsx`)**:
   - **Header Executivo**: SKU, Nome, Marca, Categoria, Badges de Status, Preço de Venda, Margem/Markup calculado e Ações Rápidas com controle de permissão (`products.edit`, `stock.adjustment.create`, etc.).
   - **Aba 1: Visão Geral & Dados Básicos**: Informações cadastrais, tags, múltiplos códigos de barras com indicação de primário e validação GS1.
   - **Aba 2: Dados Técnicos Ópticos (Dinâmica)**:
     - Se categoria for *Armação/Solar*: Exibe medidas A/B/DBL/ED/Haste, material, formato, cor, gênero e esquema técnico SVG.
     - Se categoria for *Lente/Bloco*: Exibe tipo de lente, índice, tratamentos (AR, Blue, Foto, Polarizado), fabricante e garantia.
     - Se outra categoria: Exibe atributos genéricos configuráveis.
   - **Aba 3: Estoque & Movimentações (Estoque V2)**: Saldos por filial/localização, estoque mínimo/máximo, ponto de reposição e tabela de movimentações reais (Kardex do Ledger).
   - **Aba 4: Perfil Fiscal**: Enquadramento tributário permanente (NCM, CEST, Origem, CFOP padrão) em painel estruturado.
   - **Aba 5: Custos, Preços & Fornecedores**: Histórico de custos, margem calculada, fornecedor homologado e prazos.
   - **Aba 6: Auditoria & Histórico**: Log de alterações, data de criação, usuário e controle de concorrência otimista (OCC).

---

## 4. Fases de Execução

- [x] **Fase 0**: Auditoria detalhada do repositório e elaboração da Matriz de GAP.
- [ ] **Fase 1**: Confirmação do Plano com o Usuário.
- [ ] **Fase 2**: Ajustes no Backend (Entidades `Frame`/`ProductFiscalProfile`, DTOs ricos, Projeções no `CatalogController` e migração EF).
- [ ] **Fase 3**: Implementação no Frontend (Rotas API Next.js, Schemas Zod, Componente SVG de Medidas Ópticas e Interface Rica de Detalhes).
- [ ] **Fase 4**: Testes de compilação, validação de regras de negócio e homologação completa.
