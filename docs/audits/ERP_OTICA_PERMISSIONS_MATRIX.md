# ERP ÓticaSaaS - RBAC & Permissions Matrix

Este documento especifica a matriz de controle de acessos baseada em perfis (RBAC) do **ÓticaSaaS**, assegurando a governança de ações críticas no balcão e retaguarda da ótica.

---

## 1. Mapeamento Granular de Permissões Fiscais e Financeiras

Para evitar perdas financeiras e infrações fiscais, ações que modifiquem o faturamento ou as configurações tributárias são restritas.

| Permissão Específica | Vendedor | Caixa | Financeiro | Gerente | Admin Master |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Visualizar Preço de Custo** | ❌ | ❌ | ✅ | ✅ | ✅ |
| **Alterar Preço de Venda** | ❌ | ❌ | ❌ | ✅ | ✅ |
| **Dar Desconto até o Limite (10%)** | ✅ | ✅ | ❌ | ✅ | ✅ |
| **Dar Desconto Acima do Limite** | ❌ (PIN) | ❌ (PIN) | ❌ | ✅ | ✅ |
| **Alterar Configurações Fiscais/Certificado**| ❌ | ❌ | ❌ | ❌ | ✅ |
| **Reabrir Caixa Fechado** | ❌ | ❌ | ❌ | ✅ (PIN) | ✅ |
| **Fechar Caixa Divergente** | ❌ | ❌ | ❌ | ✅ | ✅ |
| **Importar XML de Notas Fiscais** | ❌ | ❌ | ✅ | ✅ | ✅ |
| **Ajuste Manual de Estoque** | ❌ | ❌ | ❌ | ✅ (Motivo) | ✅ |
| **Cadastrar Receitas / Médicos** | ✅ | ✅ | ❌ | ✅ | ✅ |
| **Cancelar Ordem de Serviço (OS)** | ❌ | ❌ | ❌ | ✅ (Motivo) | ✅ |
| **Exportar Dados de Clientes / Relatórios**| ❌ | ❌ | ✅ | ✅ | ✅ |

*PIN*: O sistema exibe um modal bloqueando a conclusão da ação, exigindo a digitação do PIN/Senha de um usuário com perfil Gerente ou Admin Master. O log de auditoria grava a matrícula do solicitante e do autorizador.

---

## 2. Parâmetros Globais de Rastreabilidade

Qualquer chamada às rotinas do sistema deve preencher e validar os escopos abaixo no JWT/Claims do usuário:
*   `TenantId`: Garante o isolamento estrito de dados do SaaS.
*   `BranchId`: Restringe as permissões e caixas do usuário à filial autorizada de acesso.
*   `UserId`: Vincula a assinatura de criação e modificação de todas as entidades.
*   `TerminalId`: Registra o ponto físico de venda que efetuou a requisição HTTP.

---

## 3. Diretriz de Manutenção por Reversão (Não-Destrutiva)
*   **Proibição de Deleção**: Os perfis Vendedor, Caixa, Financeiro e Gerente não possuem acesso físico ou lógico a comandos `DELETE` em tabelas operacionais.
*   **Controle de Estorno**: A correção de lançamentos errados é feita exclusivamente por lançamentos reversos. Em caso de cancelamento de OS ou devolução de óculos com grau, o sistema gera registros específicos com status `estornado` ou `cancelado`, restabelecendo as parcelas no financeiro e registrando os motivos no log.
