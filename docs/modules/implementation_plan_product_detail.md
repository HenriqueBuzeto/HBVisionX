# DIAGNÓSTICO E PLANO DE IMPLEMENTAÇÃO: EVOLUÇÃO ENTERPRISE — CADASTRO DE PRODUTOS (DETALHES)

## 1. Sumário Executivo & Diagnóstico (Fase 0)

### 1.1 Escopo e Limites Rigorosos
* **Página Alvo**: `Cadastro > Produtos > Detalhes` (`/cadastros/produtos/[id]`) e seus submódulos associados de edição/criação especializada.
* **Página Preservada (NÃO TOCAR)**: `Cadastro > Produtos > Produtos` (Listagem em [`app/(app)/cadastros/produtos/page.tsx`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/%28app%29/cadastros/produtos/page.tsx)) está homologada e aprovada.
* **Diretriz de Design**: Não clonar o layout visual da B15. Utilizar as telas de referência estritamente para requisitos de domínio óptico e regras de negócio, mantendo o Design System refinado do ERP Ótica SaaS.

---

## 2. Matriz de Diagnóstico e GAPs

| Área / Domínio | O que EXISTE e está CORRETO | O que EXISTE mas PRECISA EVOLUIR | O que NÃO EXISTE e deve ser CRIADO |
| :--- | :--- | :--- | :--- |
| **Backend Model** | `Product`, `Frame`, `Lens`, `ProductBarcode`, `ProductFiscalProfile`, `StockBalance`, `StockMovement`. | `Frame.cs` possui `Bridge`, `Temple`, `EyeSize`, mas faltam `MeasureB` (altura vertical) e `Ed` (diagonal efetiva) para alinhar 100% com `ServiceOrderFrame` (`MeasureA`, `MeasureB`, `Dbl`, `Ed`, `TempleLength`). `ProductFiscalProfile` precisa de `Cest`, `OrigemMercadoria` e `CstCsosnPadrao`. | `ProductDetailDto` e endpoints enriquecidos que retornam agregação completa (Produto + Óptica + Tributação + Saldos Estoque V2 + Fornecedores vinculados). |
| **Backend Endpoints** | `CatalogController.cs` com CRUDs parciais e endpoints para `/api/catalog/products`, `/api/catalog/frames`, `/api/catalog/lenses`. | `GetProductById` retorna DTO simples que não inclui barcodes secundários, perfil fiscal detalhado, ou saldo consolidado por filial. | Endpoint de Auditoria/Kardex do produto conectado ao Ledger de Estoque V2 (`/api/stock/movements?productId=...`). |
| **BFF / Proxy Next.js** | Rotas [`/app/api/cadastros/produtos/[id]/route.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/api/cadastros/produtos/%5Bid%5D/route.ts) e [`route.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/api/cadastros/produtos/route.ts). | Mapeador `BackendProductDto` descarta campos ópticos avançados e detalhes fiscais na serialização. | Schemas Zod completos e tipagem TypeScript Enterprise para Armação, Lente de Contato, Lente Oftálmica, Acessórios e Serviços. |
| **Frontend Detalhes** | Layout básico de abas em [`app/(app)/cadastros/produtos/[id]/page.tsx`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/%28app%29/cadastros/produtos/%5Bid%5D/page.tsx). | Simula movimentação de estoque com mutação local (`record.data.estoque.estoqueAtual + qty`) em vez de chamar a API real de Estoque V2. | **Schema Visual Técnico de Armação (SVG)** interativo (Aro A, Ponte DBL, Haste, Diagonal ED, Altura B); **Painel Óptico de Lente**; **Aba Fiscal Segregada** (Classificação permanente vs Regras tributárias); **Kardex Real Multi-filial**. |
| **Validações & GS1** | Validação básica de campos obrigatórios. | Código de barras tratado pontualmente. | Validação estrita de GTIN/EAN com dígito verificador GS1 preservando zeros à esquerda (tipo `string`), bloqueio de mutação direta de saldo. |

---

## 3. Arquitetura Técnica & Especificação de Domínio

### 3.1 Entidades Ópticas e Mapeamento de Medidas
A entidade `Frame` e as Ordens de Serviço Ópticas compartilham a mesma padronização dimensional ISO/ABNT para armações:
* **Aro (Measure A / EyeSize)**: Largura horizontal máxima da lente (ex: 52mm a 58mm).
* **Ponte (DBL / Bridge)**: Distância entre lentes (ex: 16mm a 20mm).
* **Haste (TempleLength / Temple)**: Comprimento da haste (ex: 135mm a 145mm).
* **Altura Vertical (Measure B)**: Altura vertical da caixa da armação (fundamental para lentes multifocais e progressivas, ex: 38mm a 44mm).
* **Diagonal Maior (ED - Effective Diameter)**: Diagonal máxima da lente montada (determina o diâmetro mínimo do bloco da lente).

