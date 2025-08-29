using AuditTrail.Domain.Enums;

namespace AuditTrail.Application.Contracts
{
    public sealed class AuditResponse
    {
        public string EntityName { get; set; } = default!;
        public string UserId { get; set; } = default!;
        public AuditAction Action { get; set; }
        public string Timestamp { get; set; } = default!;
        public IReadOnlyCollection<AuditChangeDto> Changes { get; set; } = new List<AuditChangeDto>();
    }
}
