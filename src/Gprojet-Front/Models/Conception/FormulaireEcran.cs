using FluentValidation.Results;
using Gprojet.Backend.Contracts.Conception;

namespace Gprojet.Front.Models.Conception;

/// <summary>Saisie du dialogue d'écran ; les noms de propriétés sont ceux de <see cref="SaisieEcranDto"/> (validateur partagé).</summary>
public sealed class FormulaireEcran
{
    private static readonly SaisieEcranDtoValidator Validateur = new();

    public string Nom { get; set; } = "";

    public TypeDeEcran TypeEcran { get; set; } = TypeDeEcran.Formulaire;

    public StatutDeEcran Statut { get; set; } = StatutDeEcran.Brouillon;

    public string? ModuleFonctionnel { get; set; }

    public string? Description { get; set; }

    public string? ProfilsAutorises { get; set; }

    public Guid? EntiteId { get; set; }

    public static FormulaireEcran De(EcranDto e) => new()
    {
        Nom = e.Nom,
        TypeEcran = e.TypeEcran,
        Statut = e.Statut,
        ModuleFonctionnel = e.ModuleFonctionnel,
        Description = e.Description,
        ProfilsAutorises = e.ProfilsAutorises,
        EntiteId = e.EntiteId,
    };

    public SaisieEcranDto VersDto() => new(Nom.Trim(), TypeEcran, Statut, Vide(ModuleFonctionnel), Vide(Description), Vide(ProfilsAutorises), EntiteId);

    public ValidationResult Valider() => Validateur.Validate(VersDto());

    internal static string? Vide(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
