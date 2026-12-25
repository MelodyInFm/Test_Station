#nullable enable
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;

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
}
