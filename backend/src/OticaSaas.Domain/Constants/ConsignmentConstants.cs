namespace OticaSaas.Domain.Constants;

public static class ConsignmentConstants
{
    // Modalidades
    public const string ModalityInbound = "INBOUND_CONSIGNMENT";   // Mercadorias de terceiros/fornecedores na ótica
    public const string ModalityOutbound = "OUTBOUND_CONSIGNMENT"; // Mercadorias próprias enviadas a parceiros

    // Status do Contrato / Acordo
    public const string StatusDraft = "DRAFT";
    public const string StatusActive = "ACTIVE";
    public const string StatusSuspended = "SUSPENDED";
    public const string StatusSettlementPending = "SETTLEMENT_PENDING";
    public const string StatusSettling = "SETTLING";
    public const string StatusCompleted = "COMPLETED";
    public const string StatusCancelled = "CANCELLED";
    public const string StatusException = "EXCEPTION";

    // Status Fiscal do Documento Consignado
    public const string FiscalStatusNotRequired = "NOT_REQUIRED";
    public const string FiscalStatusAwaitingIssue = "AWAITING_ISSUE";
    public const string FiscalStatusAuthorized = "AUTHORIZED";
    public const string FiscalStatusRejected = "REJECTED";
    public const string FiscalStatusCancelled = "CANCELLED";
    public const string FiscalStatusDevolucaoSimbolicaPendente = "PENDING_SYMBOLIC_RETURN";

    // CFOPs canônicos de Consignação Mercantil (Ajuste SINIEF 02/93, Portaria SRE 41/2023 e RICMS/SP)
    // 1. Remessas e Entradas em Consignação
    public const string CfopEntradaConsignacaoEstadual = "1917";      // Entrada de mercadoria recebida em consignação mercantil
    public const string CfopEntradaConsignacaoInterestadual = "2917";
    public const string CfopRemessaConsignacaoEstadual = "5917";      // Remessa de mercadoria em consignação mercantil
    public const string CfopRemessaConsignacaoInterestadual = "6917";

    // 2. Devoluções Físicas
    public const string CfopDevolucaoFisicaConsignatarioEstadual = "5918";     // Devolução física de mercadoria recebida em consignação
    public const string CfopDevolucaoFisicaConsignatarioInterestadual = "6918";
    public const string CfopDevolucaoFisicaConsignanteEstadual = "1918";       // Devolução física de mercadoria remetida em consignação
    public const string CfopDevolucaoFisicaConsignanteInterestadual = "2918";

    // 3. Venda ao Consumidor / Terceiro pelo Consignatário (Mercadoria recebida em consignação)
    public const string CfopVendaConsignatarioEstadual = "5115";      // Venda de mercadoria adquirida ou recebida de terceiros, recebida anteriormente em consignação mercantil
    public const string CfopVendaConsignatarioInterestadual = "6115";

    // 4. Devolução Simbólica por Ocasião da Venda (Consignatário emite para o consignante)
    public const string CfopDevolucaoSimbolicaEstadual = "5919";      // Devolução simbólica de mercadoria vendida ou utilizada em processo industrial, recebida anteriormente em consignação
    public const string CfopDevolucaoSimbolicaInterestadual = "6919";

    // 5. Faturamento / Venda Efetiva pelo Consignante (Por ocasião da venda pelo consignatário)
    public const string CfopVendaEfetivaConsignantePropriaEstadual = "5113";        // Venda de produção do estabelecimento remetida anteriormente em consignação mercantil
    public const string CfopVendaEfetivaConsignantePropriaInterestadual = "6113";
    public const string CfopVendaEfetivaConsignanteTerceirosEstadual = "5114";      // Venda de mercadoria adquirida ou recebida de terceiros remetida anteriormente em consignação mercantil
    public const string CfopVendaEfetivaConsignanteTerceirosInterestadual = "6114";

    // 6. Compra Efetiva pelo Consignatário (Registro da NF-e emitida pelo consignante)
    public const string CfopCompraEfetivaConsignatarioEstadual = "1113";      // Compra para comercialização de mercadoria recebida anteriormente em consignação mercantil
    public const string CfopCompraEfetivaConsignatarioInterestadual = "2113";

    // Permissões
    public const string PermissionView = "consignment.view";
    public const string PermissionCreate = "consignment.create";
    public const string PermissionActivate = "consignment.activate";
    public const string PermissionSale = "consignment.sale";
    public const string PermissionReturn = "consignment.return";
    public const string PermissionSettle = "consignment.settle";
    public const string PermissionCancel = "consignment.cancel";
}

