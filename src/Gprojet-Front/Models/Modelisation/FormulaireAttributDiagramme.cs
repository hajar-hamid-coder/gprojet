using FluentValidation.Results;
using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Models.Modelisation;

/// <summary>
/// Saisie rapide d'un attribut depuis l'éditeur ; les noms de propriétés sont ceux de <see cref="SaisieAttributDto"/>.
/// shortcut: types sans paramètre obligatoire (ni DECIMAL ni ENUM), à étendre quand l'écran complet des attributs existera.
/// </summary>
public sealed class FormulaireAttributDiagramme
{
    public static readonly TypeLogiqueDto[] Types =
    [
        TypeLogiqueDto.Texte, TypeLogiqueDto.TexteLong, TypeLogiqueDto.Entier, TypeLogiqueDto.Booleen, TypeLogiqueDto.Date,
        TypeLogiqueDto.DateHeure, TypeLogiqueDto.Uuid, TypeLogiqueDto.Json, TypeLogiqueDto.Fichier,
    ];

    private static readonly SaisieAttributDtoValidator Validateur = new();

    public Guid EntiteId { get; set; }

    public string Nom { get; set; } = "";

    public string NomTechnique { get; set; } = "";

    public TypeLogiqueDto TypeLogique { get; set; } = TypeLogiqueDto.Texte;

    public bool EstIdentifiant { get; set; }

    public bool EstObligatoire { get; set; }

    public SaisieAttributDto VersDto() => new(Nom.Trim(), NomTechnique.Trim(), TypeLogique, EstIdentifiant: EstIdentifiant, EstObligatoire: EstObligatoire || EstIdentifiant);

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
