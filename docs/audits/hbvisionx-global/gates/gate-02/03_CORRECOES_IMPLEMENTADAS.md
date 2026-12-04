# GATE GLOBAL 02 — CORREÇÕES IMPLEMENTADAS DE NAVEGAÇÃO E ROTAS

**Data:** 11/11/2026  
**Sistema:** HBVisionX Enterprise Cloud Edition  
**Arquivo Principal Modificado:** `components/layout/Sidebar.tsx`  
**Status do Typecheck:** APROVADO (`tsc --noEmit` zero erros)  
**Status dos Testes:** APROVADO (107/107 testes Vitest PASS)

---

## 1. Resumo das Modificações Realizadas

No Gate Global 02, o arquivo `components/layout/Sidebar.tsx` foi atualizado para normalizar todos os 196 itens de navegação ativos (excluindo os 7 itens do E-commerce), eliminando 100% dos links quebrados (404) e vinculando os fluxos existentes às suas rotas canônicas reais.

### Principais Ações de Engenharia:
1. **Re-roteamento Canônico de Páginas Existentes:**
   - 12 itens que apontavam para rotas inexistentes (`/ordens-laboratorio/*` e `/fiscal/*`) foram re-apontados para as páginas reais já desenvolvidas em `/comercial/*`, `/laboratorio/*`, `/settings/fiscal/*` e `/fiscal/documentos`.
2. **Implementação de Fail-Closed e Graceful Degradation (`comingSoon`):**
   - 23 itens que não possuem páginas frontend implementadas (módulos Óptica e Ajuda, subfluxos de malotes/retiradas em Ordens, ações contextuais em Fiscal e serviços avulsos em Cadastros) receberam a flag nativa `comingSoon: true` e `comingSoonDescription: "..."`.
   - Isso garante que o usuário visualize a intenção funcional no menu sem sofrer redirecionamentos para telas de erro HTTP 404, disparando o diálogo institucional do Design System.

---

## 2. Detalhamento por Módulo

### 2.1. Módulo: Ordens e Laboratório (9 itens)
- `ordens-os` (Ordens de serviço):
  - **De:** `href: "/ordens-laboratorio/ordens-servico"`
  - **Para:** `href: "/comercial/ordens-servico"`
- `ordens-status` (Fila de produção Kanban):
  - **De:** `href: "/ordens-laboratorio/status-producao"`
  - **Para:** `href: "/laboratorio/fila-producao"`
- `ordens-fila` (Bancada de montagem):
  - **De:** `href: "/ordens-laboratorio/fila-montagem"`
  - **Para:** `href: "/comercial/montagem"`
- `ordens-conferencia` (Conferência técnica):
  - **De:** `href: "/ordens-laboratorio/conferencia"`
  - **Para:** `href: "/laboratorio/conferencia-tecnica"`
- `ordens-pedidos-lab` (Laboratórios parceiros):
  - **De:** `href: "/ordens-laboratorio/pedidos-laboratorio"`
  - **Para:** `href: "/laboratorio/laboratorios-externos"`
- `ordens-itens` (Itens da ordem):
  - **Tratativa:** `comingSoon: true` ("A visualização desagregada de componentes por lote está em desenvolvimento.")
- `ordens-acompanhamento` (Acompanhamento do laboratório):
  - **Tratativa:** `comingSoon: true` ("O portal de tracking em tempo real de parceiros externos está em homologação.")
- `ordens-remessas` (Remessas):
  - **Tratativa:** `comingSoon: true` ("O controle de malotes, romaneios e remessas para laboratórios terceirizados será liberado em breve.")
- `ordens-entregas` (Entregas):
  - **Tratativa:** `comingSoon: true` ("O módulo de protocolo de entrega e conferência de retirada pelo cliente está em desenvolvimento.")

### 2.2. Módulo: Fiscal (13 itens)
- `fiscal-configuracao` (Configuração fiscal):
  - **De:** `href: "/fiscal/configuracoes"`
  - **Para:** `href: "/settings/fiscal"`
- `fiscal-certificado` (Certificado digital):
  - **De:** `href: "/fiscal/certificado-digital"`
  - **Para:** `href: "/settings/fiscal/certificate"`
- `fiscal-nfce` (Emissão & Regras NFC-e):
  - **De:** `href: "/fiscal/nfce"`
  - **Para:** `href: "/settings/fiscal/nfce"`
