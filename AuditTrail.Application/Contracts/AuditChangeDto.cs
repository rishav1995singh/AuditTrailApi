namespace AuditTrail.Application.Contracts
{
    public sealed class AuditChangeDto
    {
        public string Path { get; set; } = default!;
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
    }
}
