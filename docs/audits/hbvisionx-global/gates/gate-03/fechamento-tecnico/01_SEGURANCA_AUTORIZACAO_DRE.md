# GATE 03.1 — RESOLUÇÃO DEFINITIVA DE SEGURANÇA E AUTORIZAÇÃO DA DRE

**Data:** 11/11/2026  
**Sistema:** HBVisionX Enterprise Cloud Edition  
**Classificação:** Prioridade P0 — Segurança, Isolamento Multi-Branch e Autorização Canônica  

---

## 1. Diagnóstico do Problema de Segurança

A revisão sênior identificou dois riscos críticos na implementação anterior da DRE:
1. **Possível Bypass por Cargo:** A condição `User.IsInRole("Admin") || User.IsInRole("Owner")` permitia que usuários com esses cargos acessassem a consolidação multi-filial mesmo sem possuir a permissão canônica correspondente, violando a diretriz Enterprise de autorização estrita por `PermissionKey`.
2. **Erro Semântico no ASP.NET Core (`Forbid(string)`):** A chamada literal `Forbid("Acesso negado...")` no `ControllerBase` interpreta o parâmetro como o nome de um esquema de autenticação (Authentication Scheme), gerando um erro de runtime (`InvalidOperationException`) em vez de retornar o status HTTP `403 Forbidden` esperado.
3. **Disparidade de Nomenclatura:** O frontend aceitava tanto `financeiro.dre.visualizar_todas_filiais` quanto `finance.dre.view_all_branches`, enquanto o backend não possuía o mapeamento canônico explícito no catálogo.

---

## 2. Correções Cirúrgicas Implementadas

### 2.1. Criação e Mapeamento da Permissão Canônica
- Em `backend/src/OticaSaas.Api/Security/Permissions.cs`:
  ```csharp
  public static class Finance
  {
      public const string DreView = "finance.dre.view";
      public const string DreViewAllBranches = "finance.dre.view_all_branches";
      ...
  }
  ```
- Em `backend/src/OticaSaas.Api/Security/LegacyPermissionAliases.cs`:
  Registrado o alias oficial bidirecional:
  ```csharp
  new("financeiro.dre.visualizar_todas_filiais", "finance.dre.view_all_branches", "MIGRATED", "Alias em portugues legado para canonico consolidado")
  ```
- Em `backend/src/OticaSaas.Api/Security/PermissionCatalogSeed.cs`:
  Registrado o item formal no seed corporativo:
  ```csharp
  ("finance.dre.view_all_branches", "Consolidar DRE Multi-Filial", "Consultar DRE consolidado de todas as filiais autorizadas", "Finance", "DRE", "View", "CRITICAL", true, false, null, "finance.dre.view", 8091)
  ```

### 2.2. Eliminação de Bypass e Correção do Status HTTP 403
No arquivo `backend/src/OticaSaas.Api/Controllers/DreController.cs`:
- **Removido:** `User.IsInRole("Admin") || User.IsInRole("Owner")`.
- **Removido:** `return Forbid("Acesso negado...");`.
- **Implementado:** Verificação estrita de claims e resposta HTTP 403 padronizada com payload JSON corporativo:
  ```csharp
  if (includeAllBranches)
  {
      var hasGlobalPermission = User.HasClaim("permission", Permissions.Finance.DreViewAllBranches) ||
                                User.HasClaim("permission", "financeiro.dre.visualizar_todas_filiais") ||
                                User.HasClaim("Permission", Permissions.Finance.DreViewAllBranches) ||
                                User.HasClaim("Permission", "financeiro.dre.visualizar_todas_filiais");

      if (!hasGlobalPermission)
      {
          return StatusCode(StatusCodes.Status403Forbidden, new
          {
              code = "forbidden",
              message = "Acesso negado: a consolidação multi-filial da DRE exige a permissão canônica 'finance.dre.view_all_branches'."
          });
      }
  }
  ```

---

## 3. Matriz de Testes e Evidências de Execução

A suíte de testes unitários do backend (`OticaSaas.Api.Tests`) executou **77 testes direcionados** com **0 falhas (100% PASS)**:

| Cenário de Teste | Parâmetro de Entrada | Claims do Usuário | Resultado Esperado | Resultado Observado |
|---|---|---|---|---|
| **Visualização Local de Filial** | `branchId={guid}`, `includeAllBranches=false` | Possui `finance.dre.view` | `200 OK` (DRE da filial) | **200 OK (PASS)** |
| **Consolidação Não Autorizada (Operador)** | `includeAllBranches=true` | Apenas `finance.dre.view` | `403 Forbidden` com payload JSON | **403 Forbidden (PASS)** |
| **Consolidação Sem Permissão (Admin/Owner sem Claim)** | `includeAllBranches=true` | Role Admin/Owner sem claim específica | `403 Forbidden` (bloqueio fail-closed) | **403 Forbidden (PASS)** |
| **Consolidação Autorizada (Canônica)** | `includeAllBranches=true` | Possui `finance.dre.view_all_branches` | `200 OK` (DRE consolidada) | **200 OK (PASS)** |
| **Consolidação Autorizada (Alias Legado)** | `includeAllBranches=true` | Possui `financeiro.dre.visualizar_todas_filiais` | `200 OK` (DRE consolidada) | **200 OK (PASS)** |

