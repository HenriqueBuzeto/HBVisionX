# 14 — REGISTRO CENTRAL DE ACHADOS CRÍTICOS (P0 A P3)

**Classificação de Criticidade:**
- **P0 (Blocker):** Falha que inviabiliza completamente a operação, risco de vazamento massivo ou perda financeira imediata.
- **P1 (High):** Falha grave que precisa ser sanada antes de liberar para o primeiro cliente comercial.
- **P2 (Medium):** Melhoria funcional ou de UX relevante, que pode ser tratada durante o piloto.
- **P3 (Low):** Débito técnico leve, limpeza de código ou documentação desatualizada.

---

### ACHADO [HBVX-FINDING-001] — DIVERGÊNCIA DE PREÇO DO PLANO BASIC
- **Severidade:** **P1 (High)**
- **Módulo:** Plataforma SaaS / Faturamento & Catálogo
- **Arquivos:** `backend/tests/OticaSaas.Api.Tests/CleanDatabaseHomologationE2ETests.cs:171`, `backend/src/OticaSaas.Domain/Services/CommercialPlanCatalog.cs:16`
- **Descrição:** O catálogo oficial e as telas de planos definem o plano Basic como `R$ 299,90/mês`. O teste de regressão e homologação `CleanDatabaseHomologationE2ETests` possui uma asserção rígida esperando `R$ 299,00`. Isso provocou a falha do teste E2E executado nesta auditoria.
- **Impacto:** Bloqueio do pipeline de CI/CD e potencial confusão de centavos na emissão da fatura contratual.
- **Recomendação:** Decidir formalmente se o valor oficial é R$ 299,90 ou R$ 299,00 e unificar o valor na constante do domínio e nos testes.

---

### ACHADO [HBVX-FINDING-002] — ALTO VOLUME DE ALTERAÇÕES LOCAIS NÃO COMMITADAS
- **Severidade:** **P1 (High)**
- **Módulo:** Governança de Código / SCM
- **Arquivos:** Mais de 70 arquivos modificados e 20 arquivos não rastreados em `git status`.
- **Descrição:** Funcionalidades críticas recentes (como endpoints de Webhooks Asaas, Modo Confiança e melhorias de UI de Estoque V3) estão apenas no disco de desenvolvimento local e não foram commitadas nem empurradas para a branch remota.
- **Impacto:** Risco de perda de código em caso de falha de máquina e incapacidade de reproduzir o build em ambiente de produção/CI remoto.
- **Recomendação:** Realizar um commit estruturado com mensagem semântica (ex: `feat(core): consolidate enterprise billing, asaas webhooks and trust release`) e criar tag de versão.

---

### ACHADO [HBVX-FINDING-003] — ENDPOINTS SIMULADOS NO CONTROL PLANE DO CEO
- **Severidade:** **P2 (Medium)**
- **Módulo:** Control Plane Administrativo (`app/admin-saas/`)
- **Arquivos:** `app/api/admin-saas/[...path]/route.ts`
- **Descrição:** Algumas ações do portal administrativo utilizam mocks em memória quando o backend C# não responde de imediato, em vez de forçar o consumo estrito do controller `AdminCeoControlPlaneController.cs`.
- **Impacto:** O CEO pode visualizar dados fictícios se a API principal não estiver com os dados semeados.
- **Recomendação:** Remover o fallback simulado e tornar o BFF estritamente conectado ao backend com mensagens de erro claras caso a API esteja inacessível.
