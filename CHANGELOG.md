# Changelog

Todas as alterações notáveis neste projeto serão documentadas neste arquivo.

O formato é baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.0.0/),
e este projeto adere ao [Versionamento Semântico](https://semver.org/lang/pt-BR/).

---

## [0.0.1] — Internal UAT (05/10/2026)

### Status
Preparado para homologação e testes internos com equipe da loja (Internal UAT / Staging). Não publicado em produção.

### Added
- **Catálogo & Master Data**: Entidades ricas de armações, lentes, tratamentos, materiais, índices de refração, marcas, modelos e múltiplos códigos de barras / GTIN com isolamento por tenant.
- **Módulo Comercial & PDV**: Fluxo completo de venda balcão, orçamentos, crediário próprio, múltiplos pagamentos, sangria/suprimento e sessão de caixa controlada.
- **Ordem de Serviço Óptica (OS)**: Gestão de prescrição óptica (longe/perto, DP/DNP, esférico, cilíndrico, eixo, adição), especificações de laboratório e linha do tempo de produção.
- **Motor de Estoque V2**: Modelo append-only de ledger com saldos consolidados por filial/armazém, reservas dinâmicas e auditoria de movimentações.
- **Compras & Fornecedores**: Recepção de compras, importação de NF-e (XML), rateio de custos e conciliação de compras.
- **Financeiro & DRE**: Contas a pagar e receber, fluxo de caixa consolidado, conciliação bancária/adquirente e bases de DRE contábil/gerencial com travas de competência.
- **Permissões Enterprise (RBAC)**: 153 permissões canônicas catalogadas com verificação determinística de escopo e política.
- **Centrais Analíticas (Reporting)**: 7 centrais de BI com suporte a ActiveReportsJS (Comercial, Estoque, Financeiro, Clientes, Governança, Gestão & BI, Laboratório) cobrindo 40 domínios homologados e 2 implementados.

### Changed
- **Repository Reorganization**: Segregação de responsabilidades entre scripts operacionais (`scripts/`), conhecimento canônico (`docs/`) e arquivos históricos isolados (`docs/archive/`).
- **Design System & Reporting UX**: Padronização visual premium com navegação em abas, drill-downs modais, exportação e estados de loading/error resilientes.
- **Release Identity**: Exibição da versão canônica `0.0.1` e selo de ambiente `HOMOLOGAÇÃO` no rodapé da aplicação.

### Security
- **Seed Policy Hardening**: Implementação de *Hard Deny* fail-safe bloqueando completamente demo seeds em ambiente de Produção, com opt-in explícito em Staging.
- **Auth & Debug Endpoints**: Remoção de bypasses de autenticação em rotas de estoque/caixa e restrição estrita de endpoints de depuração (`GetHash`, `FixMigration`) ao ambiente de Desenvolvimento.
- **CORS & Secrets Protection**: Allowlist dinâmica para origens de homologação/produção e expurgo total de arquivos locais `.env*` do índice Git.

### Known Limitations
- **Fiscal**: Módulo e relatórios fiscais adiados por escopo deliberado (`DEFERRED_BY_SCOPE`) para fases posteriores.
- **Relatório de Orçamentos (Domínio 7)**: Frontend implementado; validação da métrica econômica de conversão em refinamento.
- **Relatório de Inventário Físico vs Contábil (Domínio 16)**: Frontend implementado; consolidação financeira de divergências pendente de encerramento contábil.
