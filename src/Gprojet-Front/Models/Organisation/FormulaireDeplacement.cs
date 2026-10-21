using FluentValidation.Results;
using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Front.Models.Organisation;

/// <summary>Saisie de déplacement d'une entité vers un nouveau parent.</summary>
public sealed class FormulaireDeplacement(EntiteOrganisationnelleDto entite)
{
    public EntiteOrganisationnelleDto Entite { get; } = entite;

    public Guid NouveauParentId { get; set; }

    public NiveauOrganigramme? NiveauParent { get; set; }

    public DeplacerEntiteDto VersDto() => new(NouveauParentId, Entite.Version);

    public ValidationResult Valider()
    {
        var resultat = new DeplacerEntiteDtoValidator().Validate(VersDto());
        if (resultat.IsValid && RegleOrganigramme.Verifier(Entite.Niveau, NiveauParent) is { } message)
        {
            resultat.Errors.Add(new ValidationFailure(nameof(NouveauParentId), message));
        }

        return resultat;
    }
}
