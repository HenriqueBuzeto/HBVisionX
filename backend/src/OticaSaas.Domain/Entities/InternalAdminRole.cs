using System;

namespace OticaSaas.Domain.Entities;

public sealed class InternalAdminRole : BaseEntity
{
    public string Name { get; set; } = string.Empty; // Master Owner, Supervisor Financeiro, Suporte N1, Suporte N2, Analista de Migração, Auditor, Somente Leitura
    public string Description { get; set; } = string.Empty;
}
