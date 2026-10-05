# Relatório de Criptografia de Dados (Data Encryption Report)

Este relatório detalha a implementação técnica de criptografia de banco de dados e controle de acesso a dados sensíveis realizada na **Sprint 3 — Data Encryption** do ERP ÓticasSaaS.

---

## 1. Algoritmos e Formato de Criptografia

* **Criptografia Simétrica (AES-256)**: 
  * Algoritmo: AES (Advanced Encryption Standard) no modo CBC (Cipher Block Chaining) com chave de 256 bits (`AES-256`).
  * Vetor de Inicialização (IV): Gerado aleatoriamente por registro para evitar padrões de repetição no banco de dados.
  * Formato do Ciphertext: `v1:base64(iv):base64(ciphertext)`. O prefixo `v1:` identifica a versão do formato e evita a encriptação duplicada acidental.
  * Chave de Criptografia: Carregada dinamicamente da variável de ambiente `ENCRYPTION_KEY`.

* **Hash de Busca Determinístico (SHA-256)**:
  * Algoritmo: SHA-256 (Secure Hash Algorithm 256-bit).
  * Normalização: O valor passa por um processo de limpeza antes de gerar o hash:
    * **CPF**: Caracteres especiais (pontos, traços e espaços) são removidos.
    * **Telefone**: Símbolos, parênteses e traços são removidos.
    * **E-mail**: Tratado com `.Trim()` e `.ToLowerInvariant()`.
  * Indexação: As colunas hash (`CpfHash`, `EmailNormalizedHash`, `PhoneNormalizedHash`) armazenam o resultado em formato hexadecimal minúsculo (64 caracteres) para buscas rápidas.

---

## 2. Campos Protegidos e Mapeamento do EF Core

A criptografia é aplicada de forma transparente na camada de persistência através de **EF Core Value Converters** em [AppDbContext.cs](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/backend/src/OticaSaas.Infrastructure/Persistence/AppDbContext.cs):

| Tabela / Campo | Propriedade C# | Tipo no Banco | Criptografado | Hash de Busca |
| :--- | :--- | :--- | :--- | :--- |
| `customers.cpf` | `Customer.Cpf` | `text` | **Sim** (AES-256) | `CpfHash` (SHA-256) |
| `customers.email` | `Customer.Email` | `text` | **Sim** (AES-256) | `EmailNormalizedHash` (SHA-256) |
| `customers.phone` | `Customer.Phone` | `text` | **Sim** (AES-256) | `PhoneNormalizedHash` (SHA-256) |
| `customers.notes` | `Customer.Notes` | `text` | **Sim** (AES-256) | N/A |

---

## 3. Mascaramento e Controle de Acesso nas APIs

Por padrão, a exibição de dados sensíveis na API foi protegida. O sistema valida se o usuário possui permissão explícita para ler dados completos:

* **Permissão Necessária**: `customers.sensitive.read` (mapeada para os perfis `administrador`, `gerente` e `financeiro`).
* **Mascaramento por Padrão**:
  * **CPF**: Retorna apenas os últimos dois dígitos (ex: `***.***.***-12`).
  * **E-mail**: Oculta a parte interna do nome da caixa de correio (ex: `jo***@email.com`).
  * **Telefone**: Oculta os dígitos iniciais preservando o ramal/fim (ex: `(***) ****-1234`).
  * **Notes (Clínicos)**: Retorna `"***"` para usuários não autorizados.

---

## 4. Testes Executados e Validação

O script de teste e assertivas automatizadas foi criado em [test-security-encryption.ps1](file:///c:/Users/HB%20Studio%20Dev/Documents/otica%20system/test-security-encryption.ps1) e valida:
1. Compilação e injeção do `IEncryptionService` no contêiner IoC.
2. Presença correta dos Value Converters no `AppDbContext`.
3. Isolamento e substituição do operador `LIKE` por consultas exatas por hash no `CustomerRepository`.
4. Máscaras dinâmicas de exibição nas rotas de query do `List` e `GetById`.

---

## 5. Próximos Passos
* Executar as migrations de banco de dados para criar as colunas hash (`CpfHash`, `EmailNormalizedHash`, `PhoneNormalizedHash`).
* Rodar o endpoint `/api/lgpd/backfill` (restrito ao administrador) para processar os registros legados.
