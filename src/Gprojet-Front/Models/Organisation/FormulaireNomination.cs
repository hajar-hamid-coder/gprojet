using FluentValidation.Results;
using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Front.Models.Organisation;

/// <summary>Saisie de nomination du responsable ; <see cref="ResponsableId"/> null retire le responsable.</summary>
public sealed class FormulaireNomination(EntiteOrganisationnelleDto entite)
{
    public EntiteOrganisationnelleDto Entite { get; } = entite;

    public Guid? ResponsableId { get; set; } = entite.ResponsableId;

    public NommerResponsableDto VersDto() => new(ResponsableId, Entite.Version);

    public ValidationResult Valider() => new NommerResponsableDtoValidator().Validate(VersDto());
}
