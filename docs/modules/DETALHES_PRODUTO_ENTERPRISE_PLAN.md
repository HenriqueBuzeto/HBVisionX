# Relatório de Auditoria e Plano de Implementação — Detalhes do Produto (Enterprise)

## 1. Diagnóstico e Matriz de Gaps

| Domínio | Estado Atual no Repositório | Necessidade Enterprise | Ação Planejada |
| :--- | :--- | :--- | :--- |
| **Identificação & Códigos de Barras** | Suporta múltiplos códigos em `ProductBarcode`, mas tela de detalhes não exibe grid de múltiplos códigos/GTINs com validação GS1. | GTINs preservando zeros à esquerda (string), validação de dígito verificador e múltiplos códigos vinculados. | Adicionar suporte completo no payload do DTO e componente visual de códigos adicionais. |
| **Especificações Técnicas Ópticas** | Entidades `Frame` e `Lens` existem separadamente. `Frame` possui `Bridge`, `Temple`, `EyeSize`, mas faltam `MeasureB` e `Ed`. | Alinhamento total com `ServiceOrderFrame` (`MeasureA`, `MeasureB`, `Dbl`, `Ed`, `TempleLength`) + diagrama visual das medidas ópticas (A, B, DBL, ED, Haste). | Evoluir `Frame.cs`, enriquecer o DTO e renderizar diagrama interativo SVG para Armações/Solares. Para Lentes: tratamentos, índice de refração, diâmetro e garantia. |
| **Estoque e Rastreabilidade** | `Product` possui flags de controle, mas a tela de detalhes atualmente usava mocks ou chamadas desconectadas do Ledger V2. | Proibição de mutação direta de saldo. Exibição de saldos por filial (`StockBalance`) e histórico de movimentações (Kardex) via Estoque V2. | Integrar com endpoints do backend para consulta de saldos reais multi-filial e histórico auditável de movimentações. |
| **Dados Fiscais** | `ProductFiscalProfile` possui `Ncm`, `CfopSaidaInterna`. | Separação estrita entre cadastro estrutural do produto (NCM, CEST, Origem) e regras tributárias operacionais, sem poluição da visão geral. | Criar aba/seção fiscal organizada com validação de formato e integração ao DTO. |
| **Fornecedores & Compras** | Entidade `Supplier` existe no domínio. | Visualização dos fornecedores vinculados, código do fabricante e histórico de aquisições/custos. | Vincular fornecedores ao DTO detalhado e expor na interface. |
| **Controle de Acesso (RBAC) e OCC** | Catálogo canônico de permissões (`products.view`, `products.edit`, `stock.view`, `stock.cost.view`, etc.) e controle de concorrência com `RowVersion`. | Blindagem de visibilidade (ex: ocultar custo sem `stock.cost.view`) e envio de `rowVersion` para atualização segura. | Implementar guards de permissão por componente e preservar headers/payloads OCC. |

---

## 2. Plano de Execução por Fases

### Fase 1: Backend (.NET Core)
1. **Domain & Entidades**:
   - Ajustar `Frame.cs` para suportar `MeasureB` e `Ed` (com migração EF Core caso necessário ou mapeamento seguro).
   - Enriquecer `ProductFiscalProfile.cs` com campos complementares (`Cest`, `OrigemMercadoria`).
2. **DTOs & Controllers**:
   - Criar `ProductDetailDto` completo no `CatalogController.cs`, trazendo:
     - Dados mestres (`Product`, Marca, Categoria, Coleção).
     - Detalhes específicos de `Frame` ou `Lens` se aplicável.
     - Lista de códigos de barra (`Barcodes`).
     - Perfil fiscal (`FiscalProfile`).
     - Saldos de estoque por filial (`StockBalances`).
     - Fornecedor(es) vinculado(s).
   - Atualizar endpoints de leitura (`GET /api/catalog/products/{id}`) e persistência (`PUT /api/catalog/products/{id}`).

### Fase 2: Camada de Integração Frontend (Next.js Proxy & Types)
1. **Types & Schemas**:
   - Atualizar tipagem em `features/registry/entities/produtos/types.ts` e validações em `schemas.ts`.
2. **Rotas de API**:
   - Ajustar `app/api/cadastros/produtos/[id]/route.ts` para repassar e receber o payload completo sem perdas.

### Fase 3: Interface do Usuário (`/cadastros/produtos/[id]`)
1. **Header & Badges**:
   - Status, SKU, Categoria, Tipo, Código de Barras Principal e ações com permissão (`products.edit`, `products.delete`).
2. **Abas / Seções Especializadas**:
   - **Visão Geral**: Dados cadastrais, precificação (com proteção `stock.cost.view`), dimensões e atributos gerais.
   - **Ficha Técnica Óptica**:
     - *Armações/Solares*: Medidas com ilustração técnica SVG (Aro A, Ponte DBL, Haste, Altura B, Maior Diagonal ED), Material, Formato, Gênero, Código do Fabricante.
     - *Lentes*: Tipo de lente, Índice de Refração, Material, Tratamentos (Anti-reflexo, Fotossensível, Filtro Azul, Polarizado) e Garantia.
   - **Estoque & Filiais**: Tabela de saldos por localização e link/extrato de movimentações via Estoque V2.
   - **Fiscal**: NCM, CEST, Origem da Mercadoria, CFOP padrão de saída.
   - **Fornecedores & Histórico**: Vínculos de fornecimento e metadados de auditoria (`CreatedAt`, `UpdatedAt`, `CreatedBy`).

---

## 3. Validação e Testes
- Build do backend `.NET` sem warnings ou quebras.
- Testes unitários/integração do endpoint de catálogo.
- Typecheck do Next.js (`npm run build` ou `tsc`).
