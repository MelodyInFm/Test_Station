#nullable enable
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared.Body.Components;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Content.Shared.Weapons.Ranged;
using Content.Shared.Body.Systems;
using Content.Shared.Weapons.Ranged;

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
            Assert.That(_anatomicalParts.GetPainSignal(organ), Is.EqualTo(11.25f).Within(0.001f));
            Assert.That(_anatomicalParts.GetFunctionalCapacity(organ), Is.EqualTo(0.6f).Within(0.001f));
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
            .First(organ => organ.Comp.Category?.ToString() == "Head");

        Assert.That(_anatomicalParts.ApplyProjectileTrauma(body, TargetBodyZone.Head, 30f), Is.True);

        var injured = SComp<AnatomicalPartComponent>(head.Owner);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(injured.SoftTissueDamage, Is.EqualTo(30f));
            Assert.That(injured.BoneDamage, Is.EqualTo(10.5f).Within(0.001f));
            Assert.That(injured.VascularDamage, Is.EqualTo(7.5f).Within(0.001f));
            Assert.That(injured.NerveDamage, Is.EqualTo(4.5f).Within(0.001f));
        }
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

    [Test]
    [RunOnSide(Side.Server)]
    [Description("A selected projectile body zone damages the matching organ rather than an arbitrary limb.")]
    public void ProjectileTraumaUsesSelectedBodyZone()
    {
        var body = SSpawn("MobHuman");
        var organs = _body.EnumerateOrgans<AnatomicalPartComponent>(body).ToArray();
        var head = organs.Single(organ => organ.Comp.Category?.ToString() == "Head").Owner;
        var torso = organs.Single(organ => organ.Comp.Category?.ToString() == "Torso").Owner;

        var damage = new DamageSpecifier();
        damage.DamageDict["Piercing"] = FixedPoint2.New(20);

        Assert.That(_anatomicalParts.ApplyProjectileTrauma(body, TargetBodyZone.Head, damage), Is.True);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(SComp<AnatomicalPartComponent>(head).VascularDamage, Is.GreaterThan(0f));
            Assert.That(SComp<AnatomicalPartComponent>(torso).VascularDamage, Is.EqualTo(0f));
        }
    }
}
