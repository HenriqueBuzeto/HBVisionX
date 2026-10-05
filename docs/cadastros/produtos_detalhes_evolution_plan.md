# Plano de Implementação & Diagnóstico — Evolução Enterprise do Cadastro de Produtos (Detalhes)

> **Módulo-Alvo**: `Cadastro > Produtos > Detalhes` (`/cadastros/produtos/[id]`)  
> **Status**: Fase 0 (Auditoria & Diagnóstico) concluída | Fase 1 (Plano Detalhado) estruturado  
> **Premissa Inviolável**: A listagem de produtos (`/cadastros/produtos/page.tsx`) está 100% aprovada e NÃO será alterada. O foco exclusivo é a página de visualização/edição aprofundada de detalhes do produto.

---

## 1. Diagnóstico do Estado Atual vs. GAP Matrix

| Dimensão | Estado Atual no Repositório | GAP / Necessidade de Evolução |
| :--- | :--- | :--- |
| **Arquitetura Backend (.NET)** | `Product`, `Frame`, `Lens`, `ProductBarcode`, `ProductFiscalProfile`, `StockBalance` já existem no EF Core. | `CatalogController.cs` retorna DTO raso (`/api/catalog/products/{id}` não inclui navegações completas de Frame, Lens, Barcodes múltiplos, FiscalProfile nem balanços de estoque por filial). Faltam `MeasureB` e `Ed` na entidade `Frame` para espelhar perfeitamente `ServiceOrderFrame`. |
| **Camada BFF / Next.js Proxy** | `/app/api/cadastros/produtos/[id]/route.ts` apenas mapeia campos genéricos de produto e descarta dados de armação/lente/fiscal. | Criar mapeamento completo bidirecional no BFF para suportar o payload óptico completo, controle fiscal, múltiplos códigos de barras e estoque real multi-filial. |
| **Interface de Detalhes (UI)** | `app/(app)/cadastros/produtos/[id]/page.tsx` possui visual simples e abas com movimentações de estoque mockadas em memória (`record.data.estoque + qty`). | Refatorar para uma experiência **Enterprise**, com Design System premium, abas dinâmicas por categoria (Armação com esquema técnico visual A/B/DBL/ED/Haste, Lente com especificações ópticas), grid fiscal isolando classificação de impostos operacionais, e histórico Kardex real integrado ao Estoque V2. |
| **Controle de Estoque** | Simulação estática de ajuste de saldo na UI. | **Regra estrita**: Saldo de estoque nunca é editado via `product.Stock = x`. A visualização exibe os saldos por filial e o histórico de movimentações (Kardex) via endpoints do módulo Estoque V2. |
| **Código de Barras / GTIN** | Armazenado como string simples no formulário. | Suporte a múltiplos códigos (`ProductBarcode`), validação de dígito verificador GS1 (EAN-8, EAN-13, EAN-14), preservação de zeros à esquerda como `string`. |
| **Segurança & Permissões** | Permissões canônicas registradas no catálogo (`products.view`, `products.edit`, `stock.view`, `pricing.manage`). | Condicionar a renderização de seções e botões (ex: ver custo, editar preço, ver histórico de estoque, editar dados fiscais) às permissões ativas do usuário. |

---

## 2. Esquema Técnico de Medidas Ópticas (Armações)

Para garantir compatibilidade 100% com as Ordens de Serviço (`ServiceOrderFrame`), as armações terão as seguintes medidas canônicas:

```
                  ┌───────────────────────────────┐
                  │                               │
                  │   ┌────────┐     ┌────────┐   │
                  │   │        │     │        │   │
                  │   │   A    │-DBL-│   A    │   │
                  │   │ (Aro)  │     │ (Aro)  │   │
                  │   └────────┘     └────────┘   │
                  │        │                      │
                  │        B (Altura)             │
                  │        │                      │
                  └────────┼──────────────────────┘
                           │
                 ED (Maior Diagonal)
                 Haste (Temple Length)
```

- **A (Aro Horizontal / Eye Size)**: Largura máxima da lente em mm.
- **B (Altura Vertical)**: Altura da lente em mm.
- **DBL (Ponte / Distance Between Lenses)**: Distância entre lentes em mm.
- **ED (Diagonal Efetiva)**: Maior diâmetro da lente em mm.
- **Haste (Temple)**: Comprimento da haste em mm.

---

## 3. Plano de Execução em Fases

### Fase 1 — Modelagem & Backend .NET
1. **Entidades EF Core**:
   - Adicionar `MeasureB` e `Ed` em [`Frame.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Frame.cs).
   - Adicionar `Cest`, `OrigemMercadoria` em [`ProductFiscalProfile.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ProductFiscalProfile.cs).
2. **DTOs & Endpoints**:
   - Criar `ProductDetailDto`, `ProductFrameDto`, `ProductLensDto`, `ProductFiscalDetailDto`, `ProductBarcodeItemDto`.
   - Atualizar `CatalogController.GetProductById` para carregar as relações e retornar o agregado completo com OCC (`Version` / `UpdatedAt`).
   - Endpoint de atualização atômica (`PUT /api/catalog/products/{id}`).

### Fase 2 — Mapeamento BFF & Schemas Zod (Frontend)
1. Atualizar schemas Zod e TypeScript em [`features/registry/entities/produtos/`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/registry/entities/produtos/).
2. Atualizar rotas proxy [`app/api/cadastros/produtos/[id]/route.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/api/cadastros/produtos/%5Bid%5D/route.ts) com validação de payload e GS1 check-digit.

### Fase 3 — Interface de Detalhes Enterprise (`/cadastros/produtos/[id]`)
1. **Header Principal**:
   - Identificação do produto (SKU, Nome, Categoria, Marca, Coleção, Status ativo/inativo).
   - Indicadores de Preço de Venda, Margem/Markup, Custo (com gate de permissão `stock.cost.view`), e Estoque Consolidado.
   - Ações contextuais: Editar (`products.edit`), Imprimir Etiqueta, Duplicar, Histórico.
2. **Abas Modulares**:
   - **Geral & Identificação**: Dados cadastrais, tags, múltiplos códigos de barras com badges (EAN-13, EAN-8, SKU interno).
   - **Especificações Técnicas (Dinâmico)**:
     - Se `Armação`: Exibição visual com SVG de medidas (A, B, DBL, ED, Haste), material, tipo de aro (fechado, fio de nylon, parafusada), formato, gênero.
     - Se `Lente`: Tipo (monofocal, multifocal), índice de refração, tratamentos (antirreflexo, blue cut, fotossensível), material, garantia.
     - Se `Acessório / Outros`: Atributos dinâmicos.
   - **Estoque & Filiais (Estoque V2)**:
     - Tabela de saldos por filial (Disponível, Reservado, Total, Ponto de Pedido).
     - Histórico de movimentações (Kardex) direto do Ledger de Estoque.
   - **Fiscal**:
     - Classificação permanente: NCM, CEST, Origem da Mercadoria (0 a 8), CFOP padrão.
     - Separação clara de regras tributárias operacionais.
   - **Preços & Tabelas**:
     - Preço base, regras de comissão, tabelas de preços vinculadas.
   - **Fornecedores & Compras**:
     - Fornecedor principal, código de referência no fabricante, histórico de últimas compras.

### Fase 4 — Testes, Validação e Homologação
1. Compilação e testes do backend .NET (`dotnet build`, `dotnet test`).
2. Type-checking e validação das rotas Next.js (`npm run build` / lint).
3. Testes de integridade de formulário e persistência.
