namespace Sparkrock.Attendance.Domain.Common;

/// <summary>Base class for entities identified by a <see cref="Guid"/> surrogate key.</summary>
public abstract class Entity
{
    protected Entity(Guid id) => Id = id;

    // Parameterless ctor for the ORM materialiser.
    protected Entity()
    {
    }

    public Guid Id { get; protected init; }

    public override bool Equals(object? obj)
        => obj is Entity other && other.GetType() == GetType() && other.Id == Id && Id != Guid.Empty;

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}
