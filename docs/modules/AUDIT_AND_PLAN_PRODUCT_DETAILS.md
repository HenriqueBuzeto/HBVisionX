# Relatório de Auditoria e Diagnóstico (Fase 0) & Plano de Implementação (Fase 1)
## Evolução Enterprise do Módulo de Detalhes de Produtos (`Cadastro > Produtos > Detalhes`)

---

## 1. Fase 0 — Diagnóstico do Estado Atual & Matriz de GAPs

### 1.1 O que já existe e está correto
- **Estrutura de Domínio Base**: Entidade [`Product.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Product.cs) bem estruturada com SKU, Nome, Descrição, Marca (`BrandId`), Categoria (`CategoryId`), Coleção (`CollectionId`), Preço, Custo, Controle de Estoque e `ProductType`.
- **Especializações de Domínio Óptico**: Entidades [`Frame.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Frame.cs) e [`Lens.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Lens.cs) separadas e vinculadas por `ProductId`.
- **Múltiplos Códigos de Barras / GTIN**: Entidade [`ProductBarcode.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ProductBarcode.cs) gravando string (até 64 chars) com flag `IsPrimary` e índice de unicidade por tenant.
- **Motor de Estoque V2**: Tabelas [`StockBalance.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/StockBalance.cs), [`StockMovement.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/StockMovement.cs) e [`StockAdjustment.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/StockAdjustment.cs) operando em modelo append-only (Ledger) com isolamento multi-filial e multi-tenant.
- **Integração com Ordem de Serviço (OS Óptica)**: Entidades `ServiceOrderFrame` e `ServiceOrderLensSpecification` prontas para consumir dados ópticos do cadastro de produtos.
- **Catálogo Canônico de Permissões**: Permissões declaradas em [`PERMISSION_CATALOG.md`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/PERMISSION_CATALOG.md) (`products.view`, `products.edit`, `stock.view`, `stock.cost.view`, `pricing.manage`, etc.).
- **Listagem de Produtos Aprovada**: [`app/(app)/cadastros/produtos/page.tsx`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/%28app%29/cadastros/produtos/page.tsx) mantida intocada conforme regra estrita.

### 1.2 O que existe mas precisa evoluir
- **Endpoint Backend [`CatalogController.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Controllers/CatalogController.cs)**: O endpoint `GET /api/catalog/products/{id}` retorna apenas dados parciais e não inclui o agregado completo (dados ópticos de Armação/Lente, perfil fiscal detalhado, múltiplos códigos de barras, saldos consolidados por filial e fornecedores homologados).
- **Entidade `Frame.cs` vs OS Óptica**: Atualmente `Frame.cs` possui `EyeSize` (Aro A), `Bridge` (Ponte DBL) e `Temple` (Haste), mas faltam os campos `MeasureB` (Altura vertical B) e `Ed` (Maior Diagonal ED), essenciais para o cálculo de espessura de lentes na OS.
- **Perfil Fiscal (`ProductFiscalProfile.cs`)**: Precisa suportar `Cest`, `OrigemMercadoria` (Tabela 0 a 8 da SEFAZ) e `CstCsosnPadrao`.
- **Proxy Next.js (`app/api/cadastros/produtos/[id]/route.ts`)**: Faz conversões parciais descartando dados ópticos e fiscais ricos.
- **Tela de Detalhes (`app/(app)/cadastros/produtos/[id]/page.tsx`)**:
  - Continha abas monolíticas com movimentação de estoque simulada em memória (`record.data.estoque.estoqueAtual + qty`).
  - Falta o esquema visual óptico de medidas de armação (diagrama SVG dinâmico com Cotas A, B, DBL, ED, Haste).
  - Falta aba fiscal enterprise com distinção explícita entre dados tributários fixos do produto vs regras operacionais de venda.
  - Falta conexão com o Kardex / Ledger real de estoque da API.

---

## 2. Fase 1 — Arquitetura de Dados & Endpoints

