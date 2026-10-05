# Runbook de Integração de Clientes Piloto (Pilot Onboarding Runbook)

Este runbook define os passos para configurar e calibrar tenants selecionados para o programa piloto do ÓticaSaaS.

---

## Passo 1: Criação de Tenant Isolado
- Gerar novo UUID para o Tenant.
- Inserir registro na tabela `tenants`.

## Passo 2: Configuração de Limites & Alertas
- Cadastrar thresholds operacionais na tabela `observability_settings` e `security_settings` específicos para o tenant piloto.

## Passo 3: Ativação de Feature Flags Beta
- Associar as chaves de funcionalidades (ex: `beta.crm`, `beta.whatsapp`) na tabela `pilot_feature_flags`.

## Passo 4: Treinamento e Validação de Fluxos
- Realizar simulações de vendas no PDV.
- Validar disparos de notificações transacionais via WhatsApp/E-mail.
- Habilitar canal de suporte direto.
