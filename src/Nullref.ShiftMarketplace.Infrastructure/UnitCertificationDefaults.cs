using Nullref.ShiftMarketplace.Domain.Types;

namespace Nullref.ShiftMarketplace.Infrastructure;

/// <summary>
/// The certifications a shift requires by default for a unit type and discipline (docs/step-1-decisions.md).
/// These are common facility practice, <b>not</b> a regulatory list: a facility can add to them on
/// any shift, and a shift stores its own requirement list. Kept as data here so the eligibility
/// engine never changes when a default does.
/// </summary>
public static class UnitCertificationDefaults
{
    private static readonly IReadOnlyDictionary<UnitTypeConstants, CertificationConstants[]> s_byUnit =
        new Dictionary<UnitTypeConstants, CertificationConstants[]>
        {
            [UnitTypeConstants.MedSurg] = [CertificationConstants.Bls],
            [UnitTypeConstants.Icu] = [CertificationConstants.Bls, CertificationConstants.Acls],
            [UnitTypeConstants.Er] = [CertificationConstants.Bls, CertificationConstants.Acls, CertificationConstants.Pals, CertificationConstants.Tncc],
            [UnitTypeConstants.Pediatrics] = [CertificationConstants.Bls, CertificationConstants.Pals],
            [UnitTypeConstants.Nicu] = [CertificationConstants.Bls, CertificationConstants.Nrp],
            [UnitTypeConstants.LaborAndDelivery] = [CertificationConstants.Bls, CertificationConstants.Nrp],
            [UnitTypeConstants.Telemetry] = [CertificationConstants.Bls, CertificationConstants.Acls],
            [UnitTypeConstants.OrPacu] = [CertificationConstants.Bls, CertificationConstants.Acls],
            [UnitTypeConstants.Rehab] = [CertificationConstants.Bls],
        };

    public static IReadOnlyList<CertificationConstants> For(UnitTypeConstants unitType, DisciplineConstants discipline)
    {
        // Physical therapy needs BLS on any unit; the unit's critical-care certifications are a nursing / respiratory matter.
        if (discipline == DisciplineConstants.PhysicalTherapist) return [CertificationConstants.Bls];

        var list = s_byUnit.TryGetValue(unitType, out var found) ? found.ToList() : [CertificationConstants.Bls];

        // Respiratory therapy: BLS and ACLS everywhere, plus NRP in a neonatal unit and PALS in a pediatric one.
        if (discipline == DisciplineConstants.RespiratoryTherapist)
        {
            list = [CertificationConstants.Bls, CertificationConstants.Acls];
            if (unitType is UnitTypeConstants.Nicu or UnitTypeConstants.LaborAndDelivery) list.Add(CertificationConstants.Nrp);
            if (unitType == UnitTypeConstants.Pediatrics) list.Add(CertificationConstants.Pals);
        }

        return list;
    }
}