### 2.1 Backend: DTO Enriquecido (`ProductDetailDto`)
Criaremos o DTO completo no backend retornando:
```json
{
  "id": "guid",
  "sku": "ARM-001",
  "name": "Ray-Ban Aviator RB3025",
  "description": "...",
  "status": "Active",
  "productType": "Frame",
  "brand": { "id": "guid", "name": "Ray-Ban" },
  "category": { "id": "guid", "name": "Armação" },
  "collection": { "id": "guid", "name": "Classic" },
  "pricing": {
    "price": 850.00,
    "cost": 320.00,
    "markupPercent": 165.6,
    "marginPercent": 62.35
  },
  "barcodes": [
    { "id": "guid", "barcode": "7891234567890", "type": "EAN13", "isPrimary": true }
  ],
  "opticalFrame": {
    "model": "RB3025",
    "color": "Dourado / Verde G15",
    "material": "Metal",
    "gender": "Unissex",
    "shape": "Aviador",
    "measureA": 58,
    "measureB": 50,
    "dbl": 14,
    "ed": 64,
    "templeLength": 135,
    "rimType": "Fechado",
    "manufacturerCode": "RB3025-001/58"
  },
  "opticalLens": {
    "manufacturer": "Essilor",
    "line": "Varilux Comfort Max",
    "lensType": "Multifocal",
    "refractiveIndex": 1.67,
    "material": "Resina",
    "blueLightFilter": true,
    "photosensitive": false,
    "polarized": false,
    "antiReflective": true,
    "uvProtection": true,
    "warrantyMonths": 24
  },
  "fiscal": {
    "ncm": "9003.11.00",
    "cest": "28.061.00",
    "origemMercadoria": 0,
    "cfopPadrao": "5102",
    "cstCsosn": "102"
  },
  "inventorySummary": {
    "stockControl": true,
    "totalBalance": 12,
    "reservedBalance": 2,
    "availableBalance": 10,
    "branches": [
      { "branchId": "guid", "branchName": "Matriz Centro", "physicalBalance": 8, "reserved": 1, "available": 7, "minStock": 2, "maxStock": 15 },
      { "branchId": "guid", "branchName": "Filial Shopping", "physicalBalance": 4, "reserved": 1, "available": 3, "minStock": 1, "maxStock": 8 }
    ]
  },
  "suppliers": [
    { "id": "guid", "name": "Luxottica Brasil", "cnpj": "...", "isPreferred": true, "leadTimeDays": 5, "lastCost": 320.00 }
  ]
}
```

### 2.2 Frontend: Arquitetura da Tela de Detalhes (`/cadastros/produtos/[id]`)
A tela de detalhes terá um layout enterprise de alto impacto visual, sem copiar a estética ultrapassada da B15, organizado em:

1. **Header do Produto**:
   - Badge com Status (Ativo/Inativo), Tipo do Produto (Armação, Lente, Lente de Contato, Acessório, Solar, Serviço), SKU e Categoria.
   - Nome comercial em destaque + Ações principais (Editar, Duplicar, Ajustar Estoque [se tiver permissão], Imprimir Etiqueta).
   - Card rápido de Métricas: Preço de Venda, Custo, Margem %, Estoque Total e Disponível.

2. **Abas Modulares Especializadas**:
   - **Aba 1: Visão Geral & Dados Técnicos**:
     - Motor Dinâmico por Categoria:
       - **Se Armação / Solar**: Ilustração técnica SVG interativa com cotas A (Aro horizontal), B (Altura vertical), DBL (Ponte), ED (Diagonal maior) e Haste, exibindo tabela paramétrica com especificações de material, formato, tipo de aro e gênero.
       - **Se Lente**: Bloco óptico com Índice de Refração, Tipo de Desenho (Visão Simples, Multifocal, etc.), Tratamentos (AR, Blue, Fotossensível, Polarizado) e Garantia.
       - **Se Outro**: Atributos gerais padronizados.
   - **Aba 2: Estoque & Multi-filial**:
     - Grid consolidado de saldos por filial (Físico, Reservado, Disponível, Mínimo, Máximo).
     - Histórico de movimentações (Kardex) integrado via API, com tipo de movimento (Entrada, Saída, Ajuste, Venda OS) e responsável.
   - **Aba 3: Fiscal & Tributário**:
     - Classificação do Produto (NCM com descrição oficial, CEST, Origem da Mercadoria 0 a 8, CFOP).
     - Informações tributárias separadas de operações de venda.
   - **Aba 4: Fornecedores & Compras**:
     - Lista de fornecedores homologados, código do fabricante, custo de aquisição recente e prazo de entrega.
   - **Aba 5: Códigos de Barras & Etiquetas**:
     - Gestão de múltiplos GTINs/EANs com validação GS1 (dígito verificador) e emissão de etiquetas.
   - **Aba 6: Histórico & Auditoria**:
     - Logs de alteração, data de criação, usuário responsável e versão do registro (OCC).

---

## 3. Plano de Execução

- [x] **Fase 0**: Auditoria completa do repositório e elaboração do diagnóstico de GAPs.
- [x] **Fase 1**: Definição da arquitetura de DTOs, modelo de dados e planejamento de UI/UX.
- [ ] **Fase 2 (Backend)**:
  - Adicionar campos `MeasureB` e `Ed` em `Frame.cs` e campos fiscais em `ProductFiscalProfile.cs` (se necessário).
  - Criar `ProductDetailDto` e enriquecer o endpoint `GET /api/catalog/products/{id}` em `CatalogController.cs`.
- [ ] **Fase 3 (Frontend & Componentes)**:
  - Implementar componente de Ilustração Técnica Óptica (SVG dinâmico com cotas A, B, DBL, ED, Haste).
  - Reestruturar a página de detalhes [`app/(app)/cadastros/produtos/[id]/page.tsx`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/%28app%29/cadastros/produtos/%5Bid%5D/page.tsx) com as abas enterprise e design system moderno.
  - Atualizar o proxy API [`app/api/cadastros/produtos/[id]/route.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/api/cadastros/produtos/%5Bid%5D/route.ts) para trafegar o agregado completo.
- [ ] **Fase 4 (Testes & Validação)**:
  - Testar compilação do Backend (`dotnet build`).
  - Validar rotas e renderização do frontend sem quebrar a listagem de produtos.

---
