# 16 — DOSSIÊ DE HANDOFF PARA AUDITORIA INDEPENDENTE (GPT PRO & CLAUDE PRO)

**Destinatários:** Auditores de IA Independentes (GPT Pro / Claude Pro)  
**Objetivo:** Permitir uma análise crítica e desarmada dos resultados desta auditoria técnica do **HB Vision X**, fornecendo dados brutos, evidências verificáveis e pontos para contestação fundamentada.

---

## 1. CONTEXTO DO PRODUTO E ARQUITETURA
O HB Vision X é um ERP SaaS Multi-tenant para o segmento óptico brasileiro.
- **Backend:** .NET 10 (C#) seguindo Clean Architecture (Api, Application, Domain, Infrastructure).
- **Frontend:** Next.js 14 App Router, TypeScript, React Query, TailwindCSS, Radix UI.
- **Banco de Dados:** PostgreSQL 16 com EF Core 10, com 130 migrations.
- **Monetização:** Planos recorrentes (Basic R$ 299,90 e Pro R$ 499,90), faturamento via Asaas Sandbox (Pix e Boleto), bloqueio de inadimplência e Modo Confiança (TrustRelease) de até 72 horas.

---

## 2. EVIDÊNCIAS DE EXECUÇÃO NESTA AUDITORIA

1. **Execução Completa da Suíte xUnit Backend:**
   - Comando executado: `dotnet test backend/tests/OticaSaas.Api.Tests/OticaSaas.Api.Tests.csproj --no-build`
   - Resultado: **814 testes APROVADOS**, **1 teste COM FALHA** (Duração: 14m 19s).
   - Teste com falha: `CleanDatabaseHomologationE2ETests.Execute_Complete_EndToEnd_Homologation_Journey` (Assert falhou por divergência de centavos: esperado `299,00`, retornado `299,90`).
2. **Execução da Suíte Vitest Frontend:**
   - Comando executado: `npm test -- --run`
   - Resultado: **82 testes APROVADOS** em 17 arquivos de teste (Duração: 53.67s).
3. **Mapeamento de Rotas e Páginas:**
   - 265 páginas (`page.tsx`) e 158 rotas BFF (`route.ts`).
   - 132 Controllers C# e 341 Entidades no Domínio.

---

## 3. PERGUNTAS GUIADAS PARA GPT PRO E CLAUDE PRO

1. **A divergência do plano Basic (R$ 299,00 vs R$ 299,90) é um problema estrutural de arquitetura ou apenas um desalinhamento de constantes?**
2. **O modelo de isolamento Multi-tenant adotado com `TenantId` em todas as tabelas e chaves compostas no EF Core é suficiente para evitar vazamento de dados entre empresas concorrentes?**
3. **A lógica do Modo Confiança (`AdminTrustReleaseService.cs`), que concede até 72h uma única vez a cada 30 dias mediante justificativa, apresenta brechas de condição de corrida (race conditions)?**
4. **O parecer de "CONDITIONAL GO (Piloto Supervisionado)" é adequado, ou vocês recomendam um "NO-GO" rígido até que o código local seja integralmente sincronizado com o Git remoto?**
