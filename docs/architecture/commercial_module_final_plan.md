# Plano Mestre — Fechamento Full Stack do Módulo Comercial

> **Objetivo:** Homologar 100% o Módulo Comercial no Gate 8 com Backend, Frontend, Banco de Dados, APIs, RBAC, Multi-Tenant e Design System unificados.

---

## 1. Etapas de Execução

### Etapa 1: Consolidação da Estrutura de Menu & Roteamento (`Sidebar.tsx`)
- Atualizar a árvore de navegação do grupo Comercial no `Sidebar.tsx`.
- Renomear/substituir o item "Pedidos" para "Montagem & Laboratório" (`/comercial/montagem`).
- Redirecionar `/comercial/pre-vendas` para o Balcão Comercial (`/pdv/balcao`).

### Etapa 2: PdvWorkspace Unificado (Balcão vs PDV)
- Criar o componente reutilizável `PdvWorkspace.tsx` aceitando os modos `mode="COUNTER"` (Balcão - Azul) e `mode="PDV"` (PDV - Verde).
- **Balcão (`mode="COUNTER"`):** Focado em Cesta do Cliente, Atendimento, Seleção de Armação/Lentes e Salvar Rascunho / Enviar para PDV.
- **PDV (`mode="PDV"`):** Focado em Puxar Rascunho do Balcão, Formas de Pagamento Múltiplas (Dinheiro, PIX, Cartão, Vale-Presente), Troco, Validação de Caixa Aberto e Finalização Definitiva de Venda (Estoque + Recebível + Comissão).
- **Fiscal Desacoplado:** Exibir aviso elegante no PDV de *"Modo Comercial — Emissão NFC-e Desabilitada"* quando `FiscalEnabled = false`, sem travar a venda.

### Etapa 3: Orçamentos com Impressão & Geração de PDF Oficial
- Ajustar `/comercial/orcamentos` para permitir montagem de cotações ópticas.
- Criar endpoint no backend/proxy para geração e renderização limpa do PDF/Impressão do Orçamento com cabeçalho da ótica, dados do cliente, itens, validade e campo de aceite.
- Botão "Enviar para Balcão" e "Enviar para PDV" no orçamento aceito.

### Etapa 4: Central Montagem & Laboratório (Kanban & Modo TV)
- Criar `/comercial/montagem` com visualização Kanban operacional baseada estritamente nos status oficiais de `OpticalServiceOrder`:
  - *Não Iniciado*, *Aguardando Material*, *Em Montagem*, *No Laboratório*, *Em Conferência*, *Pronto*, *Entregue*.
- Criar Modo TV Fullscreen em `/comercial/montagem/tv` com auto-refresh, texto ampliado e alto contraste para exibição na oficina/laboratório.

### Etapa 5: Reformulação Guiada de Trocas & Devoluções (`/comercial/trocas-devolucoes`)
- Integrar com a entidade oficial `SaleReturn`.
- Wizard de busca da venda original -> seleção de itens -> motivo -> destino do estoque (Retornar, Quarentena, Descarte) -> forma de restituição (Estorno, Crédito, Troca).

### Etapa 6: Comissões, Metas, Convênios & Vale-Presente
- **Comissões (`/comercial/comissoes`):** KPIs reais de comissão prevista vs realizada e extrato detalhado por vendedor.
- **Metas (`/comercial/metas`):** Progresso de metas por vendedor/filial com gráficos executivos.
- **Convênios (`/comercial/convenios`):** Aplicação de regras de desconto por empresa conveniada com integração ao `PricingGuard`.
- **Vale-Presente (`/comercial/vale-presente`):** Emissão, saldo em circulação e consumo no PDV como forma de pagamento segura.

### Etapa 7: Validação E2E, Builds e Documentação Final
- Executar build do backend `.NET 10` e typecheck/build do Next.js `14`.
- Gerar relatório final em `docs/architecture/COMMERCIAL_MODULE_FINAL_REPORT.md` e atualizar `walkthrough.md`.

---

## 2. Planos de Verificação

### Testes Automatizados
```bash
dotnet test backend/OticaSaas.sln
npm run typecheck
npm run build
```

### Validação Manual dos Fluxos
1. **Fluxo Orçamento -> Balcão -> PDV:** Criar Orçamento -> Aceitar -> Converter em Balcão -> Abrir no PDV -> Pagar com Cartão + Vale-Presente -> Finalizar Venda.
2. **Fluxo OS Óptica -> Kanban -> Modo TV:** Lançar OS -> Mover card no Kanban -> Verificar atualização instantânea no Modo TV (`/comercial/montagem/tv`).
3. **Fluxo Troca/Devolução:** Localizar Venda -> Devolver 1 item para Estoque em Quarentena -> Gerar Crédito do Cliente.
