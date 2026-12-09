using Engine.Core.Determinism;
using Engine.Core.Math;

namespace GameProject.Characters.Movement;

public struct CharacterMovement : IDeterministicState
{
    public Fixed32 Speed { get; private set; }

    public FixedVector2 MoveDirection { get; private set; }

    public FixedVector2 FacingDirection { get; private set; }

    public CharacterMovement(
        Fixed32 speed,
        FixedVector2 initialFacingDirection)
    {
        if (speed <= Fixed32.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(speed));
        }

        if (initialFacingDirection.LengthSquared() == Fixed32.Zero)
        {
            throw new ArgumentException(
                "Initial facing direction must not be zero.",
                nameof(initialFacingDirection));
        }

        Speed = speed;
        MoveDirection = FixedVector2.Zero;
        FacingDirection = initialFacingDirection.Normalize();
    }

    public void SetMoveDirection(FixedVector2 direction)
    {
        MoveDirection = direction;

        if (direction.LengthSquared() > Fixed32.Zero)
        {
            FacingDirection = direction.Normalize();
        }
    }

    public void SetSpeed(Fixed32 speed)
    {
        if (speed <= Fixed32.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(speed));
        }

        Speed = speed;
    }

    public void AddToHash(
        ref DeterministicStateHasher hasher)
    {
        hasher.AddFixed32(Speed);
        hasher.AddFixedVector2(MoveDirection);
        hasher.AddFixedVector2(FacingDirection);
    }
}