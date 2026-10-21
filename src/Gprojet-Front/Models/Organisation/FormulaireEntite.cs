using FluentValidation.Results;
using Gprojet.Backend.Contracts.Organisation;

namespace Gprojet.Front.Models.Organisation;

/// <summary>Saisie de création d'une entité ; validée par le validateur partagé et la règle d'organigramme partagée.</summary>
public sealed class FormulaireEntite
{
    public string Code { get; set; } = "";

    public string Libelle { get; set; } = "";

    public string? Sigle { get; set; }

    public NiveauOrganigramme Niveau { get; set; } = NiveauOrganigramme.Division;

    public Guid? ParentId { get; set; }

    /// <summary>Niveau du parent choisi (renseigné par le composant d'après la liste chargée).</summary>
    public NiveauOrganigramme? NiveauParent { get; set; }

    public CreerEntiteDto VersDto() =>
        new(Code.Trim(), Libelle.Trim(), string.IsNullOrWhiteSpace(Sigle) ? null : Sigle.Trim(), Niveau, ParentId);

    public ValidationResult Valider()
    {
        var resultat = new CreerEntiteDtoValidator().Validate(VersDto());
        if (ParentId is not null && resultat.Errors.All(e => e.PropertyName != nameof(ParentId))
            && RegleOrganigramme.Verifier(Niveau, NiveauParent) is { } message)
        {
            resultat.Errors.Add(new ValidationFailure(nameof(ParentId), message));
        }

        return resultat;
    }
}
