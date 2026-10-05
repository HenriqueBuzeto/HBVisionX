# Plano de Especificações Técnicas - Sprint 2.2

## Impressão Premium, Homologação Visual e Manutenção Avançada de Vendas

Este documento estabelece as diretrizes arquiteturais, o escopo de entregáveis e a estratégia de implementação e testes para a **Sprint 2.2** do ÓticaSaaS. Mantendo o isolamento absoluto de provedores fiscais reais (Focus, SEFAZ, ACBr), o objetivo desta etapa é refinar a experiência do operador, a homologação visual de documentos térmicos (58mm/80mm) e a governança administrativa das vendas finalizadas no PDV.

---

## 1. Escopo e Objetivos

### 1.1 Dentro do Escopo
- **Visualização & Preview Fiel:** Renderizações térmicas ajustadas para bobinas de 58mm e 80mm com alinhamento rigoroso de colunas e texto.
- **Preview HTML:** Interface prévia de visualização no frontend que simula fielmente a bobina térmica correspondente.
- **Evolução do Engine de Templates:** Substituição do parser manual baseado em split de strings por desserialização XML estruturada (via `System.Xml.Serialization` ou `System.Xml.Linq`).
- **Documentos Cobertos:**
  - Venda Não Fiscal (Cupom Auxiliar de Venda)
  - Venda Fiscal Simulada (NFC-e Simulada com chave e protocolo fictícios)
  - Segunda Via (Reimpressão de venda)
  - Comprovante de Recebimento de Parcela
  - Comprovante de Estorno/Cancelamento de Parcela
  - Abertura de Caixa (Detalhamento de fundos)
  - Fechamento de Caixa (Resumo e conciliação por método)
  - Cancelamento de Venda
  - Contingência Simulada pendente de transmissão
- **Manutenção Avançada de Vendas (API / Tela):**
  - Listagem com filtros por data, cliente, filial, operador e status (operacional e status fiscal simulado).
  - Visualização de metadados: XML gerado, logs de transmissão, auditoria, movimentos de caixa e estoque relacionados.
  - Reimpressão sob demanda.
- **Painel de Contingência Simulada:**
  - Painel administrativo listando notas em fila de contingência (`contingency_pending`).
  - Histórico de tentativas e erros do Worker.
  - Ação manual de reprocessamento (forçar reenvio simulado).

### 1.2 Fora do Escopo
- Deploy em produção ou Git remoto durante a fase ativa da sprint.
- Comunicação de rede externa ou APIs de homologação da Focus NFe, ACBr ou SEFAZ.
- Assinatura digital real baseada em certificados A1/A3.
- Cancelamentos parciais de itens de venda ou devoluções de venda fiscais reais.

---

## 2. Desenho Arquitetural

### 2.1 Refatoração dos Motores de Template
Para abolir o parsing frágil por linhas de string em `HtmlDocumentRenderer` e `EscPosDocumentRenderer`, introduziremos uma modelagem fortemente tipada para representar os dados do documento a ser impresso.

```mermaid
graph TD
    Sale[Entidade Venda] --> DTO[DocumentPrintDto]
    DTO --> XmlSerializer[XmlSerializer]
    XmlSerializer --> XML[XML Estruturado]
    XML --> XMLDocument[XDocument / XmlDocument]
    XMLDocument --> HTMLRenderer[HtmlDocumentRenderer]
    XMLDocument --> EscPosRenderer[EscPosDocumentRenderer]
    HTMLRenderer --> HTML[Bobina Preview 58mm/80mm]
    EscPosRenderer --> Bytes[Bytes de Impressora Térmica]
```

