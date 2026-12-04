# Permissões e Segurança — Vales-Presente (Gate Global 04-E)

## 1. Modelo de Autorização Canônica

O módulo de Vales-Presente foi integrado ao sistema de autorização canônica do HBVisionX sem permissões por nome de cargo (RBAC hardcoded):

1. `sales.view` (`Permissions.Sales.View`):
   - Concede visualização do cockpit de Vales-Presente, listagens, saldos e extrato de movimentações.
2. `sales.create` (`Permissions.Sales.Create`):
   - Concede emissão de novos vales-presente e execução de resgates em vendas.
3. `sales.cancel` (`Permissions.Sales.Cancel`):
   - Concede cancelamento administrativo de vales-presente emitidos.

---

## 2. Proteção de Dados Sensíveis e Códigos de Resgate

1. **Geração Segura (CSPRNG):**
   - Os códigos de resgate são gerados utilizando `RandomNumberGenerator` criptográfico, eliminando previsibilidade sequencial.
   - O conjunto de caracteres omite caracteres ambíguos (ex: I, O, 0, 1) para evitar erros de digitação no PDV.
2. **Mascaramento em Listagens:**
   - Na listagem pública e painéis gerenciais, apenas os 4 últimos dígitos do código são exibidos (`MaskedCode`).
   - O código completo não é exposto em APIs de listagem ampla, impedindo scraping ou apropriação indevida de crédito.
3. **Isolamento Multi-Tenant:**
   - O `TenantId` é extraído unicamente a partir das credenciais do token de autenticação JWT através de `TenantUserResolver`.
   - Todas as consultas no banco de dados isolam estritamente `t.TenantId == tenantId`, bloqueando qualquer tentativa de resgate ou visualização de vales entre organizações.

