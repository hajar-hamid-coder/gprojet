using FluentAssertions;
using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Backend.Tests.Unitaires;

/// <summary>Règles de nommage et de cohérence des validateurs du métamodèle (P10-T01), sans base.</summary>
public sealed class ValidateursModelisationTests
{
    [Theory]
    [InlineData("client", true)]
    [InlineData("ligne_commande2", true)]
    [InlineData("Client", false)]
    [InlineData("2client", false)]
    [InlineData("_client", false)]
    [InlineData("client-x", false)]
    [InlineData("clïent", false)]
    [InlineData("client\n", false)]
    [InlineData("", false)]
    public void Nom_technique_snake_case(string nom, bool valide) =>
        new SaisieAttributDtoValidator().Validate(new SaisieAttributDto("N", nom, TypeLogiqueDto.Texte)).IsValid.Should().Be(valide);

    [Fact]
    public void Nom_technique_limite_a_63_caracteres()
    {
        new SaisieIndexDtoValidator().Validate(new SaisieIndexDto(new string('a', 63))).IsValid.Should().BeTrue();
        new SaisieIndexDtoValidator().Validate(new SaisieIndexDto(new string('a', 64))).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(TypeLogiqueDto.Decimal, null, null, null, false)]
    [InlineData(TypeLogiqueDto.Decimal, 10, 2, null, true)]
    [InlineData(TypeLogiqueDto.Decimal, 10, 11, null, false)]
    [InlineData(TypeLogiqueDto.Entier, 10, null, null, false)]
    [InlineData(TypeLogiqueDto.Entier, null, null, null, true)]
    [InlineData(TypeLogiqueDto.Texte, null, null, 50, true)]
    [InlineData(TypeLogiqueDto.Entier, null, null, 50, false)]
    public void Coherence_des_types(TypeLogiqueDto type, int? precision, int? echelle, int? longueur, bool valide)
    {
        var dto = new SaisieAttributDto("N", "n", type, Longueur: longueur, PrecisionNum: (short?)precision, Echelle: (short?)echelle);
        new SaisieAttributDtoValidator().Validate(dto).IsValid.Should().Be(valide);
    }

    [Fact]
    public void Enumeration_exigee_si_et_seulement_si_le_type_est_enum()
    {
        var v = new SaisieAttributDtoValidator();
        v.Validate(new SaisieAttributDto("N", "n", TypeLogiqueDto.Enum)).IsValid.Should().BeFalse();
        v.Validate(new SaisieAttributDto("N", "n", TypeLogiqueDto.Enum, EnumerationId: Guid.NewGuid())).IsValid.Should().BeTrue();
        v.Validate(new SaisieAttributDto("N", "n", TypeLogiqueDto.Texte, EnumerationId: Guid.NewGuid())).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("Acme", true)]
    [InlineData("Acme.Domaine.Org", true)]
    [InlineData("Acme..Org", false)]
    [InlineData("1Acme", false)]
    [InlineData("Acme.", false)]
    public void Espace_de_noms(string valeur, bool valide) =>
        new SaisieModeleDtoValidator().Validate(new SaisieModeleDto("M", valeur)).IsValid.Should().Be(valide);

    [Theory]
    [InlineData("chef", true)]
    [InlineData(null, true)]
    [InlineData("Chef", false)]
    [InlineData("chef equipe", false)]
    public void Role_de_patte_snake_case_ou_absent(string? role, bool valide) =>
        new SaisiePatteDtoValidator().Validate(new SaisiePatteDto(Guid.NewGuid(), 0, CardinaliteMaxDto.N, role)).IsValid.Should().Be(valide);

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(-1, false)]
    public void Cardinalite_minimale_0_ou_1(int min, bool valide) =>
        new SaisiePatteDtoValidator().Validate(new SaisiePatteDto(Guid.NewGuid(), (short)min, CardinaliteMaxDto.N)).IsValid.Should().Be(valide);

    [Theory]
    [InlineData("CalculerSolde", true)]
    [InlineData("_prive", true)]
    [InlineData("1Calcul", false)]
    [InlineData("Calcul Solde", false)]
    public void Identifiant_de_methode(string nom, bool valide) =>
        new SaisieMethodeDtoValidator().Validate(new SaisieMethodeDto(nom)).IsValid.Should().Be(valide);

    [Fact]
    public void Valeur_par_defaut_suppose_un_parametre_optionnel()
    {
        var v = new SaisieParametreMethodeDtoValidator();
        v.Validate(new SaisieParametreMethodeDto("p", "int", ValeurDefaut: "0")).IsValid.Should().BeFalse();
        v.Validate(new SaisieParametreMethodeDto("p", "int", EstOptionnel: true, ValeurDefaut: "0")).IsValid.Should().BeTrue();
    }
}
