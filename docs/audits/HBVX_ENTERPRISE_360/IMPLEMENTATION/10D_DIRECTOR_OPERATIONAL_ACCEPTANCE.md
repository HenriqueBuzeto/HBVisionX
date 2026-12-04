# HBVX — PREPARAÇÃO TÉCNICA E ROTEIRO DE ACEITE OPERACIONAL DA DIRETORIA
## Gate 10-D: Verificações Canônicas, Fechamento de Ressalvas & Roteiro Humano Reproduzível

**Data de Elaboração:** 06/11/2026  
**Branch de Trabalho:** `patch/gate10-enterprise-production-readiness`  
**Base Commit:** `818d2300f65dbe4c805c63355bf49417eabaa4ca`  
**Classificação do Marco:** `DIRECTOR_ACCEPTANCE_READY`  
**Status Comercial:** INCONDICIONALMENTE NO-GO PARA CLIENTES REAIS  
**Ambiente de Homologação:** Local Staging Reproduzível (PostgreSQL 18.3, .NET 10.0, Next.js 15 / React 19)

---

## 1. Princípios e Regras Invioláveis do Aceite da Diretoria

> [!IMPORTANT]
> **Aceite Humano Não Pode Ser Simulado por Agentes ou Scripts:**  
> O Antigravity prepara o ambiente, elimina defeitos técnicos comprovados, produz o roteiro determinístico, valida preflights e executa contraprovas automatizadas. Contudo, **nenhum agente de IA pode atestar a aprovação manual da diretoria**. Os status oficiais são estritamente segregados entre:
> - `AUTOMATED_VERIFIED`: Verificado por suíte de testes de máquina (.NET xUnit, Vitest, Playwright).
> - `MANUAL_ACCEPTANCE_PENDING`: Roteiro disponibilizado, aguardando execução e validação por usuário humano da diretoria.
> - `MANUAL_ACCEPTED`: Formalmente aprovado após execução humana em tela.
> - `MANUAL_REJECTED`: Reprovado com registro de discrepâncias visuais ou operacionais.

---

## 2. Reconciliação Técnica Definitiva (Gate 10-C & 10-D)

### 2.1. Ambiente e Ferramental
- **SDK e Runtimes:** Microsoft .NET SDK `10.0.103`, TargetFramework `net10.0` em todos os projetos da solução (`OticaSaas.Api`, `OticaSaas.Application`, `OticaSaas.Domain`, `OticaSaas.Infrastructure`, `OticaSaas.Api.Tests`, `PdvRuntimeTests`).
- **PostgreSQL Server & Clientes:** Versão `18.3` 64-bit oficial, `pg_dump 18.3`, `pg_restore 18.3`.
- **Frontend Runtime:** Node.js v24, Next.js 15, React 19, TypeScript 5.

### 2.2. Topologia Sintética Oficial Confirmada
| Entidade | Identificador Físico (UUID) | Nome Fantasia / Razão Social | Estrutura de Filiais | Usuários Homologados |
| :--- | :--- | :--- | :--- | :--- |
| **Tenant A** | `a0000000-9999-4444-8888-000000000001` | **Ótica Visão Nobre** | **1 Filial:**<br>• Matriz Centro (`a0000000-9999-4444-8888-000000000011`) | • Gerente (`gerente.visao@test.example`)<br>• Vendedor (`vendedor.visao@test.example`)<br>• Caixa (`caixa.visao@test.example`)<br>• Restrito (`restrito.visao@test.example`) |
| **Tenant B** | `b0000000-9999-4444-8888-000000000002` | **Rede Cristal Óticas** | **2 Filiais:**<br>• Filial Matriz (`b0000000-9999-4444-8888-000000000011`)<br>• Filial Shopping (`b0000000-9999-4444-8888-000000000012`) | • Diretor Geral (`diretor.cristal@test.example`)<br>• Gerente Matriz / Shopping<br>• Vendedor Matriz / Shopping<br>• Caixa Matriz / Shopping |

