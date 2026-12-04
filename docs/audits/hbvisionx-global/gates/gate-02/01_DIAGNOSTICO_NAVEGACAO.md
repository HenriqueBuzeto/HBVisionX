# GATE GLOBAL 02 — DIAGNÓSTICO TÉCNICO DE NAVEGAÇÃO E ROTAS

**Data de Emissão:** 11/11/2026  
**Sistema:** HBVisionX Enterprise Cloud Edition  
**Escopo:** Auditoria de 203 itens de navegação (196 folhas ativas, excluindo 7 itens do E-commerce fora de escopo).

---

## 1. Visão Geral do Problema de Roteamento

A auditoria diagnóstica global inicial identificou **42 itens com nota 0%**, dos quais:
- **7 itens** pertencem ao módulo **E-commerce**, expressamente mantido fora de escopo operacional neste estágio;
- **35 itens** pertenciam a módulos de gestão empresarial ativos do HBVisionX, gerando risco de links quebrados (HTTP 404), desalinhamento de navegação e confusão operacional.

### Distribuição dos 35 Itens Problemáticos:
1. **Ordens e Laboratório (9 itens):** Apontavam para o prefixo fantasma `/ordens-laboratorio/*` que não possuía rotas no App Router do Next.js. Enquanto isso, o sistema já dispunha de páginas completas implementadas em `/comercial/ordens-servico`, `/comercial/montagem` e `/laboratorio/*`.
2. **Fiscal (13 itens):** Apontavam para o prefixo fantasma `/fiscal/*` (`/fiscal/configuracoes`, `/fiscal/nfe`, `/fiscal/nfce`, `/fiscal/regras-tributarias`, `/fiscal/certificado-digital`, etc.). O sistema já possui o módulo configurador sob `/settings/fiscal/*` e a central de documentos em `/fiscal/documentos`.
3. **Óptica (7 itens):** Apontavam para `/optica/*` sem páginas React construídas no App Router (apenas endpoints de backend no .NET). Clicar nesses itens gerava erro 404.
4. **Ajuda (5 itens):** Apontavam para `/ajuda/*` sem páginas React construídas no App Router. Clicar nesses itens gerava erro 404.
5. **Cadastros > Serviços (1 item):** Apontava para `/cadastros/servicos`, rota não implementada no CRUD genérico nem no App Router.

---

## 2. Inventário dos 35 Itens Auditados

