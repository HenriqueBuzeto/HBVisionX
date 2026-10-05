# Plano de Evolução — Sprint 4.1D (Customer Mobile Experience)

Este documento define o plano conceitual e de arquitetura para a área móvel PWA de autoatendimento, agendamentos e visualizações de garantias do OticaSaas.

---

## 1. Escopo e Objetivos (Sprint 4.1D)

* **Objetivo Geral**: Entregar uma interface mobile-first completa com PWA, carteira de garantias e fluxo de agendamentos.
* **Componentes**:
  1. **Agendamento de Consultas/Revisões**: Permite marcar, reagendar e cancelar exames e revisões de óculos.
  2. **Wallet de Garantias**: Visualização móvel e download em formato wallet/card dos certificados de garantia.
  3. **QR Code Pessoal**: Código único por cliente que pode ser escaneado na loja física para puxar o cadastro imediatamente.
  4. **Chat Direto**: Área de mensagens offline de SAC.

---

## 2. PWA & Push Notifications

* Configuração do manifesto do aplicativo (`manifest.json`) e service workers para cache e Push Notifications.
* Registro de chaves públicas/privadas VAPID para pushes administrativos.