### 2.3. Fechamento das Ressalvas Técnicas de Backup e Restore
- **Duração Lógica Medida:** `pg_restore` executado com `--exit-on-error` e `--single-transaction` concluiu com Exit Code 0 em **6,54 segundos**.
- **Objetos Restaurados em `hbvx_gate10c_restore`:** 329 tabelas, 2 views, 41 rotinas/funções, 3860 constraints, 17 triggers e 1152 índices.
- **RTO Produtivo:** Classificado como **NOT_VERIFIED** (RTO de produção requer medição com infraestrutura externa, DNS, proxy e recuperação de hardware sob falha real).
- **RPO:** O snapshot garante perda zero apenas dos dados contidos no dump. Recuperação contínua de transações em voo (PITR) permanece **PENDING**.

---

## 3. Procedimento Operacional para Inicialização da Sessão de Aceite da Diretoria

Para que a diretoria execute a homologação humana sem necessidade de operar bancos ou scripts manuais, o seguinte procedimento deve ser seguido:

### Passo 1: Verificação de Segurança (Preflight)
Confirmar que o banco de desenvolvimento protegido `otica_dev` está completamente blindado e que as variáveis de ambiente apontam para `hbvx_gate09_e2e`:
```powershell
# Execução da checagem de preflight no backend
dotnet test backend/tests/OticaSaas.Api.Tests/OticaSaas.Api.Tests.csproj --filter "FullyQualifiedName~DatabaseEnvironmentPreflightTests"
```

### Passo 2: Inicialização do Backend .NET 10
```powershell
cd backend/src/OticaSaas.Api
$env:ASPNETCORE_ENVIRONMENT="Development"
$env:ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=hbvx_gate09_e2e;Username=postgres;Password=otica"
dotnet run --launch-profile "http"
# O backend responderá em http://localhost:7000
```

### Passo 3: Inicialização do Frontend Next.js 15
```powershell
# Em terminal separado na raiz do projeto
npm run dev
# O frontend responderá em http://localhost:3000
```

### Passo 4: Validação de Prontidão da Aplicação
- Acessar no navegador: `http://localhost:7000/health/live` $\rightarrow$ Retorna `{ "status": "healthy", "process": "active" }`
- Acessar no navegador: `http://localhost:7000/health/ready` $\rightarrow$ Retorna `{ "status": "healthy", "database": "ready" }`

---

## 4. Roteiro Canônico de Homologação da Diretoria: Jornadas de Negócio (J01 a J12)

