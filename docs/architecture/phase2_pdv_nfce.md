# Phase 2: PDV NFC-e - Placeholder documentation

## Comportamento Original (Placeholder NFC-e)

Antes da refatoração da Fase 2, a rota `/pdv/nfce` atuava apenas como um **placeholder**.

**Características Antigas:**
- Exibia uma mensagem de aviso: "Esta tela agora é fiscal (pós-venda). Nenhuma finalização é feita aqui."
- Fornecia um botão de navegação estático para voltar ao "/pdv".
- Não possuía nenhuma funcionalidade do PDV Balcão (não adicionava itens, não orçava, não vendia).
- Não realizava qualquer chamada comercial.

## Refatoração da Fase 2

A Fase 2 substituiu este placeholder pela importação do `PdvWorkspace`.
O workspace de NFC-e permite:
- Montar o carrinho (pesquisa de produtos, seleção de cliente/vendedor, vizualização de totais).
- No entanto, devido à configuração do `PdvCapabilities`, ele não possui integração fiscal ativa nem realiza emissões.
- Por questões de arquitetura e mitigação de risco de efeitos colaterais comerciais, todas as mutations do ciclo de vendas (como `/sales/draft` e `/sales/{id}/complete`) foram **completamente isoladas e bloqueadas** no modo NFC-e durante esta fase.
