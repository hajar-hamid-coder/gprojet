using FluentValidation.Results;
using Gprojet.Backend.Contracts.Conception;

namespace Gprojet.Front.Models.Conception;

/// <summary>
/// Saisie du dialogue de champ ; propriétés de <see cref="SaisieChampEcranDto"/> (validateur partagé). <see cref="ObligatoireHerite"/> (lecture seule) : l'attribut lié
/// est obligatoire, le champ l'est donc aussi et ne peut pas être relâché (le serveur reste l'autorité).
/// </summary>
public sealed class FormulaireChamp
{
    private static readonly SaisieChampEcranDtoValidator Validateur = new();

    public string Libelle { get; set; } = "";

    public string NomTechnique { get; set; } = "";

    public Guid? AttributId { get; set; }

    /// <summary>Null : composant par défaut de l'attribut lié, déterminé par le serveur.</summary>
    public TypeDeChamp? TypeChamp { get; set; }

    public bool EstObligatoire { get; set; }

    public bool ObligatoireHerite { get; set; }

    public string? RegleValidation { get; set; }

    public string? Source { get; set; }

    public static FormulaireChamp De(ChampEcranDto c) => new()
    {
        Libelle = c.Libelle,
        NomTechnique = c.NomTechnique,
        AttributId = c.AttributId,
        TypeChamp = c.TypeChamp,
        EstObligatoire = c.Contraintes.Obligatoire,
        ObligatoireHerite = c.Contraintes.ObligatoireHerite,
        RegleValidation = c.RegleValidation,
        Source = c.Source,
    };

    public SaisieChampEcranDto VersDto() =>
        new(Libelle.Trim(), NomTechnique.Trim(), AttributId, TypeChamp, ObligatoireHerite ? null : EstObligatoire, FormulaireEcran.Vide(RegleValidation), FormulaireEcran.Vide(Source));

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