| ID | Jornada de Negócio | Usuário Recomendado | Telas & Rotas | Operação Concreta & Asserção Humana | Critério de Aceite da Diretoria | Status Técnico | Status Manual |
| :---: | :--- | :--- | :--- | :--- | :--- | :---: | :---: |
| **J01** | **Cadastro de Clientes & Prescrições** | Vendedor Visão Nobre | `/cadastros/clientes`<br>`/cadastros/prescricoes` | Cadastrar cliente com CPF válido, registrar prescrição óptica (Esférico, Cilíndrico, Eixo, Adição, DNP e Altura) e confirmar persistência. | Validação de dioptrias impede valores absurdos; dados salvos sem perda de campos. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **J02** | **Produtos, Entrada & Kardex V3** | Gerente Visão Nobre | `/produtos`<br>`/estoque/movimentacoes` | Consultar Armação Ray-Ban e Prada, verificar atributos ópticos (aro, ponte, haste) e registrar entrada com conferência no Kardex. | Saldo físico atualizado sem afetar saldo reservado; lançamento com tipo e delta corretos. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **J03** | **Orçamentos Ópticos & Descontos** | Vendedor Visão Nobre | `/orcamentos` | Elaborar orçamento óptico combinando armação + par de lentes, aplicar desconto autorizado pela política comercial e salvar. | Snapshot comercial congela preços e regras de desconto; validade e total consistentes. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **J04** | **Conversão Orçamento $\rightarrow$ Venda** | Vendedor Visão Nobre | `/orcamentos`<br>`/vendas` | Localizar orçamento aprovado e acionar conversão atômica em Pedido/Venda. | Orçamento marcado como convertido com lock `FOR UPDATE`; sem duplicidade de venda gerada. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **J05** | **PDV & Caixa à Vista** | Caixa Visão Nobre | `/pdv`<br>`/financeiro/caixa` | Abrir sessão de caixa com suprimento inicial, realizar venda à vista em dinheiro/PIX e emitir comprovante. | Sessão de caixa computa movimentação; saldo em dinheiro bate com total recebido. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **J06** | **Crediário da Ótica & Limites** | Caixa Visão Nobre | `/pdv`<br>`/financeiro/crediario` | Vender no carnê/crediário próprio para cliente com limite; tentar vender para cliente sem limite ou bloqueado. | Cliente com limite aprova parcelamento e consome limite; cliente sem limite é bloqueado com erro amigável. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **J07** | **Contas a Receber, Baixa & Estorno** | Gerente Visão Nobre | `/financeiro/receber` | Localizar título em aberto de R$ 600,00, realizar baixa parcial de R$ 200,00, conferir saldo residual (R$ 400,00) e estornar. | Baixa gera movimentação financeira; estorno recompõe saldo residual com trilha de auditoria. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **J08** | **Ordem de Serviço & Laboratório** | Vendedor / Gerente | `/os`<br>`/laboratorio` | Abrir OS óptica a partir de venda com lentes, enviar para laboratório conveniado, atualizar status para 'Em Produção' e 'Recebido'. | OS mantém snapshots de prescrição intactos; fluxo avança até entrega ao cliente final. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **J09** | **Refação de Lentes & Kardex** | Gerente Visão Nobre | `/os/refacoes` | Registrar quebra de armação/lente em montagem (`FRAME_BREAKAGE`), disparar refação com baixa de material e substituição. | Kardex registra saída `REMAKE_OUT`; custo adicional gravado sem corromper a venda original. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **J10** | **Transferência entre Filiais** | Gerente Cristal | `/estoque/transferencias` | Na Rede Cristal, transferir 2 unidades de Prada da Matriz (`RC-01`) para o Shopping (`RC-02`) e conferir inventário. | Matriz reduz 2 unidades físicas; Shopping recebe 2 unidades; Kardex de ambas filiais auditado. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **J11** | **Segurança, RBAC & Isolamento** | Usuário Restrito | `/cadastros/clientes`<br>`/financeiro` | Logar com `restrito.visao@test.example` e tentar acessar tela/API financeira; verificar isolamento entre Ótica A e Ótica B. | Acesso financeiro bloqueado com 403 Forbidden; dados do Tenant B invisíveis para Tenant A. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **J12** | **Control Plane SaaS (CEO)** | Diretor Geral Cristal | `/admin/assinatura`<br>`/admin/tenant` | Visualizar plano contratado, consultar faturas do SaaS e testar solicitação de Modo Confiança (`TrustRelease`). | Ficha 360° exibe status ativo; limite de tolerância do Modo Confiança acionado sem burlar pagamentos. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |

---

## 5. Roteiro Canônico de Testes Complementares (M01 a M07)

