namespace Minimal.Domain.Common;

public abstract class BaseEntities
{
    public int CreatedBy { get; init; }
    public bool IsDeleted { get; protected set; }
}
