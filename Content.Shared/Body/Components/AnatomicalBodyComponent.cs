using Robust.Shared.GameStates;

namespace Content.Shared.Body.Components;

/// <summary>
/// Records which leg organs the body's original anatomy included.
/// Flags remain set after amputation so a double amputee does not regain
/// normal movement merely because both leg entities are gone.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class AnatomicalBodyComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool HadLeftLeg;

    [DataField, AutoNetworkedField]
    public bool HadRightLeg;

    // Captured immediately before the first injury-driven movement refresh.
    // This preserves pre-existing movement modifiers when anatomical penalties
    // are recomputed from the movement event's neutral defaults.
    [DataField, AutoNetworkedField]
    public bool HasMovementBaseline;

    [DataField, AutoNetworkedField]
    public float BaseWalkSpeedModifier = 1f;

    [DataField, AutoNetworkedField]
    public float BaseSprintSpeedModifier = 1f;
}