| ID | Teste Complementar | Perfil / Tela | Ação Operacional | Asserção de Integridade & Resultado Esperado | Status Técnico | Status Manual |
| :---: | :--- | :--- | :--- | :--- | :---: | :---: |
| **M01** | **Pagamento Misto no PDV** | Caixa (`/pdv`) | Registrar venda de R$ 500,00 dividida em R$ 200,00 Dinheiro + R$ 300,00 Cartão de Crédito. | Caixa registra entrada de dinheiro; adquirente registra previsão de crédito; venda emitida com sucesso. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **M02** | **Fechamento Cego de Caixa** | Caixa (`/financeiro/caixa`) | Realizar sangria de R$ 100,00, suprimento de R$ 50,00 e executar fechamento cego informando valor contado. | Relatório de fechamento calcula quebra/sobra sem expor previamente o saldo esperado ao operador. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **M03** | **Relatórios & ActiveReportsJS** | Gerente (`/relatorios`) | Abrir relatório de DRE e curva ABC de produtos, renderizar no visualizador React 19 e exportar para PDF. | Relatório pagina corretamente sem erros de compilação ou incompatibilidade React 19/Next 15. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **M04** | **Sessões Simultâneas Multi-Aba** | Vendedor | Abrir duas abas com o mesmo login, alternar de filial na aba 1 e recarregar a aba 2. | Token JWT stateless atualiza contexto de filial sem deslogar ou misturar dados de filiais. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **M05** | **Tentativas Negativas de Acesso** | Vendedor Restrito | Tentar forçar rota direta de cancelamento de venda ou alteração de preço sem perfil autorizado. | Sistema nega a requisição no frontend e bloqueia no backend com 403 Forbidden e log de auditoria. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **M06** | **Consulta no Banco Restaurado** | Diretor / Auditor | Apontar conexão para `hbvx_gate10c_restore` e consultar vendas e saldos de Prada. | Visualização íntegra de todos os dados do snapshot com integridade matemática e referencial. | `AUTOMATED_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |
| **M07** | **Identificação de Funcionalidades Parciais** | Diretoria | Acessar rotas de CRM Pós-Venda (`/crm`) e Automações de Marketing. | Interface sinaliza claramente que mensagens automáticas são simuladas, evitando falsas expectativas. | `PARTIAL_VERIFIED` | `MANUAL_ACCEPTANCE_PENDING` |

---

## 6. Estado Atual das Integrações Externas

### Asaas Billing Sandbox
- **Núcleo Local:** Testado e aprovado com 7 cenários automatizados cobrindo webhooks autenticados, deduplicação física, serialização e concorrência `FOR UPDATE`.
- **Conectividade Externa Sandbox:** Classificada explicitamente como **`ASAAS_BILLING_CORE_VERIFIED / EXTERNAL_SANDBOX_PENDING`**.
- **Diretriz para a Diretoria:** Nenhuma transação com cartões ou dados bancários reais deve ser realizada durante o teste de homologação. O sistema utiliza mock seguro de webhooks até a contratação e homologação da conta Sandbox pela instituição financeira.

---

## 7. Ficha de Avaliação e Termo de Aceite da Diretoria

Este formulário deve ser preenchido pelos diretores e líderes operacionais durante a sessão de testes:

```markdown
### FORMULÁRIO DE HOMOLOGAÇÃO OPERACIONAL — HB VISION X

Data da Sessão: ____ / ____ / 2026
Avaliador(es): ___________________________________________________________
Cargo / Função: __________________________________________________________

1. Avaliação do Módulo Comercial e Atendimento (J01 a J04):
   [ ] Aprovado sem ressalvas
   [ ] Aprovado com ressalvas estéticas/usabilidade
   [ ] Reprovado (Descrever defeito abaixo)
   Observações: __________________________________________________________

2. Avaliação do PDV, Caixa e Crediário (J05 a J07, M01, M02):
   [ ] Aprovado sem ressalvas
   [ ] Aprovado com ressalvas
   [ ] Reprovado
   Observações: __________________________________________________________

3. Avaliação de Ordens de Serviço, Laboratório e Kardex (J08, J09, J10):
   [ ] Aprovado sem ressalvas
   [ ] Aprovado com ressalvas
   [ ] Reprovado
   Observações: __________________________________________________________

4. Avaliação de Segurança, Isolamento e SaaS (J11, J12, M04, M05):
   [ ] Aprovado sem ressalvas
   [ ] Aprovado com ressalvas
   [ ] Reprovado
   Observações: __________________________________________________________

PARECER EXECUTIVO FINAL DA DIRETORIA:
[ ] MANUAL_ACCEPTED — Sistema aprovado para avanço ao Piloto Controlado em ambiente restrito.
[ ] MANUAL_REJECTED — Sistema necessita correções operacionais listadas nas observações.

Assinatura da Diretoria: __________________________________________________
```

---

## 8. Parecer Final e Próximos Passos

1. O ambiente técnico, os scripts de preflight, os endpoints de observabilidade e as suítes automatizadas (886 backend, 86 Vitest, 14 Playwright) estão **100% íntegros e verificados**.
2. O roteiro canônico de testes J01–J12 e M01–M07 está pronto para utilização imediata pela diretoria.
3. O status do sistema permanece incondicionalmente **NO-GO PARA CLIENTES REAIS** até que a diretoria realize a homologação em tela e emita o parecer formal.
