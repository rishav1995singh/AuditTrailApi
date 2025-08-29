using System;
using System.Threading;
using System.Threading.Tasks;
using AuditTrail.Domain.Entities;
using AuditTrail.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AuditTrail.Infrastructure.Repositories
{
    public sealed class AuditRepository : IAuditRepository
    {
        private readonly AuditDbContext _db;

        public AuditRepository(AuditDbContext db)
        {
            _db = db;
        }

        public async Task SaveAsync(AuditRecord record, CancellationToken ct = default)
        {
            await _db.AuditRecords.AddAsync(record, ct);
            await _db.SaveChangesAsync(ct);
        }

        public Task<AuditRecord?> GetAsync(Guid id, CancellationToken ct = default)
        {
            return _db.AuditRecords
                      .Include(r => r.Changes)
                      .FirstOrDefaultAsync(r => r.Id == id, ct);
        }
    }
}
