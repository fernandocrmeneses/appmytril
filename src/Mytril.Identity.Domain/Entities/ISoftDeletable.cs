namespace Mytril.Identity.Domain.Entities;

public interface ISoftDeletable
{
    DateTime? DeletedAt { get; }
    Guid? DeletedBy { get; }
    bool IsDeleted { get; }
}
