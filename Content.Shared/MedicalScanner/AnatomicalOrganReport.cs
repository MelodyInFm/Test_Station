using Robust.Shared.Serialization;

namespace Content.Shared.MedicalScanner;

/// <summary>
/// Server-authoritative summary of one anatomical organ for medical scanner UI.
/// Values are normalized damage/capacity values; the client only formats them.
/// </summary>
[Serializable, NetSerializable]
public sealed class AnatomicalOrganReport
{
    public string Category = "organ";
    public float SoftTissueDamage;
    public float BoneDamage;
    public float VascularDamage;
    public float NerveDamage;
    public float WoundBleedRate;
    public float Perfusion;
    public float FunctionalCapacity;
    public float PainSignal;

    public AnatomicalOrganReport()
    {
    }

    public AnatomicalOrganReport(
        string category,
        float softTissueDamage,
        float boneDamage,
        float vascularDamage,
        float nerveDamage,
        float woundBleedRate,
        float perfusion,
        float functionalCapacity,
        float painSignal)
    {
        Category = category;
        SoftTissueDamage = softTissueDamage;
        BoneDamage = boneDamage;
        VascularDamage = vascularDamage;
        NerveDamage = nerveDamage;
        WoundBleedRate = woundBleedRate;
        Perfusion = perfusion;
        FunctionalCapacity = functionalCapacity;
        PainSignal = painSignal;
    }
}
