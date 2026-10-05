# DIAGNÓSTICO E PLANO DE IMPLEMENTAÇÃO: EVOLUÇÃO ENTERPRISE — CADASTRO DE PRODUTOS (DETALHES)

## 1. Visão Geral e Fronteiras
- **Foco Único**: `Cadastro > Produtos > Detalhes` (`/cadastros/produtos/[id]`) e fluxos de criação/edição vinculados.
- **Fronteira Intocável**: A listagem `Cadastro > Produtos > Produtos` (`/cadastros/produtos/page.tsx`) está homologada e **NÃO** será alterada.
- **Diretriz de Design**: Sem cópia visual da B15 — adotamos a referência funcional com UX/UI Enterprise em Tailwind/Design System já presente no ERP (Dark/Light tokens, micro-interações, OCC, auditoria).

---

## 2. Matriz de Auditoria e GAPs

| Domínio / Recurso | Status Atual | Diagnóstico / O que falta | Ação Técnica Planejada |
| :--- | :--- | :--- | :--- |
| **Identificação & Códigos** | `Product.cs` + `ProductBarcode.cs` | Suporta múltiplos códigos de barras, mas DTO e tela tratavam código único/legado. | Integrar `ProductBarcode` com validação GS1 / EAN / GTIN string (preservando zeros à esquerda). |
| **Módulo Óptico: Armações** | `Frame.cs` (`Bridge`, `Temple`, `EyeSize`) | Faltam `MeasureB` (Aro B) e `Ed` (Maior Diagonal) para 100% de paridade com `ServiceOrderFrame`. | Estender `Frame.cs` com `MeasureB`, `Ed`, `RimType`, `Hingeless`, `FlexTemple` e criar UI técnica com esquema SVG (A, B, DBL, ED, Haste). |
| **Módulo Óptico: Lentes** | `Lens.cs` (Básico) | Faltam faixas diópmetricas (Esférico Min/Max, Cilíndrico Min/Max, Adição Min/Max) e campos de tratamentos ópticos. | Expandir DTOs e UI com grid óptico técnico de dioptrias e tratamentos (BlueLight, AR, Fotossensível, Polarizado, Índice de refração). |
| **Estoque V2 & Kardex** | `StockBalance.cs` + `StockMovement.cs` | Tela de detalhes fazia "mock" em memória de saldo em vez de consumir o Ledger Estoque V2. | Conectar tab de Estoque ao endpoint canônico de `/api/stock/balances` e `/api/stock/movements`, exibindo saldo multi-filial e histórico auditável. |
| **Fiscal & Tributário** | `ProductFiscalProfile.cs` (NCM/CFOP) | Faltavam `Cest`, `OrigemMercadoria` (0 a 8), `BeneficioFiscal` e separação estrita entre cadastro permanente vs regras operacionais. | Expandir Perfil Fiscal com NCM (validação 8 dígitos), CEST (7 dígitos), Origem (tabela padrão SEFAZ) e CFOPs padrão. |
| **Fornecedores & Compras** | `Supplier.cs` | Ausência de vínculo N:N produto x fornecedor com código de referência do fornecedor e custo de aquisição. | Adicionar relacionamento/DTO `ProductSupplier` com código do fornecedor, prazo de entrega e custo de compra. |
| **OCC & Permissões** | `products.view`, `products.edit`, etc. | Permissões canônicas mapeadas em `PERMISSION_CATALOG.md`. OCC (`row_version`/`concurrency_token`) presente no backend. | Validar OCC no PUT e aplicar travas por permissão (`stock.cost.view`, `products.edit`, etc.). |

---

## 3. Arquitetura de Implementação em 4 Fases

### Fase 1 — Backend (Modelos, Migrations, DTOs & Endpoints)
1. **Migrations & Domain**:
   - Atualizar `Frame.cs`: Adicionar `MeasureB`, `Ed`, `RimType`, `FlexTemple`.
   - Atualizar `Lens.cs`: Adicionar faixas dioptricas (`SphericalMin/Max`, `CylindricalMin/Max`, `AdditionMin/Max`) e tratamentos.
   - Atualizar `ProductFiscalProfile.cs`: Adicionar `Cest`, `OrigemMercadoria`, `BeneficioFiscal`.
2. **DTOs Enriquecidos**:
   - `ProductDetailResponseDto`: agrega `Product`, `Barcodes`, `Frame`/`Lens`, `FiscalProfile`, `Suppliers`, `StockSummaryByBranch`.
   - `UpdateProductRequestDto`: DTO tipado com suporte a mutação atômica e concorrência otimista (OCC).
3. **Endpoints em `CatalogController.cs`**:
   - `GET /api/catalog/products/{id}/detail` (dados completos com `include`).
   - `PUT /api/catalog/products/{id}` (atualização completa com OCC).

### Fase 2 — Proxy API & Schemas (Next.js / TypeScript)
1. **Schemas Zod**:
   - Validações canônicas de GTIN/EAN (string, algoritmo de dígito verificador GS1).
   - Validações de NCM (8 dígitos) e CEST (7 dígitos).
   - Validação de medidas ópticas de armação e dioptrias de lentes.
2. **Proxy Handlers**:
   - `/api/cadastros/produtos/[id]`: Repassar payload enterprise preservando dados fiscais e ópticos.

### Fase 3 — UI/UX Enterprise do Detalhe do Produto
1. **Header & Status Bar**:
   - Identificação do produto, SKU, GTIN principal, Marca, Coleção, Categoria, Status badge, Botões de Ação com RBAC (`products.edit`, `stock.adjustment.create`).
2. **Tab 1: Informações Gerais & Códigos**:
   - Dados mercadológicos, múltiplos códigos de barras / etiquetas, unidades de medida, dimensões logísticas.
3. **Tab 2: Especificações Técnicas (Dinâmico por Categoria)**:
   - **Armações**: Diagrama SVG com cotas técnicas (Aro A, Aro B, Ponte DBL, Diagonal ED, Haste), Material, Formato, Tipo de Aro.
   - **Lentes**: Índice de Refração, Material, Faixa Dióptrica (Esf, Cil, Adição), Tratamentos aplicados.
   - **Outros / Acessórios / Contato**: Campos de atributos específicos dinâmicos.
4. **Tab 3: Estoque V2 & Kardex**:
   - Saldo consolidado por filial/localização, Ponto de Reposição, Estoque Mínimo/Máximo, Tabela do Razão de Movimentações (Kardex auditável).
5. **Tab 4: Fiscal & Tributário**:
   - Classificação Fiscal permanente (NCM, CEST, Origem SEFAZ) com separação explícita de parâmetros tributários.
6. **Tab 5: Fornecedores & Custos**:
   - Fornecedores homologados, código do item no fornecedor, histórico de custos (protegido por `stock.cost.view`).

### Fase 4 — Testes & Homologação
1. Testes unitários de validação (Zod, EAN GS1, NCM).
2. Validação de compilação C# (`dotnet build backend/OticaSaas.sln`).
3. Validação de build TypeScript / Next.js (`npm run build` ou lint).

---

## 4. Confirmação para Início
Aguardamos sua aprovação deste plano para iniciarmos imediatamente a **Fase 1 (Backend & Domain)**.
