# Manual de Validação Prática e Resiliência de Migração

Este documento define os procedimentos de teste práticos, scripts de simulação de caos e a especificação do recurso de **Migration Replay** para garantir a prontidão do módulo em produção.

---

## 🌪️ 1. Cenários de Engenharia do Caos (Chaos Engineering)

Para validar a resiliência do pipeline, devem ser executados os seguintes testes em ambiente de homologação:

### Cenário A: Queda de Conexão com o Banco de Dados (Postgres)
* **Ação**: Interromper o tráfego da porta `5432` usando `iptables` ou parando o serviço Postgres (`pg_ctl stop`) no meio do processamento de um batch de 50.000 registros.
* **Resultado Esperado**: O worker deve capturar a `NpgsqlException`, abortar imediatamente a transação ativa, transicionar o status do Job para `RollbackRequired` e liberar as conexões presas sem travar a thread pool.

### Cenário B: Reinício Involuntário da API (Crash/SIGKILL)
* **Ação**: Enviar um sinal `kill -9` no processo dotnet/node da API durante a importação.
* **Resultado Esperado**: O sistema operacional encerra o processo, fazendo com que a transação JDBC/Npgsql não comitada sofra rollback automático pelo próprio motor do PostgreSQL. Ao reiniciar a API, o middleware de inicialização deve mapear Jobs órfãos com status `Running` e movê-los de volta para `Failed` para possibilitar a reinicialização segura.

---

## ⚡ 2. Roteiro para Teste de Carga (Load Testing)

Utilizando a ferramenta k6 ou Apache JMeter, devem ser aplicadas cargas simuladas de importação:

```javascript
import http from 'k6/http';
import { check } from 'k6';

export const options = {
  stages: [
    { duration: '2m', target: 50 }, // Ramp-up para 50 conexões simultâneas de importação
    { duration: '5m', target: 100 },
    { duration: '2m', target: 0 },
  ],
};

export default function () {
  const payload = JSON.stringify({
    targetTenantId: '3fa85f64-5717-4562-b3fc-2c963f66afa6',
    targetBranchId: '5fa85f64-5717-4562-b3fc-2c963f66afa8',
    title: 'Teste de Carga k6'
  });
  
  const headers = { 'Content-Type': 'application/json', 'X-Idempotency-Key': `k6-test-${__ITER}` };
  const res = http.post('http://localhost:7000/admin/data-migrations', payload, { headers });
  check(res, { 'status is 201': (r) => r.status === 201 });
}
```

---

## 🚀 3. Especificação do Recurso: Migration Replay

Para viabilizar auditoria rigorosa e replicação exata de migrações entre ambientes (ex: migrar de Homologação para Produção com o mesmo comportamento), criamos a especificação do **Manifesto de Replay**:

```json
{
  "manifestVersion": "1.0",
  "jobId": "a0a0a0a0-b0b0-c0c0-d0d0-e0e0e0e0e0e0",
  "correlationId": "8f8f8f8f-9a9a-bcbc-dede-f0f0f0f0f0f0",
  "template": {
    "id": "template_01",
    "version": 3,
    "checksum": "sha256-e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855"
  },
  "mappings": {
    "tableMappings": [
      { "source": "cadcliente", "target": "customers", "confidence": 0.99 }
    ]
  }
}
```

### Fluxo do Replay
1. O administrador exporta o manifesto JSON da migração concluída em homologação.
2. No ambiente de produção, ele faz o upload deste arquivo.
3. O sistema valida os checksums e recria exatamente os mesmos mapeamentos de colunas, garantindo previsibilidade de 100% no comportamento final.
