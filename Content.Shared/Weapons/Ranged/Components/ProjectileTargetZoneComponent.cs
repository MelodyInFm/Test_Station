using Content.Shared.Weapons.Ranged;
using Robust.Shared.GameStates;

namespace Content.Shared.Weapons.Ranged.Components;

/// <summary>
/// The anatomical zone the shooter was aiming at when this projectile was fired.
/// Stored on the projectile so later weapon state changes cannot alter its impact.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ProjectileTargetZoneComponent : Component
{
    [DataField, AutoNetworkedField]
    public TargetBodyZone Zone = TargetBodyZone.Random;
}
