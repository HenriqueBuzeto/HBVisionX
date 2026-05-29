namespace OticaSaas.Domain.Entities;

public class SellerProfile : TenantEntity
{
    public Guid UserId { get; set; }
    public decimal CommissionPercent { get; set; }
    public decimal MonthlyGoalAmount { get; set; }
    public string? Notes { get; set; }

    // Campos adicionais para perfil completo de vendedor
    public string? Avatar { get; set; } // URL do avatar
    public string? Role { get; set; } // Cargo (ex: "Vendedor", "Gerente", "Supervisor")
    public Guid? SupervisorId { get; set; } // ID do supervisor (outro seller_profile)
    public string? Status { get; set; } // Status (ex: "active", "inactive", "on_leave")
    public string? Color { get; set; } // Cor para UI (hex code)
    public int? Ranking { get; set; } // Ranking atual (posição no ranking)
    public decimal? KpiMonthlySales { get; set; } // KPI: vendas do mês
    public decimal? KpiMonthlyCommission { get; set; } // KPI: comissão do mês
    public int? KpiMonthlyDeals { get; set; } // KPI: número de vendas do mês
    public decimal? KpiGoalAchievedPercent { get; set; } // KPI: % da meta atingida

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public User? User { get; set; }
    public SellerProfile? Supervisor { get; set; }
}
