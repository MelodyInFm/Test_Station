using Content.Shared.Body;
using Content.Shared.Damage;
using Content.Shared.Body.Components;
using Content.Shared.Body.Events;
using Content.Shared.Rejuvenate;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Weapons.Ranged;
using Robust.Shared.Random;

namespace Content.Shared.Body.Systems;

/// <summary>
/// Owns injury state on individual organ entities and connects local wounds to
/// the body's existing bloodstream. It deliberately does not create a second
/// blood reservoir or a second global damage model.
/// </summary>
public sealed class AnatomicalPartSystem : EntitySystem
{
    private const float BleedPerVascularDamage = 0.05f;
    private const float MaxLocalBleedRate = 5f;

    [Dependency] private BodySystem _body = default!;
    [Dependency] private BloodstreamSystem _bloodstream = default!;
    [Dependency] private MovementSpeedModifierSystem _movement = default!;
    [Dependency] private IRobustRandom _random = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<AnatomicalPartComponent, OrganGotInsertedEvent>(OnOrganInserted);
        SubscribeLocalEvent<AnatomicalPartComponent, OrganGotRemovedEvent>(OnOrganRemoved);
        SubscribeLocalEvent<BloodstreamComponent, BleedModifierEvent>(OnBleedModifier);
        SubscribeLocalEvent<BodyComponent, RejuvenateEvent>(OnRejuvenate);
        SubscribeLocalEvent<MovementSpeedModifierComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshMovementSpeed);
    }

    /// <summary>
    /// Applies additional injury to an anatomical part. Values are additive
    /// damage points and are clamped to the supported 0-100 range.
    /// Vascular injury creates a local wound bleed source.
    /// </summary>
    public bool ApplyTrauma(
        EntityUid organ,
        float softTissueDamage,
        float boneDamage,
        float vascularDamage,
        float nerveDamage)
    {
        if (!TryComp<AnatomicalPartComponent>(organ, out var part))
            return false;

        var oldVascular = part.VascularDamage;
        part.SoftTissueDamage = AddDamage(part.SoftTissueDamage, softTissueDamage);
        part.BoneDamage = AddDamage(part.BoneDamage, boneDamage);
        part.VascularDamage = AddDamage(part.VascularDamage, vascularDamage);
        part.NerveDamage = AddDamage(part.NerveDamage, nerveDamage);

        var vascularDelta = part.VascularDamage - oldVascular;
        if (vascularDelta > 0)
            part.WoundBleedRate = Math.Clamp(part.WoundBleedRate + vascularDelta * BleedPerVascularDamage, 0, MaxLocalBleedRate);

        Dirty(organ, part);
        RefreshContainingBodyMovement(organ, part);
        return true;
    }

    /// <summary>
    /// Repairs a specified amount of tissue damage. Vascular repair also
    /// reduces the corresponding active local wound bleed.
    /// </summary>
    public bool TreatTrauma(
        EntityUid organ,
        float softTissueHealing,
        float boneHealing,
        float vascularHealing,
        float nerveHealing)
    {
        if (!TryComp<AnatomicalPartComponent>(organ, out var part))
            return false;

        var oldVascular = part.VascularDamage;
        part.SoftTissueDamage = RemoveDamage(part.SoftTissueDamage, softTissueHealing);
        part.BoneDamage = RemoveDamage(part.BoneDamage, boneHealing);
        part.VascularDamage = RemoveDamage(part.VascularDamage, vascularHealing);
        part.NerveDamage = RemoveDamage(part.NerveDamage, nerveHealing);

        if (oldVascular > 0)
            part.WoundBleedRate *= part.VascularDamage / oldVascular;

        Dirty(organ, part);
        RefreshContainingBodyMovement(organ, part);
        return true;
    }

    /// <summary>
    /// Converts a projectile's selected body zone and dealt damage into
    /// localized injury on the matching organ entity. Random targeting keeps
    /// the legacy aggregate-damage behavior and does not invent a hit location.
    /// </summary>
    public bool ApplyProjectileTrauma(EntityUid body, TargetBodyZone zone, DamageSpecifier damage)
    {
        var category = zone switch
        {
            TargetBodyZone.Head => "Head",
            TargetBodyZone.Torso => "Torso",
            TargetBodyZone.LeftArm => "ArmLeft",
            TargetBodyZone.RightArm => "ArmRight",
            TargetBodyZone.LeftLeg => "LegLeft",
            TargetBodyZone.RightLeg => "LegRight",
            _ => null,
        };

        if (category == null || !HasComp<BodyComponent>(body))
            return false;

        var softTissue = 0f;
        var bone = 0f;
        var vascular = 0f;
        var nerve = 0f;

        foreach (var (type, value) in DamageSpecifier.GetPositive(damage).DamageDict)
        {
            var points = value.Float();
            if (points <= 0)
                continue;

            switch (type.ToString())
            {
                case "Blunt":
                    softTissue += points * 0.6f;
                    bone += points * 0.45f;
                    vascular += points * 0.08f;
                    nerve += points * 0.04f;
                    break;
                case "Slash":
                    softTissue += points * 0.7f;
                    bone += points * 0.03f;
                    vascular += points * 0.45f;
                    nerve += points * 0.12f;
                    break;
                case "Piercing":
                    softTissue += points * 0.45f;
                    bone += points * 0.12f;
                    vascular += points * 0.6f;
                    nerve += points * 0.18f;
                    break;
                case "Heat":
                    softTissue += points * 0.8f;
                    vascular += points * 0.12f;
                    nerve += points * 0.08f;
                    break;
                case "Cold":
                    softTissue += points * 0.25f;
                    vascular += points * 0.15f;
                    nerve += points * 0.1f;
                    break;
                case "Shock":
                    softTissue += points * 0.15f;
                    vascular += points * 0.05f;
                    nerve += points * 0.8f;
                    break;
                case "Caustic":
                    softTissue += points * 0.8f;
                    vascular += points * 0.2f;
                    nerve += points * 0.1f;
                    break;
            }
        }

        if (softTissue + bone + vascular + nerve <= 0)
            return false;

        foreach (var organ in _body.EnumerateOrgans<AnatomicalPartComponent>(body))
        {
            if (organ.Comp1.Category?.ToString() != category)
                continue;

            return ApplyTrauma(organ.Owner, softTissue, bone, vascular, nerve);
        }

        return false;
    }

    /// <summary>
    /// Applies a melee wound to one of the target's attached anatomical parts.
    /// Melee hit detection still resolves against the mob entity, so the part is
    /// selected from the target's actual attached organs rather than pretending
    /// that per-limb hitboxes already exist.
    /// </summary>
    public bool ApplyMeleeTrauma(EntityUid body, DamageSpecifier damage)
    {
        if (!HasComp<BodyComponent>(body))
            return false;

        var organs = new List<EntityUid>();
        foreach (var organ in _body.EnumerateOrgans<AnatomicalPartComponent>(body))
            organs.Add(organ.Owner);

        if (organs.Count == 0)
            return false;

        var softTissue = 0f;
        var bone = 0f;
        var vascular = 0f;
        var nerve = 0f;

        foreach (var (type, value) in DamageSpecifier.GetPositive(damage).DamageDict)
        {
            var points = value.Float();
            if (points <= 0)
                continue;

            switch (type.ToString())
            {
                case "Blunt":
                    softTissue += points * 0.6f;
                    bone += points * 0.45f;
                    vascular += points * 0.08f;
                    nerve += points * 0.04f;
                    break;
                case "Slash":
                    softTissue += points * 0.7f;
                    bone += points * 0.03f;
                    vascular += points * 0.45f;
                    nerve += points * 0.12f;
                    break;
                case "Piercing":
                    softTissue += points * 0.45f;
                    bone += points * 0.12f;
                    vascular += points * 0.6f;
                    nerve += points * 0.18f;
                    break;
                case "Heat":
                case "Caustic":
                    softTissue += points * 0.8f;
                    vascular += points * 0.2f;
                    nerve += points * 0.1f;
                    break;
                case "Cold":
                    softTissue += points * 0.25f;
                    vascular += points * 0.15f;
                    nerve += points * 0.1f;
                    break;
                case "Shock":
                    softTissue += points * 0.15f;
                    vascular += points * 0.05f;
                    nerve += points * 0.8f;
                    break;
            }
        }

        if (softTissue + bone + vascular + nerve <= 0)
            return false;

        var organUid = _random.Pick(organs);
        return ApplyTrauma(organUid, softTissue, bone, vascular, nerve);
    }

    /// <summary>
    /// Returns local tissue perfusion as a normalized value from 0 to 1.
    /// Severe systemic blood loss reduces perfusion of every attached part.
    /// </summary>
    public float GetPerfusion(EntityUid organ)
    {
        if (!TryComp<AnatomicalPartComponent>(organ, out var part))
            return 1f;

        // Local vascular injury reduces perfusion even when systemic blood
        // volume is normal. Hypovolemia then reduces perfusion throughout the body.
        var localVascularIntegrity = 1f - part.VascularDamage / 100f;
        if (part.ContainingBody is not { } body || !HasComp<BloodstreamComponent>(body))
            return Math.Clamp(localVascularIntegrity, 0f, 1f);

        var systemicPerfusion = Math.Clamp(_bloodstream.GetBloodLevel(body) / 0.75f, 0f, 1f);
        return Math.Clamp(localVascularIntegrity * systemicPerfusion, 0f, 1f);
    }

    /// <summary>
    /// Returns an approximate normalized functional capacity. It is not a
    /// replacement for the movement system; consumers use it to gate actions.
    /// </summary>
    public float GetFunctionalCapacity(EntityUid organ)
    {
        if (!TryComp<AnatomicalPartComponent>(organ, out var part))
            return 1f;

        var tissueIntegrity = 1f - Math.Max(part.SoftTissueDamage, part.BoneDamage) / 100f;
        var nerveIntegrity = 1f - part.NerveDamage / 100f;
        return Math.Clamp(tissueIntegrity * nerveIntegrity * GetPerfusion(organ), 0f, 1f);
    }

    /// <summary>
    /// Returns the nociceptive signal generated by the part. Nerve damage and
    /// poor perfusion reduce the signal, but never undo the underlying injury.
    /// Analgesia and conscious perception are intentionally separate layers.
    /// </summary>
    public float GetPainSignal(EntityUid organ)
    {
        if (!TryComp<AnatomicalPartComponent>(organ, out var part))
            return 0f;

        var tissueInjury = Math.Clamp((part.SoftTissueDamage + part.BoneDamage) * 0.5f, 0f, 100f);
        var nerveIntegrity = 1f - part.NerveDamage / 100f;
        return Math.Clamp(tissueInjury * nerveIntegrity * GetPerfusion(organ), 0f, 100f);
    }

    private void OnOrganInserted(Entity<AnatomicalPartComponent> organ, ref OrganGotInsertedEvent args)
    {
        organ.Comp.ContainingBody = args.Target;

        if (!TryComp<OrganComponent>(organ.Owner, out var organComponent))
            return;

        var category = organComponent.Category?.ToString();
        if (category is "LegLeft" or "LegRight")
        {
            var anatomy = EnsureComp<AnatomicalBodyComponent>(args.Target);
            if (category == "LegLeft")
                anatomy.HadLeftLeg = true;
            else
                anatomy.HadRightLeg = true;
            Dirty(args.Target, anatomy);
        }

        RefreshBodyMovement(args.Target);
    }

    private void OnOrganRemoved(Entity<AnatomicalPartComponent> organ, ref OrganGotRemovedEvent args)
    {
        if (organ.Comp.ContainingBody == args.Target)
            organ.Comp.ContainingBody = null;

        _movement.RefreshMovementSpeedModifiers(args.Target);
    }

    private void OnBleedModifier(Entity<BloodstreamComponent> body, ref BleedModifierEvent args)
    {
        // This event is the single point where local wounds join systemic blood
        // loss. Each wound is included once per bloodstream tick, then clots
        // using the body's configured bleed-reduction rate.
        foreach (var organ in _body.EnumerateOrgans<AnatomicalPartComponent>(body.Owner))
        {
            var part = organ.Comp2;
            if (part.WoundBleedRate <= 0)
                continue;

            args.BleedAmount += part.WoundBleedRate;
            part.WoundBleedRate = Math.Max(0f, part.WoundBleedRate - args.BleedReductionAmount);
            Dirty(organ.Owner, part);
        }
    }

    /// <summary>
    /// Resolves an organ's containing body from the canonical OrganComponent
    /// relationship as a fallback, then ensures the body's original leg
    /// baseline exists before refreshing movement modifiers.
    /// </summary>
    private void RefreshContainingBodyMovement(EntityUid organ, AnatomicalPartComponent part)
    {
        var body = part.ContainingBody;
        if (body == null && TryComp<OrganComponent>(organ, out var organComponent))
            body = organComponent.Body;

        if (body == null)
            return;

        if (part.ContainingBody != body)
        {
            part.ContainingBody = body;
            Dirty(organ, part);
        }

        RefreshBodyMovement(body.Value, captureMovementBaseline: true);
    }

    private void RefreshBodyMovement(EntityUid body, bool captureMovementBaseline = false)
    {
        var anatomy = EnsureComp<AnatomicalBodyComponent>(body);

        // RefreshMovementSpeedModifiersEvent is rebuilt from neutral defaults.
        // Preserve any already-active modifier the entity had before anatomy
        // first started contributing, then apply anatomical penalties on top.
        if (captureMovementBaseline && !anatomy.HasMovementBaseline &&
            TryComp<MovementSpeedModifierComponent>(body, out var movement))
        {
            anatomy.BaseWalkSpeedModifier = movement.WalkSpeedModifier;
            anatomy.BaseSprintSpeedModifier = movement.SprintSpeedModifier;
            anatomy.HasMovementBaseline = true;
        }

        // A body may already have its organs when this system first observes
        // an injury (e.g. entities spawned from a prototype). Reconstruct the
        // baseline from the currently attached organs in that case.
        foreach (var organ in _body.EnumerateOrgans<AnatomicalPartComponent>(body))
        {
            var category = organ.Comp1.Category?.ToString();
            if (category == "LegLeft")
                anatomy.HadLeftLeg = true;
            else if (category == "LegRight")
                anatomy.HadRightLeg = true;
        }

        Dirty(body, anatomy);
        _movement.RefreshMovementSpeedModifiers(body);
    }

    private void OnRefreshMovementSpeed(Entity<MovementSpeedModifierComponent> body, ref RefreshMovementSpeedModifiersEvent args)
    {
        // The baseline flags survive amputation. This distinguishes naturally
        // legless species from characters who have lost both leg organs.
        if (!TryComp<AnatomicalBodyComponent>(body, out var anatomy) || !anatomy.HasMovementBaseline)
            return;

        var legCount = 0;
        var total = 0f;
        if (anatomy.HadLeftLeg)
        {
            legCount++;
            total += GetLegCapacity(body.Owner, "LegLeft") ?? 0f;
        }

        if (anatomy.HadRightLeg)
        {
            legCount++;
            total += GetLegCapacity(body.Owner, "LegRight") ?? 0f;
        }

        if (legCount == 0)
            return;

        total /= legCount;
        args.ModifySpeed(
            anatomy.BaseWalkSpeedModifier * (0.35f + 0.65f * total),
            anatomy.BaseSprintSpeedModifier * (0.2f + 0.8f * total));
    }

    private float? GetLegCapacity(EntityUid body, string category)
    {
        foreach (var organ in _body.EnumerateOrgans<AnatomicalPartComponent>(body))
        {
            if (organ.Comp1.Category?.ToString() == category)
                return GetFunctionalCapacity(organ.Owner);
        }

        return null;
    }

    private void OnRejuvenate(Entity<BodyComponent> body, ref RejuvenateEvent args)
    {
        foreach (var organ in _body.EnumerateOrgans<AnatomicalPartComponent>(body.Owner))
        {
            organ.Comp2.SoftTissueDamage = 0;
            organ.Comp2.BoneDamage = 0;
            organ.Comp2.VascularDamage = 0;
            organ.Comp2.NerveDamage = 0;
            organ.Comp2.WoundBleedRate = 0;
            Dirty(organ.Owner, organ.Comp2);
        }

        _movement.RefreshMovementSpeedModifiers(body.Owner);
    }

    private static float AddDamage(float current, float amount)
    {
        if (!float.IsFinite(amount) || amount <= 0)
            return current;

        return Math.Clamp(current + amount, 0f, 100f);
    }

    private static float RemoveDamage(float current, float amount)
    {
        if (!float.IsFinite(amount) || amount <= 0)
            return current;

        return Math.Max(0f, current - amount);
    }
}
