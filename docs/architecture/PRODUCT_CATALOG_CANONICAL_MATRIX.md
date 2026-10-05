# Matriz Funcional Canônica do Catálogo de Produtos (Master Data)

Este documento consolida a arquitetura funcional homologada para os cadastros auxiliares e as entidades canônicas do catálogo de produtos no ERP Ótica SaaS.

---

## 1. Princípios Conceituais do ERP

1. **Separação de Responsabilidades**:
   - **Menu Lateral (Sidebar)**: Administração gerencial e governança completa do cadastro auxiliar (listagem, busca, ativação/inativação, OCC).
   - **Quick Create (`+`) no Produto**: Criação rápida da dimensão sem interrupção do fluxo de cadastro/edição do produto.
   - **Novos vínculos analíticos**: São realizados exclusivamente por IDs canônicos. Relações N:N utilizam suas respectivas tabelas associativas, e campos legados permanecem apenas para compatibilidade histórica durante a transição.
2. **Integridade Analítica**:
   - Essa padronização permite relatórios e métricas de BI precisos por agrupamento de dados (*"Qual marca fatura mais?"*, *"Qual formato tem maior giro?"*, *"Qual linha/tratamento tem maior margem?"*).
3. **Segurança por Dimensão (RBAC)**:
   - Os botões de Quick Create (`+`) respeitam estritamente a permissão específica (`PermissionKey`) da dimensão correspondente, sem autorizações genéricas compartilhadas.
4. **Governança de Dados no Ciclo de Vida**:
   - **Master Data**: Define a linguagem oficial do ERP.
   - **Produto**: Referencia essa linguagem canônica por chaves (`Id`).
   - **Quick Create**: Acelera o trabalho operacional sem criar fontes de dados paralelas ou desordenadas.
   - **Snapshots**: Preservam a fidelidade histórica e comercial utilizada no exato momento da venda / OS.
   - **Relatórios & BI**: Eliminam a dependência de strings livres ou textos digitados de formas diferentes.

---

## 2. Matriz de Mapeamento Funcional

| Informação / Dimensão | Gestão Principal (Sidebar) | Estrutura Canônica no Banco | Papel Funcional |
| :--- | :--- | :--- | :--- |
| **Grupo / Categoria / Subgrupo** | Cadastros $\rightarrow$ Taxonomia Comercial | `ProductCategories` (Árvore Hierárquica) | Categorização mercadológica e relatórios comerciais/gerenciais |
| **Marca** | Cadastros $\rightarrow$ Marcas & Modelos | `ProductBrands` | Identificação de fabricante / marca comercial |
| **Modelo** | Cadastros $\rightarrow$ Marcas & Modelos | `ProductModels` $\rightarrow$ `ProductBrands` | Modelo vinculado obrigatoriamente a uma marca |
| **Coleção** | Cadastros $\rightarrow$ Coleções | `ProductCollections` | Agrupamento sazonal / lançamento |
| **Cor Canônica** | Cadastros $\rightarrow$ Atributos Ópticos | `CatalogColors` | Classificação padronizada para relatórios e filtros |
| **Formato (Shape)** | Cadastros $\rightarrow$ Atributos Ópticos | `FrameShapes` | Formato geométrico da armação (Redondo, Aviador, etc.) |
| **Gênero** | Cadastros $\rightarrow$ Atributos Ópticos | `CatalogGenders` | Classificação de público (Feminino, Masculino, Unissex) |
| **Tipo de Montagem** | Cadastros $\rightarrow$ Atributos Ópticos | `FrameMountTypes` | Estrutura de fixação (Aro Fechado, Fio de Nylon, Três Peças) |
| **Material da Armação** | Cadastros $\rightarrow$ Atributos Ópticos | `FrameMaterials` | Catálogo de matérias-primas (Acetato, Titânio, Metal) |
| **Fabricante de Lente** | Cadastros $\rightarrow$ Catálogo de Lentes | `LensManufacturers` | Laboratório / fabricante da lente oftálmica |
| **Linha de Lente** | Cadastros $\rightarrow$ Catálogo de Lentes | `LensLines` $\rightarrow$ `LensManufacturers` | Linha comercial vinculada ao fabricante |
| **Design de Lente** | Cadastros $\rightarrow$ Catálogo de Lentes | `LensDesigns` | Geometria óptica (Visão Simples, Multifocal, etc.) |
| **Material de Lente** | Cadastros $\rightarrow$ Catálogo de Lentes | `LensMaterials` | Composição da lente (Resina, Policarbonato, Trivex) |
| **Índice de Refração** | Cadastros $\rightarrow$ Catálogo de Lentes | `LensRefractiveIndexes` | Índice óptico do material; influencia espessura e propriedades da lente |
| **Tratamento de Lente** | Cadastros $\rightarrow$ Catálogo de Lentes | `LensTreatments` | Coberturas superficiais (Antirreflexo, Blue UV, Fotossensível) |

---

## 3. Notas Arquiteturais e Precisões Técnicas

- **Taxonomia Comercial vs Dados Fiscais**:
  - `ProductCategories` é puramente mercadológica, operacional e comercial.
  - A conformidade fiscal não depende da taxonomia; continua derivada dos contratos fiscais homologados (`Ncm`, `Cest`, `OriginCode`, `Cfop`, etc.).
- **Topologia de IDs e Associações N:N**:
  - `Product`:
    - `BrandId`
    - `ModelId`
    - `CategoryId`
    - `CollectionId`
  - `Frame` (Armação):
    - `ShapeId`
    - `GenderId`
    - `MountTypeId`
    - `PrimaryColorId`
    - `FrameMaterialAssignments[]` $\rightarrow$ `MaterialId`
  - `Lens` (Lente Oftálmica):
    - `ManufacturerId`
    - `LineId`
    - `DesignId`
    - `MaterialId`
    - `RefractiveIndexId`
    - `LensTreatmentAssignments[]` $\rightarrow$ `TreatmentId`
- **Materiais da Armação (`FrameMaterials` vs `FrameMaterialAssignments`)**:
  - `FrameMaterials` é o catálogo auxiliar gerenciado pelo usuário.
  - `FrameMaterialAssignments` é a tabela associativa N:N entre o produto (armação) e seus múltiplos materiais, transparente para a interface.
- **Cor Canônica vs Código de Cor do Fabricante**:
  - `CatalogColor` representa a cor canônica consolidada (ex: Dourado, Preto Fosco, Tartaruga) para filtros e relatórios unificados.
  - `ColorManufacturerCode` (ex: `001`, `5152`, `W0365`) permanece como atributo específico da armação para fidelidade ao catálogo da marca.
- **Catálogo de Lentes Completo**:
  - Lentes oftálmicas possuem uma cadeia canônica rica que inclui não apenas Fabricante/Linha/Design/Material, mas também **Índices de Refração** e **Tratamentos**, ambos gerenciados no Master Data.
