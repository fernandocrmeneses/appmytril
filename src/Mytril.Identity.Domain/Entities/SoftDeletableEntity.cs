namespace Mytril.Identity.Domain.Entities;

public abstract class SoftDeletableEntity
{
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    protected void MarkDeleted(Guid deletedBy)
    {
        DeletedAt = DateTime.UtcNow;
        DeletedBy = deletedBy;
    }

    protected void Restore()
    {
        DeletedAt = null;
        DeletedBy = null;
    }
}
