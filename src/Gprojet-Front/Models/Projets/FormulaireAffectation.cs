using FluentValidation.Results;
using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Front.Models.Projets;

/// <summary>Saisie du dialogue Affecter / Réaffecter ; les noms de propriétés sont ceux des DTO pour que les règles partagées se posent sur les champs.</summary>
public sealed class FormulaireAffectation(bool reaffectation)
{
    private static readonly AffecterProjetDtoValidator ValidateurAffecter = new();
    private static readonly ReaffecterProjetDtoValidator ValidateurReaffecter = new();

    public bool Reaffectation { get; } = reaffectation;

    public Guid? EntiteCibleId { get; set; }

    public string? Instructions { get; set; }

    public DateOnly? EcheanceSouhaitee { get; set; }

    public decimal? ChargePrevueJh { get; set; }

    public string Motif { get; set; } = "";

    public AffecterProjetDto VersAffecter() => new(EntiteCibleId ?? Guid.Empty, Vide(Instructions), EcheanceSouhaitee, ChargePrevueJh);

    public ReaffecterProjetDto VersReaffecter() => new(EntiteCibleId ?? Guid.Empty, Motif.Trim(), Vide(Instructions), EcheanceSouhaitee, ChargePrevueJh);

    public ValidationResult Valider() => Reaffectation ? ValidateurReaffecter.Validate(VersReaffecter()) : ValidateurAffecter.Validate(VersAffecter());

    private static string? Vide(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
