# 15 — ROADMAP DE SANEAMENTO E HOMOLOGAÇÃO COMERCIAL

Este roadmap estabelece a sequência executiva prioritária para conduzir o HB Vision X do estágio atual (**CONDITIONAL GO**) até a **Homologação Comercial Completa**.

---

## FASE A — CORREÇÕES IMEDIATAS (BLOQUEIOS P1) — DURAÇÃO ESTIMADA: 1 DIA
- [ ] **A.1:** Decisão formal sobre o preço do plano Basic (`R$ 299,90` vs `R$ 299,00`). Ajustar o assert em `CleanDatabaseHomologationE2ETests.cs:171` ou alinhar o catálogo.
- [ ] **A.2:** Reexecução do teste de homologação E2E para alcançar o marco de **815 testes APROVADOS (100%)**.
- [ ] **A.3:** Consolidação Git: Commit atômico das alterações pendentes locais na branch `develop` / `feature` com mensagem semântica e push seguro para a origin.

## FASE B — HOMOLOGAÇÃO DE INFRAESTRUTURA E BACKUP (SRE) — DURAÇÃO ESTIMADA: 2 DIAS
- [ ] **B.1:** Execução de teste real de restauração de banco de dados (`pg_restore`) a partir de um dump gerado, medindo o RTO e RPO reais em minutos.
- [ ] **B.2:** Validação das chaves de sandbox do Asaas em ambiente isolado antes de virar para o modo produção.

## FASE C — PILOTO COMERCIAL SUPERVISIONADO (1 A 3 ÓTICAS) — DURAÇÃO ESTIMADA: 15 DIAS
- [ ] **C.1:** Onboarding da primeira ótica piloto (cadastro, filiais, usuários e tabela de preços).
- [ ] **C.2:** Operação real de balcão: Cadastros, Prescrições, Ordens de Serviço, Vendas e emissão de carnês/cartão.
- [ ] **C.3:** Acompanhamento diário de logs no Sentry/OpenTelemetry para detecção proativa de erros 500 ou lentidões.

## FASE D — EXPANSÃO E LANÇAMENTO OFICIAL (GO GERAL)
- [ ] **D.1:** Ativação de novos gateways de pagamento (ex: InfinitePay) se necessário.
- [ ] **D.2:** Limpeza controlada de arquivos obsoletos identificados no anexo `09_DEAD_CODE_DUPLICATES_AND_CLEANUP_PLAN.md`.
- [ ] **D.3:** Abertura oficial para o mercado óptico brasileiro.