- `fiscal-nfe` (Emissão & Regras NF-e):
  - **De:** `href: "/fiscal/nfe"`
  - **Para:** `href: "/settings/fiscal/nfe"`
- `fiscal-regras` (Regras tributárias & Alíquotas):
  - **De:** `href: "/fiscal/regras-tributarias"`
  - **Para:** `href: "/settings/fiscal/tax"`
- `fiscal-xml-emitidos` (Documentos & XMLs Emitidos):
  - **De:** `href: "/fiscal/xml-emitidos"`
  - **Para:** `href: "/fiscal/documentos?tipo=emitidos"`
- `fiscal-xml-recebidos` (Documentos & XMLs Recebidos):
  - **De:** `href: "/fiscal/xml-recebidos"`
  - **Para:** `href: "/fiscal/documentos?tipo=recebidos"`
- `fiscal-natureza` (Natureza de operação):
  - **Tratativa:** `comingSoon: true` ("O catálogo centralizado de naturezas de operação (CFOP/CST) está integrado nas Regras Tributárias e terá tela independente em breve.")
- `fiscal-cfop` (Tabela CFOP):
  - **Tratativa:** `comingSoon: true` ("A tabela e validação de CFOPs está em homologação com o motor tributário nacional.")
- `fiscal-ncm` (Classificação NCM):
  - **Tratativa:** `comingSoon: true` ("A consulta e atualização automática da tabela IBPT/NCM será disponibilizada em breve.")
- `fiscal-cancelamentos` (Cancelamentos):
  - **Tratativa:** `comingSoon: true` ("O cancelamento de NF-e/NFC-e é realizado diretamente nos detalhes do documento em 'Documentos Fiscais'.")
- `fiscal-carta-correcao` (Carta de correção):
  - **Tratativa:** `comingSoon: true` ("A emissão de CC-e é executada diretamente através do menu de ações do documento autorizado em 'Documentos Fiscais'.")
- `fiscal-inutilizacao` (Inutilização):
  - **Tratativa:** `comingSoon: true` ("O processo de inutilização de numeração e quebra de sequência fiscal está em desenvolvimento.")

### 2.3. Módulo: Óptica (7 itens)
Todos os 7 itens configurados com `comingSoon: true` com descrições específicas de domínio:
- `optica-receitas`: "O módulo clínico de prescrições e receitas oftalmológicas está em fase de homologação."
- `optica-historico-receitas`: "A evolução histórica e comparativo refrativo do paciente está em desenvolvimento."
- `optica-medidas-cliente`: "O registro de DNP, altura de montagem e parâmetros pupilométricos será liberado em breve."
- `optica-simulacao-lentes`: "O simulador 3D de espessuras, diâmetros e tratamentos está em desenvolvimento."
- `optica-adaptacao-lentes`: "O protocolo clínico de adaptação de multifocais e lentes de contato está em homologação."
- `optica-garantias`: "A gestão de certificados de autenticidade e garantias ópticas será disponibilizada em breve."
- `optica-retornos`: "O agendamento e controle de revisões refrativas periódicas está em desenvolvimento."

### 2.4. Módulo: Ajuda (5 itens)
Todos os 5 itens configurados com `comingSoon: true`:
- `ajuda-base-conhecimento`: "A central de artigos e manuais operacionais do HBVisionX está em construção."
- `ajuda-tutoriais`: "Os vídeos explicativos de onboarding e rotinas diárias serão publicados em breve."
- `ajuda-suporte`: "O canal de atendimento integrado via ticket e chat corporativo está em desenvolvimento."
- `ajuda-sobre`: "HBVisionX Enterprise Cloud Edition — Gestão Especializada para Redes de Óticas."
- `ajuda-versao`: "Release atual: v2.1.0-enterprise. O changelog completo estará disponível nesta seção."

### 2.5. Módulo: Cadastros > Serviços (1 item)
- `cadastros-servicos`:
  - **Tratativa:** `comingSoon: true` ("O catálogo e gestão de ordens de serviços ópticos avulsos está em fase de homologação.")

---

## 3. Segurança e Permissões

Todas as chaves em `SIDEBAR_PERMISSIONS` foram integralmente preservadas. Nenhum privilégio foi burlado e nenhuma checagem foi enfraquecida:
- O usuário que não tiver a permissão canônica associada (`os.view`, `fiscal.settings.manage`, `fiscal.documents.view`, etc.) continua impedido de visualizar ou acessar o item, respeitando estritamente o princípio do menor privilégio.

