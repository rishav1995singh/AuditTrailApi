using System;
using System.Collections.Generic;
using AuditTrail.Domain.Enums;


namespace AuditTrail.Domain.Entities
{
    public sealed class AuditRecord
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTimeOffset Timestamp { get; set; }
        public string UserId { get; set; } = default!;
        public string EntityName { get; set; } = default!;
        public AuditAction Action { get; set; }


        public ICollection<AuditChange> Changes { get; set; } = new List<AuditChange>();
    }
}