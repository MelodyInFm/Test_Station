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
}
