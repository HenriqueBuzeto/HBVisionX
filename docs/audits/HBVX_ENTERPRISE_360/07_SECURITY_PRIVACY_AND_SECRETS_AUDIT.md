# 07 — AUDITORIA DE SEGURANÇA, PRIVACIDADE E LGPD

---

## 1. SEGREDOS E CREDENCIAIS
- Varredura de segredos realizada: Nenhuma chave privada ativa de produção ou senha em texto plano foi exposta no código.
- As integrações com Asaas e gateways utilizam variáveis de ambiente (`ASAAS_API_KEY`, `ASAAS_WEBHOOK_SECRET`) injetadas no runtime.

---

## 2. AUTENTICAÇÃO E SESSÕES
- **Autenticação:** Baseada em tokens JWT assinados com chave simétrica forte e claims de perfil, TenantId e BranchId.
- **MFA:** Suporte a TOTP implementado no backend para perfis de alta criticidade (CEO / Administradores).
- **Proteção contra Força Bruta:** Rate limiting ativo nos endpoints de autenticação pública.

---

## 3. PERMISSÕES ENTERPRISE E FAIL-CLOSED
- Todas as rotas de backend são protegidas pelo atributo `[RequirePermission(PermissionKeys.*)]`.
- Se um usuário autenticado não possuir a permissão explícita ou pertencer a outra filial, a requisição é sumariamente negada com HTTP 403 Forbidden (**Fail-Closed**).
- O frontend oculta botões e links de navegação baseado no mapa de permissões retornado no login.

---

## 4. LGPD E DADOS SENSÍVEIS DE PACIENTES
- Dados de saúde (prescrições ópticas, dioptria e anamnese) são restritos a operadores da filial onde o paciente foi atendido.
- Logs de acesso registram quem visualizou e alterou fichas de clientes.
