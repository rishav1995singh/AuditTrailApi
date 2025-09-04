using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AuditTrail.Application.Contracts;
using AuditTrail.Application.Diff;
using AuditTrail.Infrastructure.Repositories;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace AuditTrail.Api.Controllers
{
    [ApiController]
    [Route("api/audit")]
    [Produces("application/json")]
    public sealed class AuditController : ControllerBase
    {
        private readonly IAuditDiffService _diff;
        private readonly IAuditRepository _repo;
        private readonly IValidator<AuditRequest> _validator;

        public AuditController(
            IAuditDiffService diff,
            IAuditRepository repo,
            IValidator<AuditRequest> validator)
        {
            _diff = diff;
            _repo = repo;
            _validator = validator;
        }

        // --- Helpers: convert JsonElement? -> plain .NET objects (no indexers) ---
        private static object? FromJsonElement(JsonElement? element)
        {
            if (element is null) return null;
            return ToPlainObject(element.Value);
        }

        private static object? ToPlainObject(JsonElement e)
        {
            switch (e.ValueKind)
            {
                case JsonValueKind.Object:
                    {
                        var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
                        foreach (var prop in e.EnumerateObject())
                            dict[prop.Name] = ToPlainObject(prop.Value);
                        return dict;
                    }
                case JsonValueKind.Array:
                    {
                        var list = new List<object?>();
                        foreach (var item in e.EnumerateArray())
                            list.Add(ToPlainObject(item));
                        return list;
                    }
                case JsonValueKind.String:
                    return e.GetString();
                case JsonValueKind.Number:
                    if (e.TryGetInt64(out var l)) return l;
                    if (e.TryGetDouble(out var d)) return d;
                    return e.GetDecimal();
                case JsonValueKind.True:
                    return true;
                case JsonValueKind.False:
                    return false;
                case JsonValueKind.Null:
                case JsonValueKind.Undefined:
                default:
                    return null;
            }
        }
        // --- End helpers ---

        /// <summary>
        /// Compares before/after payloads based on action and records the audit entry.
        /// </summary>
        [HttpPost("compare")]
        [ProducesResponseType(typeof(AuditResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Compare([FromBody] AuditRequest request, CancellationToken ct = default)
        {
            var validation = await _validator.ValidateAsync(request, ct);
            if (!validation.IsValid)
                return BadRequest(new { errors = validation.Errors.Select(e => e.ErrorMessage) });

            // Convert JsonElement? -> plain objects for reflection-based diff
            var beforeObj = FromJsonElement(request.Before);
            var afterObj = FromJsonElement(request.After);

            var record = _diff.Compute(request.EntityName, request.UserId, request.Action, beforeObj, afterObj);
            await _repo.SaveAsync(record, ct);

            var response = new AuditResponse
            {
                Id = record.Id,
                EntityName = record.EntityName,
                UserId = record.UserId,
                Action = record.Action,
                Timestamp = record.Timestamp.ToString("O"),
                Changes = record.Changes
                    .Select(c => new AuditChangeDto
                    {
                        Path = c.Path,
                        OldValue = c.OldValue,
                        NewValue = c.NewValue
                    })
                    .ToList()
            };

            return Ok(response);
        }

        /// <summary>
        /// Retrieves a stored audit record by its Id.
        /// </summary>
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(AuditResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById([FromRoute] Guid id, CancellationToken ct = default)
        {
            var rec = await _repo.GetAsync(id, ct);
            if (rec is null) return NotFound();

            var response = new AuditResponse
            {
                EntityName = rec.EntityName,
                UserId = rec.UserId,
                Action = rec.Action,
                Timestamp = rec.Timestamp.ToString("O"),
                Changes = rec.Changes.Select(c => new AuditChangeDto
                {
                    Path = c.Path,
                    OldValue = c.OldValue,
                    NewValue = c.NewValue
                }).ToList()
            };

            return Ok(response);
        }
    }
}
