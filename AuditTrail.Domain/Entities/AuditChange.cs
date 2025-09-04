using System;


namespace AuditTrail.Domain.Entities
{
    public sealed class AuditChange
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid AuditRecordId { get; set; }


        public string Path { get; set; } = default!;


        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
    }
}