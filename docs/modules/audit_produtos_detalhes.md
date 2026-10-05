# Diagnóstico de Auditoria & Matriz de Gaps: Módulo de Detalhes de Produtos
**Escopo:** `Cadastro > Produtos > Detalhes` (`/cadastros/produtos/[id]`)  
**Data:** 24/09/2026  
**Status:** Auditado & Proposto

---

## 1. O que já EXISTE e está CORRETO no ERP

| Componente | Localização | Status / Descrição |
| :--- | :--- | :--- |
| **Listagem de Produtos** | `app/(app)/cadastros/produtos/page.tsx` | **Aprovada e Intocável.** Permanece 100% como está. |
| **Entidade Base `Product`** | `OticaSaas.Domain/Entities/Product.cs` | Suporta SKU, Nome, Descrição, Marca (`BrandId`), Categoria (`CategoryId`), Coleção (`CollectionId`), Preços (`Price`, `Cost`), Controle de Estoque (`StockControl`), Metadados (`Attributes`, `TaxProfile`). |
| **Especialização de Armações (`Frame`)** | `OticaSaas.Domain/Entities/Frame.cs` | Modelo, Cor, Material, Gênero, Formato, Aro A (`EyeSize`), Ponte (`Bridge`/DBL), Haste (`Temple`), Código Fabricante/Interno. |
| **Especialização de Lentes (`Lens`)** | `OticaSaas.Domain/Entities/Lens.cs` | Fabricante, Linha, Tipo de Lente, Índice de Refração, Material, Tratamentos (Filtro Azul, Fotossensível, Polarizado, Antirreflexo), Garantia. |
| **Múltiplos Códigos de Barra / GTIN** | `OticaSaas.Domain/Entities/ProductBarcode.cs` | Suporte a múltiplos códigos por produto com indicação de `IsPrimary`, tipo `ean`/`gtin` e isolamento multi-tenant. |
| **Estrutura de Estoque V2** | `OticaSaas.Domain/Entities/StockBalance.cs`, `StockMovement.cs` | Saldo e movimentações transacionais via Ledger imutável (`StockMovement`). |
| **Sistema de Permissões Canônicas** | `PERMISSION_CATALOG.md` | Chaves canônicas ativas: `products.view`, `products.edit`, `products.create`, `stock.view`, `stock.cost.view`, `stock.adjustment.create`, `pricing.manage`. |

---

## 2. O que EXISTE mas PRECISA DE EVOLUÇÃO

| Componente | Problema Atual | Solução Arquitetural |
| :--- | :--- | :--- |
| **Endpoint Backend de Detalhes** (`/api/catalog/products/{id}`) | Retorna um DTO plano e incompleto, sem carregar relacionamentos (`Frame`, `Lens`, `Barcodes`, `FiscalProfile`, `Suppliers`, `StockBalances` por filial). | Criar `ProductDetailDto` completo e expandido no `CatalogController.cs`, hidratando armação/lente, lista de barras/GTIN, dados fiscais permanentes e saldos reais de estoque. |
| **Next.js Proxy Routes** (`/app/api/cadastros/produtos/[id]`) | Descarta campos ópticos e fiscais na serialização/deserialização com o backend .NET. | Atualizar o mapper TypeScript para preservar e propagar o payload completo de armação, lente, GTIN e fiscal. |
| **Medidas Técnicas de Armação (`Frame.cs`)** | Possui `Bridge`, `Temple`, `EyeSize`, mas faltam `MeasureB` (altura vertical B) e `Ed` (maior diagonal ED) para total paridade com `ServiceOrderFrame`. | Adicionar `MeasureB` e `Ed` em `Frame.cs` e sincronizar com o snapshot óptico da OS. |
| **Perfil Fiscal do Produto (`ProductFiscalProfile.cs`)** | Possui apenas `Ncm` e `CfopSaidaInterna`. Faltam `Cest`, `OrigemMercadoria` (0..8) e alíquota de IPI padrão. | Expandir `ProductFiscalProfile` com `Cest`, `OrigemMercadoria` e código de enquadramento. |
| **Interface de Detalhes (`/cadastros/produtos/[id]/page.tsx`)** | Abas básicas com simulação de movimentações em memória no frontend (`record.data.estoque.estoqueAtual + qty`). | Refatorar para abas modulares enterprise conectadas ao backend real: **Visão Geral**, **Ficha Óptica** (dinâmica por categoria), **Estoque & Kardex** (via Estoque V2), **Precificação**, **Dados Fiscais & Tributários**, **Fornecedores & Compras**, **Histórico/Auditoria**. |

---

## 3. O que NÃO EXISTE e será CRIADO

1. **Diagrama Técnico Visual de Medidas Ópticas (SVG Interativo):**
   - Ilustração de armação destacando dinamicamente: Aro A (Largura Horizontal), Aro B (Altura Vertical), DBL/Ponte, ED (Maior Diagonal) e Comprimento da Haste.
2. **Motor de Categoria Dinâmico na Ficha Técnica:**
   - Categoria **Armação / Solar**: exibe medidas A/B/DBL/ED/Haste, material, formato, tipo de aro (fechado, fio de nylon, balgriff), gênero e código de fábrica.
   - Categoria **Lente Oftálmica / Contato**: exibe design, índice de refração (1.50, 1.56, 1.60, 1.67, 1.74), tratamentos (AR, Blue, Fotossensível, Polarizado) e garantia.
   - Demais categorias (Acessórios, Estojos, Limpeza): ficha técnica simplificada sem poluição óptica desnecessária.
3. **Validação Rigorosa de GTIN/EAN:**
   - Formato como `string` preservando zeros à esquerda e cálculo de dígito verificador GS1 (módulo 10).
4. **Isolamento de Dados Fiscais:**
   - Grid claro distinguindo dados fiscais cadastrais (NCM, CEST, Origem) de regras operacionais/tributárias de saída.
5. **Kardex Real Conectado ao Ledger de Estoque V2:**
   - Exibição de histórico auditável de entradas, saídas, vendas e ajustes com data, usuário, filial e documento de origem.

---

## 4. Plano de Fases de Execução

- **Fase 1:** Aprovação do Plano e Alinhamento.
- **Fase 2:** Backend .NET (Entidades `Frame`/`ProductFiscalProfile`, DTOs enriquecidos, `CatalogController` e `StockController`).
- **Fase 3:** Proxy Next.js & Schemas TypeScript (Zod schemas, mappers e DTOs tipados).
- **Fase 4:** Frontend Enterprise (`/cadastros/produtos/[id]/page.tsx` e componentes dedicados: `ProductHeader`, `FrameSpecsCard` com SVG, `LensSpecsCard`, `StockKardexTab`, `FiscalDataTab`, `SuppliersTab`).
- **Fase 5:** Testes Automatizados, Build e Homologação.
