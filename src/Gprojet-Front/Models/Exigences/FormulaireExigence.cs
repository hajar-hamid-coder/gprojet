using FluentValidation.Results;
using Gprojet.Backend.Contracts.Exigences;

namespace Gprojet.Front.Models.Exigences;

/// <summary>Saisie du dialogue d'exigence ; les noms de propriétés sont ceux de <see cref="SaisieExigenceDto"/> (validateur partagé).</summary>
public sealed class FormulaireExigence
{
    private static readonly SaisieExigenceDtoValidator Validateur = new();

    public TypeDeExigence TypeExigence { get; set; } = TypeDeExigence.Fonctionnelle;

    public string Titre { get; set; } = "";

    public string? Description { get; set; }

    public PrioriteDeExigence Priorite { get; set; } = PrioriteDeExigence.Should;

    public string? Source { get; set; }

    public static FormulaireExigence De(ExigenceDto e) => new() { TypeExigence = e.TypeExigence, Titre = e.Titre, Description = e.Description, Priorite = e.Priorite, Source = e.Source };

    public SaisieExigenceDto VersDto() => new(TypeExigence, Titre.Trim(), SaisieTexte.Vide(Description), Priorite, SaisieTexte.Vide(Source));

    public ValidationResult Valider() => Validateur.Validate(VersDto());
}
