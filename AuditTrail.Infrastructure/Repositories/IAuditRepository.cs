using System;
using System.Threading;
using System.Threading.Tasks;
using AuditTrail.Domain.Entities;

namespace AuditTrail.Infrastructure.Repositories
{
    public interface IAuditRepository
    {
        Task SaveAsync(AuditRecord record, CancellationToken ct = default);
        Task<AuditRecord?> GetAsync(Guid id, CancellationToken ct = default);
    }
}
