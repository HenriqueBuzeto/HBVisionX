# Inventário de Processamento de Dados Pessoais (LGPD Data Inventory)

Este inventário mapeia as bases legais, prazos de retenção e fluxos de transferência de dados pessoais no ERP ÓticasSaaS, atendendo ao artigo 37 da LGPD (Registro das Operações de Tratamento).

---

## 1. Mapa de Operações de Tratamento e Bases Legais

| Finalidade do Tratamento | Dados Utilizados | Base Legal (LGPD) | Justificativa |
| :--- | :--- | :--- | :--- |
| **Cadastro de Clientes e Vendas** | Nome, CPF, Telefone, Endereço, E-mail | **Art. 7º, V - Execução de Contrato** | Necessário para faturar vendas, gerar ordens de serviço e entregar produtos. |
| **Emissão de Notas Fiscais (NFe/NFSe)** | Nome, CPF/CNPJ, Endereço, Valores | **Art. 7º, II - Obrigação Legal ou Regulatória** | Exigência da Receita Federal e Secretarias de Fazenda estaduais/municipais. |
| **Envio de Campanhas de Marketing / CRM** | Nome, E-mail, WhatsApp, SMS | **Art. 7º, I - Consentimento** | Coleta de opt-in explícito através da tabela `CustomerConsent`. |
| **Histórico de Receitas Ópticas** | Dados de Saúde (Grau, Eixo, Adição, Médico) | **Art. 11, II, "g" - Execução de Contrato / Tutela da Saúde** | Registro essencial para a confecção correta de lentes personalizadas encomendadas pelo titular. |
| **Segurança e Prevenção à Fraude** | IP, User Agent, Histórico de Sessões | **Art. 7º, IX - Legítimo Interesse / Prevenção à Fraude** | Proteção da segurança do ambiente multi-tenant e integridade dos dados corporativos. |

---

## 2. Mapa de Retenção de Dados (Data Retention Policy)

| Categoria do Dado | Prazo de Retenção | Base Legal para Retenção | Ação pós-prazo |
| :--- | :--- | :--- | :--- |
| **Dados Cadastrais de Clientes** | 5 anos após a última interação comercial | Art. 206, § 5º do Código Civil (Prescrição de cobrança / responsabilidade civil) | Anonimização ou exclusão definitiva (conforme requisição). |
| **Dados Fiscais e Notas Fiscais** | 5 anos contados do primeiro dia do exercício seguinte | Art. 173 do Código Tributário Nacional (CTN) | Exclusão definitiva de dados pessoais associados (preservando valores para balanço fiscal). |
| **Histórico de Receitas Ópticas** | 5 anos a partir do vencimento da receita | Defesa de direitos em contratos de prestação de serviços ópticos | Anonimização (desvinculação do cliente). |
| **Logs de Sessões e IP** | 6 meses | Art. 15 do Marco Civil da Internet (Lei 12.965/14) | Exclusão definitiva automatizada. |
| **Logs de Auditoria de Segurança** | 2 anos | Legítimo Interesse do Controlador (Prevenção a fraudes e auditoria interna) | Exclusão definitiva. |

---

## 3. Mapa de Operadores e Suboperadores (Data Transfer)

Como plataforma SaaS multi-tenant, o ERP ÓticasSaaS transfere dados para operadores terceiros para viabilizar serviços integrados:

| Suboperador | Função / Serviço | Dados Transferidos | Localização dos Servidores |
| :--- | :--- | :--- | :--- |
| **Asaas** | Gateway de Pagamentos / Pix / Boletos | Nome, CPF/CNPJ, E-mail, Telefone, Valores | Brasil |
| **FocusNFe** | API de Emissão de Documentos Fiscais | Nome, CPF/CNPJ, Endereço, Detalhes dos Itens | Brasil |
| **SMTP / SendGrid** | Envio de Notificações por E-mail | Nome, E-mail | EUA (Cláusulas Contratuais Padrão) |
| **WhatsApp Business API** | Comunicação de Pós-Venda e CRM | Nome, Telefone | EUA / Global |
| **Provedor de Nuvem (Azure/AWS)** | Hospedagem da Infraestrutura e Banco de Dados | Todos os dados da aplicação | Brasil (Região São Paulo) |

---

## 4. Diretrizes para Operação de Exclusão (Right to be Forgotten)

> [!WARNING]
> Ao receber uma requisição de exclusão do titular através do endpoint `DELETE /api/lgpd/forget/{customerId}`:
> 
> 1. **Verificação de Impedimento**: O sistema deve checar se existem obrigações financeiras ou tributárias pendentes (ex: duplicatas a receber em aberto) ou se a última venda ocorreu há menos de 5 anos.
> 2. **Anonimização**: Caso haja impedimento de exclusão total devido a obrigações legais, o sistema deverá anonimizar os dados pessoais (ex: substituir o nome do cliente por `"Cliente Anonimizado - LGPD"`, zerar CPF/E-mail/Telefone) mantendo os registros de venda e movimentações contábeis íntegros para fins fiscais.
