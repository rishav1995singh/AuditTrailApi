using System.Collections.Generic;
using AuditTrail.Domain.Entities;
using AuditTrail.Domain.Enums;


namespace AuditTrail.Application.Diff
{
    public interface IAuditDiffService
    {
        /// Computes the diff between before and after objects.
        /// Returns an AuditRecord containing only changed fields and metadata.
        AuditRecord Compute(string entityName, string userId, AuditAction action, object? before, object? after);
    }
}