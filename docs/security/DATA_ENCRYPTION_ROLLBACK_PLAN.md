# Plano de Rollback de Criptografia de Dados (Data Encryption Rollback Plan)

Este plano descreve as diretrizes operacionais de backup, restauração, mitigação de falhas e rollback de emergência para a **Sprint 3 — Data Encryption** no ERP ÓticasSaaS.

---

## 1. Procedimento de Backup (Pré-Migration / Pré-Backfill)

> [!CAUTION]
> Nenhum script de migration ou backfill de dados deve ser executado no ambiente de produção sem a validação do backup físico do banco de dados.

### Backup do PostgreSQL via CLI:
O administrador do banco de dados deve executar o dump do PostgreSQL antes de aplicar a migration:
```bash
pg_dump -h localhost -U postgres -d otica_saas -F c -b -v -f "backup_otica_pre_encryption_$(date +%Y%m%d_%H%M%S).dump"
```

---

## 2. Restauração do Backup (Rollback)

Caso ocorram falhas durante a migração, inconsistências de leitura no EF Core ou travamentos no processamento dos lotes de backfill:

1. **Parar a Aplicação**: Interromper todas as instâncias do backend para suspender qualquer escrita.
2. **Restaurar o Banco**:
   ```bash
   pg_restore -h localhost -U postgres -d otica_saas --clean --jobs=4 "backup_otica_pre_encryption_XXXX.dump"
   ```
3. **Reverter a Base de Código**: Fazer rollback do commit de criptografia para a versão anterior estável da sprint anterior.

---

## 3. Detecção de Falhas e Logs

* **Erros de Decriptografia**: Ocorrem quando o backend tenta descriptografar um registro usando uma chave `ENCRYPTION_KEY` incorreta ou quando o registro foi corrompido/criptografado duas vezes.
* **Comportamento Esperado**: O `AesEncryptionService` deve capturar a exceção de criptografia (`CryptographicException`), registrá-la de forma segura no Sentry (sem vazar o conteúdo sensível) e retornar o valor original/nulo para evitar a queda catastrófica do sistema (Fail-Safe), marcando o registro afetado.

---

## 4. Reprocessamento e Correção de Lotes

Se o script de backfill falhar na metade:
1. O script é **idempotente**. Ele deve buscar apenas os registros onde as colunas hash (`CpfHash`, `EmailNormalizedHash`, `PhoneNormalizedHash`) forem nulas ou o formato de criptografia não começar com o prefixo `v1:`.
2. Pode-se reexecutar o script de backfill com segurança: ele ignorará os registros já encriptados e processará apenas os restantes.

---

## 5. Rotação de Chaves (Key Rotation Plan)

Caso a chave `ENCRYPTION_KEY` seja exposta, o plano de rotação consiste em:
1. Configurar uma nova chave em `ENCRYPTION_KEY_NEW`.
2. Rodar um job administrativo no backend que lê cada registro descriptografando-o com `ENCRYPTION_KEY` (chave antiga) e salvando-o criptografado com `ENCRYPTION_KEY_NEW` (chave nova).
3. Atualizar a variável `ENCRYPTION_KEY` principal para o novo valor e remover a variável temporária.
