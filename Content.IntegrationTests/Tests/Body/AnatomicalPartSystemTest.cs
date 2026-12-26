#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared.Body.Components;
using Content.Shared.Body;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Content.Shared.Body;
using Content.Shared.Body.Systems;
using Content.Shared.Weapons.Ranged;
using Content.Shared.Movement.Components;

namespace Content.IntegrationTests.Tests.Body;

[TestOf(typeof(AnatomicalPartSystem))]
public sealed class AnatomicalPartSystemTest : GameTest
{
    private const string TestOrgan = "AnatomicalPartTestOrgan";

    [TestPrototypes]
    private const string Prototypes = $@"
- type: entity
  id: {TestOrgan}
  components:
  - type: Organ
  - type: AnatomicalPart
";

    [SidedDependency(Side.Server)]
    private AnatomicalPartSystem _anatomicalParts = default!;

    [SidedDependency(Side.Server)]
    private BodySystem _body = default!;

    [SidedDependency(Side.Server)]
    private BloodstreamSystem _bloodstream = default!;

    [Test]
    [RunOnSide(Side.Server)]
    [Description("Anatomical trauma accumulates by tissue type and vascular repair reduces local bleeding.")]
    public void TraumaAccumulatesAndTreatmentRepairs()
    {
        var organ = SSpawn(TestOrgan);

        Assert.That(_anatomicalParts.ApplyTrauma(organ, 20, 10, 40, 25), Is.True);

        var injured = SComp<AnatomicalPartComponent>(organ);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(injured.SoftTissueDamage, Is.EqualTo(20f));
            Assert.That(injured.BoneDamage, Is.EqualTo(10f));
            Assert.That(injured.VascularDamage, Is.EqualTo(40f));
            Assert.That(injured.NerveDamage, Is.EqualTo(25f));
            Assert.That(injured.WoundBleedRate, Is.EqualTo(2f));
            Assert.That(_anatomicalParts.GetPainSignal(organ), Is.EqualTo(6.75f).Within(0.001f));
            Assert.That(_anatomicalParts.GetFunctionalCapacity(organ), Is.EqualTo(0.36f).Within(0.001f));
        }

        Assert.That(_anatomicalParts.TreatTrauma(organ, 5, 0, 20, 5), Is.True);

        var treated = SComp<AnatomicalPartComponent>(organ);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(treated.SoftTissueDamage, Is.EqualTo(15f));
            Assert.That(treated.BoneDamage, Is.EqualTo(10f));
            Assert.That(treated.VascularDamage, Is.EqualTo(20f));
            Assert.That(treated.NerveDamage, Is.EqualTo(20f));
            Assert.That(treated.WoundBleedRate, Is.EqualTo(1f));
        }
    }

    [Test]
    [RunOnSide(Side.Server)]
    [Description("A selected projectile zone applies injury to the matching anatomical organ.")]
    public void SelectedProjectileZoneLocalizesTrauma()
    {
        var body = SSpawn("MobHuman");
        var head = _body.EnumerateOrgans<AnatomicalPartComponent>(body)
            .First(organ => organ.Comp1.Category?.ToString() == "Head");

        var damage = new DamageSpecifier();
        damage.DamageDict["Piercing"] = FixedPoint2.New(20);

        Assert.That(_anatomicalParts.ApplyProjectileTrauma(body, TargetBodyZone.Head, damage), Is.True);

        var injured = SComp<AnatomicalPartComponent>(head.Owner);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(injured.SoftTissueDamage, Is.EqualTo(9f).Within(0.001f));
            Assert.That(injured.BoneDamage, Is.EqualTo(2.4f).Within(0.001f));
            Assert.That(injured.VascularDamage, Is.EqualTo(12f).Within(0.001f));
            Assert.That(injured.NerveDamage, Is.EqualTo(3.6f).Within(0.001f));
        }
    }

    [Test]
    [RunOnSide(Side.Server)]
    [Description("Severe injury to one leg reduces movement speed.")]
    public void LegTraumaReducesMovementSpeed()
    {
        var body = SSpawn("MobHuman");
        var leg = _body.EnumerateOrgans<AnatomicalPartComponent>(body)
            .First(organ => organ.Comp1.Category?.ToString() == "LegLeft");

        var before = SComp<MovementSpeedModifierComponent>(body).WalkSpeedModifier;
        Assert.That(_anatomicalParts.ApplyTrauma(leg.Owner, 100, 100, 0, 100), Is.True);

        var after = SComp<MovementSpeedModifierComponent>(body).WalkSpeedModifier;
        var anatomy = SComp<AnatomicalBodyComponent>(body);
        var part = SComp<AnatomicalPartComponent>(leg.Owner);
        var organ = SComp<OrganComponent>(leg.Owner);

        Assert.That(
            after,
            Is.LessThan(before),
            $"Leg injury did not refresh movement speed. before={before}, after={after}, " +
            $"capacity={_anatomicalParts.GetFunctionalCapacity(leg.Owner)}, " +
            $"hadLeftLeg={anatomy.HadLeftLeg}, hadRightLeg={anatomy.HadRightLeg}, " +
            $"partBody={part.ContainingBody}, organBody={organ.Body}");
    }

    [Test]
    [RunOnSide(Side.Server)]
    [Description("A successful melee damage result creates trauma on one attached anatomical part.")]
    public void MeleeDamageCreatesLocalizedTrauma()
    {
        var body = SSpawn("MobHuman");
        var organs = _body.EnumerateOrgans<AnatomicalPartComponent>(body)
            .Select(organ => organ.Owner)
            .ToArray();
        Assert.That(organs.Length, Is.GreaterThan(0));

        var damage = new DamageSpecifier();
        damage.DamageDict["Blunt"] = FixedPoint2.New(20);

        Assert.That(_anatomicalParts.ApplyMeleeTrauma(body, damage), Is.True);

        var injuredCount = organs.Count(organ =>
        {
            var part = SComp<AnatomicalPartComponent>(organ);
            return part.SoftTissueDamage > 0 || part.BoneDamage > 0;
        });
        Assert.That(injuredCount, Is.EqualTo(1));
    }

    [Test]
    [RunOnSide(Side.Server)]
    [Description("A local vascular wound is included in the containing body's bloodstream bleed tick.")]
    public void LocalWoundContributesToBloodstreamTick()
    {
        var body = SSpawn("MobHuman");
        var organ = _body.EnumerateOrgans<AnatomicalPartComponent>(body).First().Owner;

        Assert.That(_anatomicalParts.ApplyTrauma(organ, 0, 0, 40, 0), Is.True);

        var before = SComp<AnatomicalPartComponent>(organ).WoundBleedRate;
        _bloodstream.TickBleed((body, SComp<BloodstreamComponent>(body)));
        var after = SComp<AnatomicalPartComponent>(organ).WoundBleedRate;

        Assert.That(before, Is.EqualTo(2f));
        Assert.That(after, Is.LessThan(before));
    }

}
