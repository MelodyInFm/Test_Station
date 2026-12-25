using Robust.Shared.Serialization;

namespace Content.Shared.Weapons.Ranged;

/// <summary>
/// Anatomical aiming zone selected by the shooter. Random preserves the
/// standard, non-locational hit behavior.
/// </summary>
[Serializable, NetSerializable]
public enum TargetBodyZone : byte
{
    Random,
    Head,
    Torso,
    LeftArm,
    RightArm,
    LeftLeg,
    RightLeg,
}
