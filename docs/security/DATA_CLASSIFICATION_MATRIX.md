# Matriz de Classificação de Dados (Data Classification Matrix)

Esta matriz define a classificação de segurança e privacidade de todos os tipos de dados armazenados no banco de dados e nos sistemas do ERP ÓticasSaaS, em conformidade com a LGPD.

---

## Níveis de Classificação

Para fins de segurança e conformidade, os dados são classificados em 4 níveis:

* **Pública**: Dados que podem ser divulgados publicamente sem impacto negativo.
* **Interna**: Dados operacionais do sistema ou metadados de configuração.
* **Pessoal (LGPD Pessoal)**: Qualquer informação relacionada a pessoa natural identificada ou identificável.
* **Pessoal Sensível (LGPD Sensível)**: Dados sobre origem racial ou étnica, convicção religiosa, opinião política, filiação a sindicato ou a organização de caráter religioso, filosófico ou político, **dados referentes à saúde ou à vida sexual, dados genéticos ou biométricos**.

---

## Tabela de Classificação de Dados

| Campo / Tabela | Entidade | Sensibilidade | Enquadramento LGPD | Tratamento de Segurança Recomendado |
| :--- | :--- | :--- | :--- | :--- |
| **CPF / CNPJ** | `Customer.Cpf`, `User.Cpf`, `Doctor.Cpf` | **Alta** | Pessoal | Criptografia AES-256 + Hash determinístico SHA-256. Máscara na API. |
| **Nome Completo** | `Customer.Name`, `User.Name`, `Doctor.Name` | **Média** | Pessoal | Acesso controlado e auditado. |
| **E-mail / Telefone** | `Customer.Email`, `Customer.Phone`, `User.Email`, `User.Phone` | **Alta** | Pessoal | Criptografia AES-256 + Hash determinístico SHA-256. Máscara na API. |
| **Endereço** | `Customer.Address`, `Doctor.Address` | **Alta** | Pessoal | Acesso restrito a usuários autorizados (Vendas, Entrega). |
| **Data de Nascimento** | `Customer.BirthDate` | **Média** | Pessoal | Restrição de exibição. |
| **Observações / Anotações Médicas** | `Customer.Notes`, `Doctor.Notes` | **Crítica** | Pessoal Sensível (Saúde) | Criptografia AES-256. Acesso altamente restrito. |
| **CRM (Conselho Médico)** | `Doctor.Crm` | **Baixa** | Pessoal | Validação com conselhos profissionais. |
| **IP / User Agent** | `UserSession.Ip`, `UserSession.UserAgent`, `CustomerConsent.ConsentIpAddress` | **Média** | Pessoal (Identificador) | Rotação e expiração de sessões. |
| **Hash de Senha** | `User.PasswordHash`, `User.PinHash` | **Crítica** | Segredos / Credenciais | Hashing criptográfico unidirecional (BCrypt/Argon2). |
| **Tokens / Refresh Tokens** | `RefreshToken.Token` | **Crítica** | Segredos / Credenciais | Armazenamento de hash em banco de dados e expiração curta. |
| **Logs de Auditoria** | `AuditEvent` | **Alta** | Interna / Auditoria | Escrita única (imutável), bloqueio de Updates/Deletes. |
| **Dados Financeiros / Vendas** | `FinancialReceivable`, `FinancialPayable`, `Sale` | **Alta** | Comercial / Fiscal | Regras de transação ACID e isolamento rígido de Tenant. |

---

## Controles de Segurança Aplicáveis

> [!IMPORTANT]
> **Criptografia Simétrica (AES-256)**: Deve ser aplicada na camada de banco de dados por meio de Value Converters do EF Core para CPF, CNPJ, E-mail, Telefone e Observações Médicas.
> 
> **Hash Determinístico (SHA-256)**: Usado para gerar índices de busca segura para CPF, E-mail e Telefone. A busca parcial (ex: `LIKE '%xyz%'`) fica proibida para estes campos.
> 
> **Máscaras de Visualização**: A exibição dos dados na API/Interface Web deve omitir caracteres parciais por padrão (ex: `***.456.***-00` para CPF).