#### Modelo de Dados Unificado para Impressão (`DocumentPrintDto`)
Criaremos estruturas serializáveis para os dados do cupom:
```csharp
[XmlRoot("DocumentoImpressao")]
public class DocumentPrintDto
{
    public string TipoDocumento { get; set; } = string.Empty;
    public string Disclaimer { get; set; } = string.Empty;
    public string Cabecalho { get; set; } = string.Empty;
    public string FilialNome { get; set; } = string.Empty;
    public string FilialCnpj { get; set; } = string.Empty;
    public string FilialEndereco { get; set; } = string.Empty;
    public string VendaNumero { get; set; } = string.Empty;
    public DateTimeOffset DataEmissao { get; set; }
    
    [XmlArray("Itens")]
    [XmlArrayItem("Item")]
    public List<PrintItemDto> Itens { get; set; } = new();
    
    [XmlArray("Pagamentos")]
    [XmlArrayItem("Pagamento")]
    public List<PrintPaymentDto> Pagamentos { get; set; } = new();
    
    public decimal Subtotal { get; set; }
    public decimal Desconto { get; set; }
    public decimal Total { get; set; }
    public decimal ValorPago { get; set; }
    public decimal Troco { get; set; }
    
    // Dados Fiscais Simulado (NFC-e)
    public string? ChaveAcesso { get; set; }
    public string? Protocolo { get; set; }
    public string? StatusSefazSimulado { get; set; }
}
```

O `DocumentTemplateService` passará a utilizar este DTO para serializar para XML, e os renderizadores utilizarão o XML fortemente tipado para fazer o parsing via LINQ to XML (`XDocument`).

---

## 3. Endpoints e APIs da Manutenção de Vendas

Adicionaremos rotas específicas no `SalesController` para a administração operacional do PDV:

### 3.1 Vendas e Auditoria
- **`GET /api/sales/maintenance`**
  - Query Parameters: `startDate`, `endDate`, `customerId`, `branchId`, `status`, `fiscalStatus`, `sellerId`, `page`, `pageSize`.
  - Retorna listagem detalhada de vendas.
- **`GET /api/sales/{id}/maintenance-details`**
  - Retorna o detalhamento completo de uma venda:
    - Itens, pagamentos e recebíveis associados.
    - Logs de movimentação de estoque (`StockMovement`) e caixa (`CashMovement`).
    - Histórico de status (`SaleStatusHistory`).
    - Metadados do documento fiscal associado (xml, protocolo, status).

### 3.2 Visualização e Reimpressão
- **`GET /api/sales/{id}/reprint/html?format=80mm`**
  - Retorna o HTML pré-renderizado formatado para preview na bobina de 58mm ou 80mm.
- **`GET /api/sales/{id}/reprint/escpos?format=80mm`**
  - Retorna o array de bytes em base64 com os comandos ESC/POS prontos para envio direto à porta serial ou USB da impressora térmica.

### 3.3 Dashboard de Contingência Simulada
- **`GET /api/fiscal-dashboard/contingency-queue`**
  - Lista todos os `FiscalDocument` em status `contingency_pending`.
- **`POST /api/fiscal-dashboard/reprocess/{id}`**
  - Força a chamada do `MockFiscalProvider` para o documento específico, gerando a tentativa imediata de transmissão e atualizando status/logs na hora.

---

## 4. Matriz de Validação e Testes

### 4.1 Testes Automatizados (Integração)
No projeto de testes da API, adicionaremos novos testes focados na estabilidade dos renderizadores e APIs de listagem:
1. **`RenderHtml_DoesNotThrow_WithVariousXmlInputs`**: Garante que o renderizador HTML processe XMLs vazios, com tags adicionais ou ausentes sem quebrar.
2. **`RenderEscPos_OutputsCorrectAlignments_For58mmAnd80mm`**: Valida a extensão horizontal correta do conteúdo impresso.
3. **`GetMaintenanceDetails_ReturnsCompleteAuditTrail`**: Assegura que o endpoint de detalhes agregue todas as relações operacionais (estoque, caixa, financeiro).
4. **`ReprocessContingencyManual_TriggersTransmissionAndLogs`**: Verifica o acionamento forçado do processamento de contingência via API.

### 4.2 Testes Manuais (Homologação Operacional)
- Execução do suite de testes de runtime Postgres adaptado para validar a emissão de cupons de fechamento e abertura de caixa térmicos.
- Preview visual das páginas renderizadas em HTML simulando largura de 300px (58mm) e 400px (80mm) para validação estética de quebra de linhas.
