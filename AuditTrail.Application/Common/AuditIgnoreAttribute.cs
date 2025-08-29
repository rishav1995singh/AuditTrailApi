using System;


namespace AuditTrail.Application.Common
{
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class AuditIgnoreAttribute : Attribute
    {
    }
}