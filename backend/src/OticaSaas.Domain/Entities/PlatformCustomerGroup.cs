using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

/// <summary>
/// Grupo econômico ou rede de óticas no nível da plataforma SaaS.
/// Não confunde com CustomerGroup que é agrupamento de clientes finais do ERP.
/// </summary>
public sealed class PlatformCustomerGroup : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }

    /// <summary>
    /// active, suspended, canceled
    /// </summary>
    public string Status { get; set; } = "active";

    /// <summary>
    /// Observações e anotações corporativas
    /// </summary>
    public string? Notes { get; set; }

    // Relações
    public ICollection<PlatformLegalEntity> LegalEntities { get; set; } = [];
    public ICollection<SaasContract> Contracts { get; set; } = [];
}
