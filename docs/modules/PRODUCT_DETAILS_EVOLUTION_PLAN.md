# DIAGNÓSTICO DE AUDITORIA & PLANO DE IMPLEMENTAÇÃO: EVOLUÇÃO ENTERPRISE DO CADASTRO DE PRODUTOS (DETALHES)

## 1. RESUMO EXECUTIVO
Este documento detalha o diagnóstico completo de engenharia (Backend .NET 9 + Frontend Next.js 15) e o plano de implementação para a evolução do módulo **Cadastro > Produtos > Detalhes** (`/cadastros/produtos/[id]`).

> [!IMPORTANT]
> **Premissas e Limites Intocáveis:**
> - A listagem `Cadastro > Produtos > Produtos` ([`app/(app)/cadastros/produtos/page.tsx`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/%28app%29/cadastros/produtos/page.tsx)) está homologada e **NÃO SERÁ ALTERADA**.
> - A identidade visual e arquitetura do ERP Ótica SaaS são soberanas (não copiamos layouts crus da B15; incorporamos seu domínio de forma moderna, limpa e responsiva).
> - Saldos de estoque (`StockBalance`) são imutáveis diretamente — qualquer movimentação deve operar via Ledger do Estoque V2.
> - GTIN/EAN tratado estritamente como `string` com validação de dígito verificador GS1 (Módulo 10).
> - Separação estrita entre Classificação Fiscal do Produto (NCM, CEST, Origem) e Regras de Operação Fiscal.

---

## 2. MATRIZ DE GAPS (AUDITORIA vs REQUISITOS DE DOMÍNIO)

| Componente / Domínio | O que EXISTE e está CORRETO | O que EXISTE mas PRECISA EVOLUIR | O que NÃO EXISTE e deve ser CRIADO |
| :--- | :--- | :--- | :--- |
| **Backend: Modelo de Dados** | `Product`, `Frame`, `Lens`, `ProductBarcode`, `ProductFiscalProfile`, `StockBalance`, `StockMovement` | `Frame.cs` possui `Bridge`, `Temple`, `EyeSize`, mas faltam `MeasureB` e `Ed` para sincronizar 100% com `ServiceOrderFrame` da OS óptica. `ProductFiscalProfile` precisa de `Cest` e `OrigemMercadoria`. | DTO canônico de detalhes agregados (`ProductDetailDto`) contendo todas as associações (Fornecedor vinculado, Códigos de barras múltiplos, Fiscal, Estoque por Filial, Snapshots ópticos). |
| **Backend: Endpoints & API** | `CatalogController.cs` com CRUDs de `/products`, `/frames`, `/lenses`. | `GET /api/catalog/products/{id}` retorna um objeto achatado parcial, forçando múltiplas requisições ou perdendo dados ópticos/fiscais. | Endpoint enriquecido `GET /api/catalog/products/{id}/details` e endpoints de vinculação de fornecedor (`ProductSupplier`) e movimentação auditada de estoque. |
| **Frontend: Proxy & Schemas** | Schemas Zod em [`features/registry/entities/produtos/schemas.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/registry/entities/produtos/schemas.ts). | Proxy [`app/api/cadastros/produtos/[id]/route.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/api/cadastros/produtos/%5Bid%5D/route.ts) descarta campos específicos ópticos e fiscais no mapeamento. | Schemas Zod canônicos para Armação (A, B, DBL, ED, Haste, Aro, Material, Ponte), Lente (Índice, Tratamentos, Curva Base, Diâmetro) e Fiscal. |
| **Frontend: Tela de Detalhes (`[id]/page.tsx`)** | Layout base com abas e cabeçalho de status. | O ajuste rápido de estoque altera o estado em memória simulado (`estoqueAtual + qty`) sem persistir no Ledger. | Layout Enterprise de alta fidelidade: Header KPI com badges de status/estoque, Abas Inteligentes com render condicional de Categoria (Armação com diagrama visual SVG, Lente com ficha oftálmica), Aba Fiscal enterprise, Kardex de movimentações integrado ao Estoque V2, Modal de Ajuste com justificativa e OCC (`version`). |

---

## 3. ESPECIFICAÇÃO TÉCNICA DA ARQUITETURA

### 3.1 Modelo de Dados Óptico & Medidas do Aro
Para garantir paridade perfeita entre o cadastro de armações e a Ordem de Serviço (`ServiceOrderFrame`), as medidas canônicas são:
- **A (Largura do Aro / Eye Size)**: milímetros (ex: 54mm)
- **B (Altura do Aro / Lens Height)**: milímetros (ex: 42mm)
- **DBL (Ponte / Distance Between Lenses)**: milímetros (ex: 18mm)
- **ED (Maior Diâmetro / Effective Diameter)**: milímetros (ex: 56mm)
- **Haste (Temple Length)**: milímetros (ex: 140mm)

```mermaid
graph LR
    P[Product] --> F[Frame - Armação / Solar]
    P --> L[Lens - Lente Oftálmica]
    P --> B[ProductBarcode - GTIN/EAN Múltiplos]
    P --> FP[ProductFiscalProfile - NCM/CEST/Origem]
    P --> SB[StockBalance - Saldo por Filial / Estoque V2]
    P --> PS[ProductSupplier - Fornecedores Homologados]
    F -.-> SOF[ServiceOrderFrame - Snapshot OS]
```

