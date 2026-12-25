using Robust.Shared.GameStates;

namespace Content.Shared.Body.Components;

/// <summary>
/// Stores persistent, anatomical injury on an individual organ entity.
/// Damage is separated by tissue type so that structural injury, circulation,
/// nerve function, and pain signaling are not conflated.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class AnatomicalPartComponent : Component
{
    /// <summary>Soft tissue damage, from 0 (intact) to 100 (destroyed).</summary>
    [DataField, AutoNetworkedField]
    public float SoftTissueDamage;

    /// <summary>Bone damage, from 0 (intact) to 100 (destroyed).</summary>
    [DataField, AutoNetworkedField]
    public float BoneDamage;

    /// <summary>Vascular damage, from 0 (intact) to 100 (severely disrupted).</summary>
    [DataField, AutoNetworkedField]
    public float VascularDamage;

    /// <summary>Nerve damage, from 0 (intact) to 100 (completely interrupted).</summary>
    [DataField, AutoNetworkedField]
    public float NerveDamage;

    /// <summary>
    /// Local wound bleeding added to the containing body's normal bleed tick.
    /// This decays through the same clotting/reduction rule as ordinary bleeding.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float WoundBleedRate;

    /// <summary>The current containing body. Maintained by organ insertion/removal events.</summary>
    [ViewVariables]
    public EntityUid? ContainingBody;
}
