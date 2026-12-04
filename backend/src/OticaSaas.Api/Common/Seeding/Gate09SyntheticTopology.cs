using System;

namespace OticaSaas.Api.Common.Seeding;

public static class Gate09SyntheticTopology
{
    // Identificadores Determinísticos Exclusivos para o Gate 09 (UUID v4 novos, sem colisão com dados demo)
    // -------------------------------------------------------------
    // Ótica A — Visão Nobre (Tenant Independente, 1 Filial)
    public static readonly Guid TenantA_Id = Guid.Parse("a0000000-9999-4444-8888-000000000001");
    public static readonly Guid BranchA1_Id = Guid.Parse("a0000000-9999-4444-8888-000000000011");
    public static readonly Guid WarehouseA1_Id = Guid.Parse("a0000000-9999-4444-8888-000000000021");
    public static readonly Guid CashRegisterA1_Id = Guid.Parse("a0000000-9999-4444-8888-000000000031");

    // Ótica B — Rede Cristal (Tenant Independente, Matriz + Filial Shopping)
    public static readonly Guid TenantB_Id = Guid.Parse("b0000000-9999-4444-8888-000000000002");
    public static readonly Guid BranchB1_Matriz_Id = Guid.Parse("b0000000-9999-4444-8888-000000000011");
    public static readonly Guid WarehouseB1_Id = Guid.Parse("b0000000-9999-4444-8888-000000000021");
    public static readonly Guid CashRegisterB1_Id = Guid.Parse("b0000000-9999-4444-8888-000000000031");

    public static readonly Guid BranchB2_Shopping_Id = Guid.Parse("b0000000-9999-4444-8888-000000000012");
    public static readonly Guid WarehouseB2_Id = Guid.Parse("b0000000-9999-4444-8888-000000000022");
    public static readonly Guid CashRegisterB2_Id = Guid.Parse("b0000000-9999-4444-8888-000000000032");

    // Credenciais e Usuários Sintéticos de Teste (Domínio reservado .test / .example)
    public const string DefaultSyntheticPassword = "Gate09!SyntheticPassword#2026";

    // Usuários Ótica A
    public const string UserA_Gerente_Email = "gerente.visao@test.example";
    public const string UserA_Vendedor_Email = "vendedor.visao@test.example";
    public const string UserA_Caixa_Email = "caixa.visao@test.example";
    public const string UserA_Restrito_Email = "restrito.visao@test.example"; // Sem permissão financeira

    // Usuários Ótica B
    public const string UserB_Diretor_Email = "diretor.cristal@test.example"; // Acesso total rede
    public const string UserB_GerenteMatriz_Email = "gerente.matriz.cristal@test.example";
    public const string UserB_GerenteShopping_Email = "gerente.shopping.cristal@test.example"; // Restrito filial 2
    public const string UserB_VendedorMatriz_Email = "vendedor.matriz.cristal@test.example";
    public const string UserB_VendedorShopping_Email = "vendedor.shopping.cristal@test.example";
    public const string UserB_CaixaMatriz_Email = "caixa.matriz.cristal@test.example";
    public const string UserB_CaixaShopping_Email = "caixa.shopping.cristal@test.example";

    // Clientes Sintéticos Pré-configurados
    public static readonly Guid CustomerA_ComCredito_Id = Guid.Parse("a0000000-cccc-4444-8888-000000000001");
    public static readonly Guid CustomerA_SemCredito_Id = Guid.Parse("a0000000-cccc-4444-8888-000000000002");

    public static readonly Guid CustomerB_ComCredito_Id = Guid.Parse("b0000000-cccc-4444-8888-000000000001");
    public static readonly Guid CustomerB_SemCredito_Id = Guid.Parse("b0000000-cccc-4444-8888-000000000002");

    // Produtos Sintéticos
    public static readonly Guid ProductA_ArmacaoRayban_Id = Guid.Parse("a0000000-dddd-4444-8888-000000000001");
    public static readonly Guid ProductA_LenteEssilor_Id = Guid.Parse("a0000000-dddd-4444-8888-000000000002");
    public static readonly Guid ProductA_SolarOakley_Id = Guid.Parse("a0000000-dddd-4444-8888-000000000003");
    public static readonly Guid ProductA_AcessorioLimpeza_Id = Guid.Parse("a0000000-dddd-4444-8888-000000000004");

    public static readonly Guid ProductB_ArmacaoPrada_Id = Guid.Parse("b0000000-dddd-4444-8888-000000000001");
    public static readonly Guid ProductB_LenteZeiss_Id = Guid.Parse("b0000000-dddd-4444-8888-000000000002");
    public static readonly Guid ProductB_SolarRayban_Id = Guid.Parse("b0000000-dddd-4444-8888-000000000003");
    public static readonly Guid ProductB_AcessorioEstojo_Id = Guid.Parse("b0000000-dddd-4444-8888-000000000004");

    // Laboratórios Sintéticos
    public static readonly Guid LabA_Id = Guid.Parse("a0000000-eeee-4444-8888-000000000001");
    public static readonly Guid LabB_Id = Guid.Parse("b0000000-eeee-4444-8888-000000000001");

    // Médicos Sintéticos
    public static readonly Guid DoctorA_Id = Guid.Parse("a0000000-ffff-4444-8888-000000000001");
    public static readonly Guid DoctorB_Id = Guid.Parse("b0000000-ffff-4444-8888-000000000001");
}

