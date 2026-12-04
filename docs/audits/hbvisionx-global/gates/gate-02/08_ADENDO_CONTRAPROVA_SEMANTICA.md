# ADENDO AO GATE GLOBAL 02 — CONTRAPROVA SEMÂNTICA E REFINAMENTO DE ROTAS

**Data de Emissão:** 11/11/2026  
**Sistema:** HBVisionX Enterprise Cloud Edition  
**Finalidade:** Registrar a contraprova técnica e a correção cirúrgica pontual de rotas decorrente da revisão sênior.

---

## 1. Contraprova dos 4 Pontos de Risco Semântico

Em conformidade com a diretriz sênior, foi conduzida uma contraprova direta no código-fonte e controladores para certificar que nenhum item do menu ofereça funcionalidade divergente da prometida:

### 1.1. Pedidos ao laboratório vs Cadastro de laboratórios externos
- **Achado da Contraprova:** A tela `app/(app)/laboratorio/laboratorios-externos/page.tsx` gerencia uma lista mockada de remessas e ordens enviadas a laboratórios (`ExternalLabJob`), com simulação de recebimento. Ela não é um gerenciador transacional de emissão de pedidos de lentes integrado a laboratórios terceirizados.
- **Ação Cirúrgica Aplicada:** Para respeitar o rigor de não enganar o operador com telas parciais/desconectadas, `ordens-pedidos-lab` foi reclassificado como `comingSoon: true`, com a mensagem transparente:
  > *"O fluxo transacional de emissão e envio de pedidos de lentes ao laboratório está em desenvolvimento. Para gerenciar os fornecedores de laboratório, acesse Cadastros > Laboratórios."*

### 1.2. NFC-e e NF-e vs Configurações Fiscais
- **Achado da Contraprova:** As rotas `/settings/fiscal/nfce` e `/settings/fiscal/nfe` são estritamente configuradores de ambiente (Homologação/Produção), numeração, série e contingência. A emissão real de NFC-e ocorre no PDV (`/pdv/nfce`), e a emissão de NF-e a partir de vendas ocorre via `/comercial/vendas`.
- **Ação Cirúrgica Aplicada:** Os rótulos no menu foram ajustados para **"Configuração NFC-e"** e **"Configuração NF-e"**, alinhando precisamente o texto à funcionalidade da tela e eliminando qualquer ambiguidade.

### 1.3. Cancelamentos e Carta de Correção vs Documentos Fiscais
- **Achado da Contraprova:** As operações de Cancelamento (`FiscalDocumentCancelController.cs`) e Carta de Correção (CC-e) são ações contextuais que exigem uma NF-e específica autorizada para serem disparadas. Não existe, no domínio fiscal, um formulário isolado de cancelamento ou CC-e sem um documento pai vinculado.
- **Conclusão:** Manter os itens como `comingSoon: true` com a mensagem indicando que as ações são executadas diretamente dentro do documento fiscal em `/fiscal/documentos` é a decisão semanticamente correta, pois evita abrir uma tela vazia sem contexto de documento.

### 1.4. Central de Documentos Emitidos vs Recebidos (DF-e)
- **Achado da Contraprova:** O backend `FiscalDocumentsController.cs` e a tabela `FiscalDocuments` gerenciam apenas documentos gerados pela ótica (NFC-e modelo 65 e NF-e modelo 55 emitidas). O sistema ainda não implementou o módulo de Manifestação do Destinatário e consulta de DF-e na SEFAZ para documentos recebidos de terceiros (compras/fornecedores).
- **Ação Cirúrgica Aplicada:** `fiscal-xml-recebidos` foi classificado como `comingSoon: true` (*"A manifestação do destinatário e importação automática de NF-e recebidas via webservice SEFAZ está em desenvolvimento"*), e `fiscal-xml-emitidos` permanece apontando para `/fiscal/documentos?tipo=emitidos`.

### 1.5. Aplicação Efetiva de Abas em Relatórios
- **Achado da Contraprova:** Foi validado no código-fonte das páginas `/relatorios/bi/page.tsx` e `/relatorios/laboratorio/page.tsx` que o hook `useSearchParams()` e o estado `activeTab` sincronizam bidirecionalmente a URL. As rotas `/relatorios/bi?tab=filiais`, `/relatorios/bi?tab=metas`, `/relatorios/laboratorio?tab=sla`, `/relatorios/laboratorio?tab=retrabalho` e `/relatorios/laboratorio?tab=mix-optico` abrem imediatamente na aba solicitada e renderizam seus respectivos gráficos e tabelas específicos.

---

## 2. Nova Matriz de Roteamento Atualizada

Com os dois ajustes cirúrgicos (`ordens-pedidos-lab` e `fiscal-xml-recebidos` convertidos para `comingSoon`), a distribuição consolidada dos 203 itens passa a ser:

- **Destinos Navegáveis Ativos:** 169 itens (129 diretos, 10 redirecionados canonicamente, 30 atalhos/abas).
- **Indisponíveis com Graceful Degradation (`comingSoon`):** 27 itens (com modal institucional elegante).
- **Fora de Escopo:** 7 itens (E-commerce).
- **Erros HTTP 404 / Links Quebrados:** **ZERO (0)**.