### 3.2 Validação de GTIN/EAN (GS1)
* Armazenamento obrigatório como `string` (suportando GTIN-8, GTIN-12, GTIN-13, GTIN-14).
* Validação de dígito verificador GS1 (Módulo 10 com pesos alternados 3 e 1).
* Tratamento de múltiplos códigos de barras (Primário + Secundários/Embalagens).

### 3.3 Estoque V2 & Imutabilidade de Saldo
* **Regra Inegociável**: O saldo de estoque (`StockBalance`) não pode ser alterado diretamente no cadastro do produto.
* A aba de Estoque no Detalhe do Produto apresentará:
  1. Visão consolidada de saldo físico, reservado e disponível por Filial/Local.
  2. Histórico transacional (Kardex / Ledger de `StockMovement`) via chamada a `/api/stock/movements`.
  3. Botão de ação "Ajuste de Estoque" que abre modal/fluxo canônico de ajuste (`StockAdjustment`), respeitando a permissão `stock.adjustment.create`.

### 3.4 Aba Fiscal Segregada
* **Identificação / Classificação Fiscal do Produto (Permanente)**:
  * NCM (Nomenclatura Comum do Mercosul - 8 dígitos)
  * CEST (Código Especificador da Substituição Tributária - 7 dígitos)
  * Origem da Mercadoria (0 = Nacional, 1 = Importação Direta, 2 = Estrangeira Adquirida Mercado Interno, etc.)
  * Código de Benefício Fiscal (cBenef)
  * Ex-TIPI (quando aplicável)
* **Parâmetros Tributários Operacionais**:
  * Regime Tributário Padrão / Perfil Fiscal vinculado
  * CFOP Padrão (Entrada / Saída Estadual / Interestadual)
  * CST / CSOSN padrão sugerido

---

## 4. Plano de Execução em Fases

```mermaid
graph TD
    A[Fase 1: Aprovação do Plano] --> B[Fase 2: Backend Core & DTOs]
    B --> C[Fase 3: BFF & Proxies Next.js]
    C --> D[Fase 4: Frontend UI/UX & Componentes de Domínio]
    D --> E[Fase 5: Integração, Testes & Homologação]
```

### Fase 2: Backend Core & DTOs (.NET 9)
1. Atualizar [`Frame.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/Frame.cs) com `MeasureB` e `Ed` (mantendo compatibilidade com `EyeSize`, `Bridge`, `Temple`).
2. Atualizar [`ProductFiscalProfile.cs`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Domain/Entities/ProductFiscalProfile.cs) com `Cest`, `OrigemMercadoria`, `CstCsosnDefault`.
3. Criar `ProductDetailDto` e refatorar `CatalogController.cs` para responder em `/api/catalog/products/{id}/detail` agregando Dados Básicos, Óptica (Armação/Lente), Códigos de Barras, Dados Fiscais, Fornecedores e Saldos de Estoque por Filial.
4. Adicionar helper de validação de GTIN GS1 no Domain.

### Fase 3: BFF & Mapeamento Next.js
1. Atualizar [`features/registry/entities/produtos/types.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/registry/entities/produtos/types.ts) e [`schemas.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/features/registry/entities/produtos/schemas.ts) para refletir o schema óptico e fiscal completo.
2. Atualizar rotas proxy [`app/api/cadastros/produtos/[id]/route.ts`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/api/cadastros/produtos/%5Bid%5D/route.ts) para suportar os payloads especializados.

### Fase 4: Frontend UI/UX & Componentes de Domínio Óptico
1. **Componente de Esquema Técnico de Armação (SVG)**:
   * Ilustração vetorial com cotas interativas (Aro A, Ponte DBL, Haste, Altura B, Diagonal ED).
   * Destaque dinâmico dos valores e feedback visual de proporção.
2. **Componente de Especificações Ópticas de Lente**:
   * Grade de índices de refração (1.50, 1.56, 1.60, 1.67, 1.74), tratamentos (AR, Blue, Fotossensível, Polarizado).
3. **Painel de Estoque Multi-filial & Kardex Integrado**:
   * Tabela de saldos por filial com status (Disponível, Reservado, Em Trânsito).
   * Aba de Histórico de Movimentações conectada ao Ledger real.
4. **Painel Fiscal Separado**:
   * Grid claro com NCM, CEST, Origem da Mercadoria e CFOPs.
5. **Multi-códigos de Barras & GTIN**:
   * Gerenciador de múltiplos códigos EAN com indicação do principal.
6. **Refatoração Completa da Página de Detalhes**:
   * [`app/(app)/cadastros/produtos/[id]/page.tsx`](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/app/%28app%29/cadastros/produtos/%5Bid%5D/page.tsx) com visual premium, cabeçalho de status, badges de categoria e ações baseadas em permissão.

### Fase 5: Validação, Testes e Homologação
1. Teste de compilação .NET e execução da suíte de testes backend.
2. Teste de build frontend Next.js (`npm run build` / lint).
3. Homologação do fluxo completo no navegador.
