using System.Text.Json;
using AuditTrail.Domain.Enums;

namespace AuditTrail.Application.Contracts
{
    public sealed class AuditRequest
    {
        public AuditAction Action { get; set; }
        public string EntityName { get; set; } = default!;
        public string UserId { get; set; } = default!;
        public JsonElement? Before { get; set; }   // 👈 was object?
        public JsonElement? After { get; set; }    // 👈 was object?
    }
}
