# Plano de Testes de QA — Sprint 4.1B (Customer Portal Autenticado)

Este documento define a cobertura e os cenários de testes automatizados obrigatórios da suíte `Sprint41BTests`.

---

## 1. Testes Automatizados (Suíte `Sprint41BTests`)

1. **`Customer_CannotAccessOtherCustomerPurchases`**:
   * Garante que um cliente autenticado no portal não consegue consultar as compras (`Sale`) de outros clientes.
2. **`Customer_CannotAccessOtherTenantData`**:
   * Valida o isolamento estrito de tenant (Multi-tenant) sobre todas as rotas do portal do cliente.
3. **`Customer_Login_RequiresConfirmedEmail`**:
   * Certifica-se de que contas com `EmailConfirmed == false` são impedidas de fazer login com sucesso.
4. **`Customer_ResetPassword_ExpiresCorrectly`**:
   * Garante que tokens de recuperação expirados são rejeitados no processo de alteração de senha.
5. **`Customer_CanOnlyDownloadOwnDocuments`**:
   * Valida que o endpoint de downloads privados rejeita requisições para receitas ou faturas de terceiros.
6. **`Customer_DependentHierarchy_IsRespected`**:
   * Verifica se o responsável consegue consultar os dados e timelines de seus dependentes associados, mas dependentes não conseguem consultar dados dos responsáveis.
7. **`Customer_Consent_IsRecorded`**:
   * Garante o registro, histórico e revogação corretos de consentimentos de LGPD (`CustomerConsent`).
8. **`Customer_Portal_RequiresAuthentication`**:
   * Valida que todos os endpoints sob `/api/customer/` barram usuários não autenticados com `401 Unauthorized`.
9. **`Customer_Logout_RevokesRefreshToken`**:
   * Verifica se a chamada de logout invalida a sessão de forma permanente no banco de dados.
10. **`Customer_CannotEnumerateResources`**:
    * Garante que tentativas de brute-force e enumeração sequencial de IDs de terceiros são bloqueadas com erros apropriados.
