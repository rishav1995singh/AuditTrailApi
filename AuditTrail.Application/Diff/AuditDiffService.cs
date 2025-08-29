using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using AuditTrail.Application.Common;
using AuditTrail.Domain.Entities;
using AuditTrail.Domain.Enums;

namespace AuditTrail.Application.Diff
{
    public sealed class AuditDiffService : IAuditDiffService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.Never
        };

        public AuditRecord Compute(string entityName, string userId, AuditAction action, object? before, object? after)
        {
            var record = new AuditRecord
            {
                Timestamp = DateTimeOffset.UtcNow,
                UserId = userId,
                EntityName = entityName,
                Action = action
            };

            switch (action)
            {
                case AuditAction.Created:
                    AddAllValues(record, after, prefix: string.Empty);
                    break;

                case AuditAction.Deleted:
                    AddAllValues(record, before, prefix: string.Empty, asOldValues: true);
                    break;

                case AuditAction.Updated:
                default:
                    DiffObjects(record, before, after, path: string.Empty);
                    break;
            }

            return record;
        }

        private static void AddAllValues(AuditRecord record, object? obj, string prefix, bool asOldValues = false)
        {
            if (obj is null) return;

            var type = obj.GetType();

            // Simple leaf
            if (IsSimple(type))
            {
                record.Changes.Add(new AuditChange
                {
                    Path = NormalizePath(prefix),
                    OldValue = asOldValues ? Serialize(obj) : null,
                    NewValue = asOldValues ? null : Serialize(obj)
                });
                return;
            }

            // Dictionary support
            if (IsDictionary(type))
            {
                var dict = (IDictionary)obj;
                foreach (var key in dict.Keys)
                {
                    var child = dict[key];
                    AddAllValues(record, child, Combine(prefix, $"[{key}]"), asOldValues);
                }
                return;
            }

            // Enumerable support
            if (IsEnumerable(type))
            {
                int i = 0;
                foreach (var item in (IEnumerable)obj)
                {
                    AddAllValues(record, item, Combine(prefix, $"[{i++}]"), asOldValues);
                }
                return;
            }

            // Complex object: walk public properties (honor [AuditIgnore])
            foreach (var p in GetAuditableProperties(type))
            {
                var v = p.GetValue(obj);
                AddAllValues(record, v, Combine(prefix, p.Name), asOldValues);
            }
        }

        private static void DiffObjects(AuditRecord record, object? before, object? after, string path)
        {
            if (ReferenceEquals(before, after)) return;
            if (before is null && after is null) return;

            // Entire node added/removed/changed-type
            if (before is null || after is null)
            {
                record.Changes.Add(new AuditChange
                {
                    Path = NormalizePath(path),
                    OldValue = Serialize(before),
                    NewValue = Serialize(after)
                });
                return;
            }

            var bType = before.GetType();
            var aType = after.GetType();

            // Type changed
            if (bType != aType)
            {
                record.Changes.Add(new AuditChange
                {
                    Path = NormalizePath(path),
                    OldValue = Serialize(before),
                    NewValue = Serialize(after)
                });
                return;
            }

            // Simple leaf comparison
            if (IsSimple(bType))
            {
                if (!Equals(before, after))
                {
                    record.Changes.Add(new AuditChange
                    {
                        Path = NormalizePath(path),
                        OldValue = Serialize(before),
                        NewValue = Serialize(after)
                    });
                }
                return;
            }

            // Dictionary comparison
            if (IsDictionary(bType))
            {
                DiffDictionaries(record, (IDictionary)before, (IDictionary)after, path);
                return;
            }

            // Enumerable comparison
            if (IsEnumerable(bType))
            {
                DiffEnumerables(record, (IEnumerable)before, (IEnumerable)after, path);
                return;
            }

            // Complex object: property-by-property
            foreach (var p in GetAuditableProperties(bType))
            {
                var b = p.GetValue(before);
                var a = p.GetValue(after);
                DiffObjects(record, b, a, Combine(path, p.Name));
            }
        }

        private static void DiffEnumerables(AuditRecord record, IEnumerable before, IEnumerable after, string path)
        {
            var bList = before.Cast<object?>().ToList();
            var aList = after.Cast<object?>().ToList();
            var max = Math.Max(bList.Count, aList.Count);

            for (int i = 0; i < max; i++)
            {
                var b = i < bList.Count ? bList[i] : null;
                var a = i < aList.Count ? aList[i] : null;
                DiffObjects(record, b, a, Combine(path, $"[{i}]"));
            }
        }

        private static void DiffDictionaries(AuditRecord record, IDictionary before, IDictionary after, string path)
        {
            var bKeys = before.Keys.Cast<object>().Select(k => k?.ToString() ?? string.Empty).ToHashSet();
            var aKeys = after.Keys.Cast<object>().Select(k => k?.ToString() ?? string.Empty).ToHashSet();

            // Keys present in either side
            var allKeys = bKeys.Union(aKeys);

            foreach (var key in allKeys)
            {
                var hasB = bKeys.Contains(key);
                var hasA = aKeys.Contains(key);

                var bVal = hasB ? before[key] : null;
                var aVal = hasA ? after[key] : null;

                DiffObjects(record, bVal, aVal, Combine(path, $"[{key}]"));
            }
        }

        private static IEnumerable<PropertyInfo> GetAuditableProperties(Type t) =>
            t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
             .Where(p => p.CanRead && !Attribute.IsDefined(p, typeof(AuditIgnoreAttribute)));

        private static bool IsSimple(Type t)
        {
            t = Nullable.GetUnderlyingType(t) ?? t;
            return t.IsPrimitive
                   || t.IsEnum
                   || t == typeof(string)
                   || t == typeof(decimal)
                   || t == typeof(DateTime)
                   || t == typeof(DateTimeOffset)
                   || t == typeof(Guid)
                   || t == typeof(TimeSpan);
        }

        private static bool IsEnumerable(Type t)
        {
            if (t == typeof(string)) return false;
            return typeof(IEnumerable).IsAssignableFrom(t) && !IsDictionary(t);
        }

        private static bool IsDictionary(Type t)
        {
            return typeof(IDictionary).IsAssignableFrom(t)
                   || t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDictionary<,>));
        }

        private static string? Serialize(object? v)
        {
            if (v is null) return null;
            var type = v.GetType();
            if (IsSimple(type))
                return Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture);

            return JsonSerializer.Serialize(v, JsonOptions);
        }

        private static string Combine(string prefix, string segment)
            => string.IsNullOrEmpty(prefix) ? segment : $"{prefix}.{segment}";

        private static string NormalizePath(string path)
            => string.IsNullOrWhiteSpace(path) ? "$" : path;
    }
}
