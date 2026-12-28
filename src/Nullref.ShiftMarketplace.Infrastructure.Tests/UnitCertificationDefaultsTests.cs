namespace Nullref.ShiftMarketplace.Infrastructure.Tests;

public class UnitCertificationDefaultsTests
{
    [Fact]
    public void Er_Nurse_NeedsBlsAclsPalsTncc()
        => Assert.Equal(
            [CertificationConstants.Bls, CertificationConstants.Acls, CertificationConstants.Pals, CertificationConstants.Tncc],
            UnitCertificationDefaults.For(UnitTypeConstants.Er, DisciplineConstants.RegisteredNurse));

    [Fact]
    public void PhysicalTherapist_OnAnyUnit_NeedsOnlyBls()
        => Assert.Equal([CertificationConstants.Bls], UnitCertificationDefaults.For(UnitTypeConstants.Icu, DisciplineConstants.PhysicalTherapist));

    [Fact]
    public void RespiratoryTherapist_InNicu_AddsNrp()
        => Assert.Contains(CertificationConstants.Nrp, UnitCertificationDefaults.For(UnitTypeConstants.Nicu, DisciplineConstants.RespiratoryTherapist));
}
