using System;

namespace OticaSaas.Domain.Entities
{
    public class SupplierCandidate : AuditableEntity
    {
        public string Cnpj { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? StateRegistration { get; set; }
        public string? Address { get; set; }
        public string Status { get; set; } = "PENDING_REVIEW";
        public Guid ApprovedBy { get; set; }
        public DateTimeOffset? ApprovedAt { get; set; }
    }
}
