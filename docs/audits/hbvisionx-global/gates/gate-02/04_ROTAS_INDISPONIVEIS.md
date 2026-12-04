# GATE GLOBAL 02 — ROTAS INDISPONÍVEIS E TRATATIVA FAIL-CLOSED (COMING SOON)

**Data:** 11/11/2026  
**Sistema:** HBVisionX Enterprise Cloud Edition  
**Diretriz Arquitetural:** Zero 404, Transparência de Roadmap e Fail-Closed UX.

---

## 1. Visão Geral das Rotas Indisponíveis

No HBVisionX, o tratamento de funcionalidades em desenvolvimento ou em fase de homologação segue o padrão Enterprise de **Graceful Degradation**:
- O item permanece visível no menu se o usuário possuir a permissão adequada (ou se for público do sistema, como Ajuda);
- Ao clicar, em vez de disparar uma navegação que resultaria em tela em branco ou erro HTTP 404, o sistema aciona um diálogo institucional (`Dialog` do Radix UI) com o título do recurso e a justificativa clara do estado atual de entrega;
- O estilo visual do item recebe `opacity-60` e um indicador visual elegante, informando previamente a indisponibilidade imediata da rota.

---

## 2. Relação Completa dos 25 Itens Indisponíveis (`comingSoon`)

| ID Auditoria | Módulo | Item do Menu | Justificativa Arquitetural & Funcional | Mensagem Exibida ao Usuário |
|---|---|---|---|---|
| HBVX-AUD-009 | Cadastros | Empresas conveniadas | Dependente do modelo N:N de parcerias corporativas | Cadastro de empresas vinculadas a convênios será liberado em breve. |
| HBVX-AUD-010 | Cadastros | Dependentes | Dependente da árvore genealógica de clientes | Gestão de dependentes por cliente será liberada em breve. |
| HBVX-AUD-036 | Cadastros | Serviços | Não implementado no CRUD genérico de entidades | O catálogo e gestão de ordens de serviços ópticos avulsos está em fase de homologação. |
| HBVX-AUD-056 | Óptica | Receitas oftalmológicas | Backend existe no .NET, frontend App Router não construído | O módulo clínico de prescrições e receitas oftalmológicas está em fase de homologação. |
| HBVX-AUD-057 | Óptica | Histórico de receitas | Subfluxo de histórico clínico em desenvolvimento | A evolução histórica e comparativo refrativo do paciente está em desenvolvimento. |
| HBVX-AUD-058 | Óptica | Medidas do cliente | Parâmetros de pupilometria e altura em modelagem | O registro de DNP, altura de montagem e parâmetros pupilométricos será liberado em breve. |
| HBVX-AUD-059 | Óptica | Simulação de lentes | Calculadora física de espessuras em modelagem | O simulador 3D de espessuras, diâmetros e tratamentos está em desenvolvimento. |
| HBVX-AUD-060 | Óptica | Adaptação de lentes | Protocolo pós-venda refrativo em homologação | O protocolo clínico de adaptação de multifocais e lentes de contato está em homologação. |
| HBVX-AUD-061 | Óptica | Garantias | Gestão de laudos de quebra e garantia óptica em desenvolvimento | A gestão de certificados de autenticidade e garantias ópticas será disponibilizada em breve. |
| HBVX-AUD-062 | Óptica | Retornos | Agendamento refrativo integrado ao calendário | O agendamento e controle de revisões refrativas periódicas está em desenvolvimento. |
| HBVX-AUD-064 | Ordens/Lab | Itens da ordem | Visão desagregada por lote ainda não possui rota avulsa | A visualização desagregada de componentes por lote está em desenvolvimento. |
| HBVX-AUD-066 | Ordens/Lab | Acompanhamento do laboratório | Integração EDI/API com laboratórios parceiros | O portal de tracking em tempo real de parceiros externos está em homologação. |
| HBVX-AUD-069 | Ordens/Lab | Remessas | Módulo de malotes e romaneios em desenvolvimento | O controle de malotes, romaneios e remessas para laboratórios terceirizados será liberado em breve. |
| HBVX-AUD-071 | Ordens/Lab | Entregas | Protocolo de retirada na loja pelo cliente | O módulo de protocolo de entrega e conferência de retirada pelo cliente está em desenvolvimento. |
| HBVX-AUD-110 | Fiscal | Natureza de operação | Configuração suportada internamente em Regras Tributárias | O catálogo centralizado de naturezas de operação (CFOP/CST) está integrado nas Regras Tributárias e terá tela independente em breve. |
| HBVX-AUD-111 | Fiscal | CFOP | Tabela de CFOPs gerenciada pelo motor tributário | A tabela e validação de CFOPs está em homologação com o motor tributário nacional. |
| HBVX-AUD-112 | Fiscal | NCM | Tabela de alíquotas IBPT em integração com webservice | A consulta e atualização automática da tabela IBPT/NCM será disponibilizada em breve. |
| HBVX-AUD-116 | Fiscal | Cancelamentos | Ação executada como modal dentro de Documentos Fiscais | O cancelamento de NF-e/NFC-e é realizado diretamente nos detalhes do documento em 'Documentos Fiscais'. |
| HBVX-AUD-117 | Fiscal | Carta de correção | Ação executada como modal dentro de Documentos Fiscais | A emissão de CC-e é executada diretamente através do menu de ações do documento autorizado em 'Documentos Fiscais'. |
| HBVX-AUD-118 | Fiscal | Inutilização | Rotina de quebra de sequência em desenvolvimento | O processo de inutilização de numeração e quebra de sequência fiscal está em desenvolvimento. |
| HBVX-AUD-199 | Ajuda | Base de conhecimento | Central de manuais e artigos não construída | A central de artigos e manuais operacionais do HBVisionX está em construção. |
| HBVX-AUD-200 | Ajuda | Tutoriais | Vídeos de treinamento e onboarding em produção | Os vídeos explicativos de onboarding e rotinas diárias serão publicados em breve. |
| HBVX-AUD-201 | Ajuda | Suporte | Central de tickets e atendimento ao franqueado | O canal de atendimento integrado via ticket e chat corporativo está em desenvolvimento. |
| HBVX-AUD-202 | Ajuda | Sobre o sistema | Dados da release corporativa | HBVisionX Enterprise Cloud Edition — Gestão Especializada para Redes de Óticas. |
| HBVX-AUD-203 | Ajuda | Versão | Histórico de releases e changelog corporativo | Release atual: v2.1.0-enterprise. O changelog completo estará disponível nesta seção. |

---

## 3. Benefícios de Governança
- **Eliminação de 404s:** Operadores e franqueados não se deparam com erros de roteamento desordenados.
- **Transparência de Escopo:** Equipes de suporte e treinamento sabem exatamente quais funcionalidades estão ativas e quais estão em homologação.
- **Segurança de Dados:** Impede acessos involuntários a telas em estado rascunho ou sem autenticação/autorização finalizada.

