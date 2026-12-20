namespace CleanArch.Domain.Common;

public abstract class BaseEntity<TKey> : AuditableEntity
{
    public TKey Id { get; set; }

}