### 3.2 Validação de GTIN/Código de Barras
- Tratamento estrito como `string(14)`.
- Validação algorítmica de Checksum GS1 Módulo 10 (EAN-8, EAN-13, EAN-14/DUN-14).
- Suporte a múltiplos códigos de barras por produto (código do fabricante, DUN da caixa master, EAN unitário).

### 3.3 Estoque V2 e Auditoria
- A tela de detalhes consome os saldos reais de `StockBalance` agrupados por filial/localização.
- Toda intervenção manual (ajuste, perda, quebra, inventário) dispara o endpoint canônico de ajuste de estoque (`POST /api/stock/adjustments` ou `POST /api/stock/movements`) com registro de responsável, motivo e tipo de movimentação.

---

## 4. FASES DE IMPLEMENTAÇÃO

### **Fase 1: Backend .NET 9 — Evolução de Entidades e DTOs**
1. Atualizar [`Frame.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Frame.cs) para incluir `MeasureB` e `Ed` (nullable decimal/int) com consistência para o snapshot de OS.
2. Atualizar [`ProductFiscalProfile.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ProductFiscalProfile.cs) adicionando `Cest`, `OrigemMercadoria`, `CodigoBeneficioFiscal`.
3. Criar `ProductDetailDto`, `ProductBarcodeDto`, `ProductFiscalDto`, `FrameDetailDto`, `LensDetailDto`, `StockBalanceSummaryDto`.
4. Atualizar [`CatalogController.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Api/Controllers/CatalogController.cs) com endpoint `GET /api/catalog/products/{id}/details` trazendo todo o agregado com `AsNoTracking` e segurança multi-tenant.
5. Adicionar endpoint para gerenciamento de códigos de barras adicionais e atualização de perfil fiscal/óptico.

### **Fase 2: Next.js API Proxy & Camada de Integração**
1. Atualizar tipos TypeScript em [`features/registry/entities/produtos/types.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/registry/entities/produtos/types.ts).
2. Atualizar proxy [`app/api/cadastros/produtos/[id]/route.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/api/cadastros/produtos/%5Bid%5D/route.ts) para encaminhar e receber payloads completos sem perda de dados.
3. Criar utilitário de validação GS1 / GTIN Checksum em TypeScript.

### **Fase 3: Frontend UI/UX Enterprise (`/cadastros/produtos/[id]`)**
1. **Header Principal**:
   - Título do produto com SKU, Badges de Status (Ativo/Inativo/Sob Encomenda), Categoria, Marca, Coleção.
   - Resumo rápido de KPIs: Preço de Venda, Custo Médio, Margem/Markup em %, Saldo Total em Estoque.
   - Ações: Editar Produto, Imprimir Etiqueta (com seleção de template ótico), Novo Ajuste de Estoque, Duplicar, Histórico.
2. **Abas Especializadas**:
   - **Geral**: Dados básicos, precificação, comissões, múltiplos códigos de barras com indicação de primário.
   - **Ficha Técnica Óptica (Dinâmica por Categoria)**:
     - *Para Armações / Óculos de Sol*: Diagrama visual SVG técnico com cotas interativas (A, B, DBL, ED, Haste), Formato, Material, Gênero, Tipo de Aro (Fechado, Fio de Nylon, Parafusado/Sem Aro).
     - *Para Lentes*: Tipo (Monofocal, Multifocal, Bifocal), Índice de Refração, Material, Tratamentos (AR, Blue, Fotossensível, Polarizado), Diâmetro e Curva Base.
     - *Para Contato / Acessórios / Outros*: Especificações dedicadas limpas.
   - **Estoque & Kardex**:
     - Grade por Filial (Saldo Atual, Mínimo, Máximo, Reservado, Disponível).
     - Extrato de movimentações recentes (Kardex) integrado ao histórico real do backend.
     - Modal de Ajuste Rápido de Estoque auditado.
   - **Fiscal**:
     - NCM com consulta descritiva, CEST, Origem da Mercadoria (0 a 8), CFOP padrão de saída, Código de Benefício.
     - Separado visualmente das regras de tributação dinâmica.
   - **Fornecedores & Compras**:
     - Histórico de entradas/pedidos de compra vinculados ao produto e código de referência no fornecedor.
3. **Página de Edição / Criação**:
   - Assegurar que os formulários de [`[id]/editar/page.tsx`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/%28app%29/cadastros/produtos/%5Bid%5D/editar/page.tsx) suportem as novas propriedades ópticas e fiscais de forma intuitiva e reativa.

### **Fase 4: Testes, Homologação & Validação**
1. Testes unitários no backend para validações e DTOs.
2. Validação de build do backend (`dotnet build`) e frontend (`npm run build`).
3. Verificação de permissões RBAC (`products.view`, `products.edit`, `stock.view`, `stock.cost.view`, `stock.adjustment.create`).
