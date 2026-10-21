using FluentAssertions;
using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Backend.Tests.Unitaires.Organisation;

public sealed class ValidateursPeriodeTests
{
    private static readonly DateOnly Jour = new(2026, 6, 10);

    [Fact]
    public void Une_delegation_dont_la_fin_precede_le_debut_est_refusee_sur_DateFin()
    {
        var r = new CreerDelegationDtoValidator().Validate(new CreerDelegationDto(Guid.NewGuid(), Guid.NewGuid(), Jour, Jour.AddDays(-1), null, true, false, false));

        r.Errors.Should().ContainSingle().Which.Should().Match<FluentValidation.Results.ValidationFailure>(e =>
            e.PropertyName == nameof(CreerDelegationDto.DateFin) && e.ErrorMessage == "La date de fin précède la date de début.");
    }

    [Fact]
    public void Une_absence_dont_la_fin_precede_le_debut_est_refusee_sur_DateFin()
    {
        var r = new DeclarerAbsenceDtoValidator().Validate(new DeclarerAbsenceDto(null, Jour, Jour.AddDays(-1), TypeAbsenceDto.Conge, false, null));

        r.Errors.Should().ContainSingle().Which.PropertyName.Should().Be(nameof(DeclarerAbsenceDto.DateFin));
    }

    [Fact]
    public void Une_periode_d_un_seul_jour_est_acceptee()
    {
        new DeclarerAbsenceDtoValidator().Validate(new DeclarerAbsenceDto(null, Jour, Jour, TypeAbsenceDto.Maladie, true, null)).IsValid.Should().BeTrue();
    }
}
