using System;

namespace OticaSaas.Domain.Entities;

public sealed class InternalAdminPermission : BaseEntity
{
    public string Key { get; set; } = string.Empty; // ex: admin.dashboard.view, admin.finance.cancel_invoice
    public string Description { get; set; } = string.Empty;
}