| ID Auditoria | Módulo | Item do Menu | Rota Original (Quebrada/404) | Diagnóstico Arquitetural | Destino / Tratativa Gate 02 |
|---|---|---|---|---|---|
| HBVX-AUD-036 | Cadastros | Serviços | `/cadastros/servicos` | Rota não existente no App Router | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-056 | Óptica | Receitas oftalmológicas | `/optica/receitas` | Backend existe (`PrescriptionsController`), frontend não criado | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-057 | Óptica | Histórico de receitas | `/optica/historico-receitas` | Frontend não criado | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-058 | Óptica | Medidas do cliente | `/optica/medidas-cliente` | Frontend não criado | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-059 | Óptica | Simulação de lentes | `/optica/simulacao-lentes` | Frontend não criado | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-060 | Óptica | Adaptação de lentes | `/optica/adaptacao-lentes` | Frontend não criado | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-061 | Óptica | Garantias | `/optica/garantias` | Frontend não criado | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-062 | Óptica | Retornos | `/optica/retornos` | Frontend não criado | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-063 | Ordens/Lab | Ordens de serviço | `/ordens-laboratorio/ordens-servico` | Rota fantasma; página real existe no Comercial | Re-roteado canonicamente para `/comercial/ordens-servico` |
| HBVX-AUD-064 | Ordens/Lab | Itens da ordem | `/ordens-laboratorio/itens-ordem` | Subfluxo inexistente como página avulsa | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-065 | Ordens/Lab | Pedidos ao laboratório | `/ordens-laboratorio/pedidos-laboratorio` | Rota fantasma; página real de parceiros existe | Re-roteado canonicamente para `/laboratorio/laboratorios-externos` |
| HBVX-AUD-066 | Ordens/Lab | Acompanhamento do laboratório | `/ordens-laboratorio/acompanhamento` | Subfluxo inexistente | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-067 | Ordens/Lab | Status de produção | `/ordens-laboratorio/status-producao` | Rota fantasma; Kanban real existe no Laboratório | Re-roteado canonicamente para `/laboratorio/fila-producao` |
| HBVX-AUD-068 | Ordens/Lab | Fila de montagem | `/ordens-laboratorio/fila-montagem` | Rota fantasma; Bancada real existe no Comercial | Re-roteado canonicamente para `/comercial/montagem` |
| HBVX-AUD-069 | Ordens/Lab | Remessas | `/ordens-laboratorio/remessas` | Subfluxo de malotes ainda não concluído | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-070 | Ordens/Lab | Conferência | `/ordens-laboratorio/conferencia` | Rota fantasma; página real existe no Laboratório | Re-roteado canonicamente para `/laboratorio/conferencia-tecnica` |
| HBVX-AUD-071 | Ordens/Lab | Entregas | `/ordens-laboratorio/entregas` | Subfluxo de retirada em desenvolvimento | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-109 | Fiscal | Configuração fiscal | `/fiscal/configuracoes` | Rota fantasma; página oficial sob `/settings` | Re-roteado canonicamente para `/settings/fiscal` |
| HBVX-AUD-110 | Fiscal | Natureza de operação | `/fiscal/natureza-operacao` | Integrado nas regras tributárias globais | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-111 | Fiscal | CFOP | `/fiscal/cfop` | Tabela nativa em homologação com motor | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-112 | Fiscal | NCM | `/fiscal/ncm` | Consulta IBPT/NCM em homologação | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-113 | Fiscal | Regras tributárias | `/fiscal/regras-tributarias` | Rota fantasma; página oficial sob `/settings` | Re-roteado canonicamente para `/settings/fiscal/tax` |
| HBVX-AUD-114 | Fiscal | NFC-e | `/fiscal/nfce` | Rota fantasma; página oficial sob `/settings` | Re-roteado canonicamente para `/settings/fiscal/nfce` |
| HBVX-AUD-115 | Fiscal | NF-e | `/fiscal/nfe` | Rota fantasma; página oficial sob `/settings` | Re-roteado canonicamente para `/settings/fiscal/nfe` |
| HBVX-AUD-116 | Fiscal | Cancelamentos | `/fiscal/cancelamentos` | Ação contextual dentro do documento fiscal | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-117 | Fiscal | Carta de correção | `/fiscal/carta-correcao` | Ação contextual de CC-e no documento | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-118 | Fiscal | Inutilização | `/fiscal/inutilizacao` | Processo de numeração em desenvolvimento | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-119 | Fiscal | XML emitidos | `/fiscal/xml-emitidos` | Central unificada de documentos fiscais | Re-roteado canonicamente para `/fiscal/documentos?tipo=emitidos` |
| HBVX-AUD-120 | Fiscal | XML recebidos | `/fiscal/xml-recebidos` | Central unificada de documentos fiscais | Re-roteado canonicamente para `/fiscal/documentos?tipo=recebidos` |
| HBVX-AUD-121 | Fiscal | Certificado digital | `/fiscal/certificado-digital` | Rota fantasma; página oficial sob `/settings` | Re-roteado canonicamente para `/settings/fiscal/certificate` |
| HBVX-AUD-199 | Ajuda | Base de conhecimento | `/ajuda/base-conhecimento` | Módulo documental não construído | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-200 | Ajuda | Tutoriais | `/ajuda/tutoriais` | Módulo instrucional não construído | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-201 | Ajuda | Suporte | `/ajuda/suporte` | Módulo de tickets não construído | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-202 | Ajuda | Sobre o sistema | `/ajuda/sobre` | Módulo informativo não construído | Configurado `comingSoon: true` com modal explicativo |
| HBVX-AUD-203 | Ajuda | Versão | `/ajuda/versao` | Changelog não construído | Configurado `comingSoon: true` com modal explicativo |

---

## 3. Padrão Arquitetural Adotado para Solução
Para erradicar qualquer possibilidade de erro HTTP 404 e assegurar conformidade com os princípios Enterprise:
1. **Rotas Canônicas Ativas:** Todos os itens que possuíam funcionalidades prontas, mas apontavam para URLs inexistentes ou duplicadas, foram apontados diretamente para seus endpoints canônicos no App Router do Next.js.
2. **Tratamento Fail-Closed & Graceful Degradation (`comingSoon`):** Para as páginas que ainda não possuem interface React no App Router, o sistema adotou a propriedade nativa `comingSoon: true` e `comingSoonDescription: "..."`. Isso faz com que o item no Sidebar abra um diálogo institucional elegante informando ao operador o status daquela rotina, bloqueando a navegação cega que culminaria em erro 404.
3. **Preservação de Integridade:** Nenhuma rota falsa foi inventada e nenhuma permissão foi rebaixada. O controle `SIDEBAR_PERMISSIONS` continua protegendo as opções com suas respectivas `PermissionKeys`.

