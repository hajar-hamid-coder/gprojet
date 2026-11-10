using FluentValidation.Results;
using Gprojet.Backend.Contracts.Exigences;

namespace Gprojet.Front.Models.Exigences;

/// <summary>Saisie d'un terme du glossaire ; mêmes noms que <see cref="SaisieTermeGlossaireDto"/>.</summary>
public sealed class FormulaireTermeGlossaire
{
    private static readonly SaisieTermeGlossaireDtoValidator Validateur = new();

    public string Terme { get; set; } = "";

    public string Definition { get; set; } = "";

    public string? Synonymes { get; set; }

    public static FormulaireTermeGlossaire De(TermeGlossaireDto t) => new() { Terme = t.Terme, Definition = t.Definition, Synonymes = t.Synonymes };

    public SaisieTermeGlossaireDto VersDto() => new(Terme.Trim(), Definition.Trim(), SaisieTexte.Vide(Synonymes));

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
