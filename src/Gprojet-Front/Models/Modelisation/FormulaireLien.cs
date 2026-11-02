using FluentValidation.Results;
using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Models.Modelisation;

/// <summary>Saisie du dialogue « lien » : association entre deux entités et cardinalités de chaque patte (règles du validateur partagé).</summary>
public sealed class FormulaireLien
{
    private static readonly SaisieLienDiagrammeDtoValidator Validateur = new();

    // Chemins du DTO imbriqué -> champs du formulaire, pour afficher chaque erreur sous son champ.
    private static readonly Dictionary<string, string> Champs = new(StringComparer.Ordinal)
    {
        ["Association.Nom"] = nameof(Nom),
        ["Association.NomTechnique"] = nameof(NomTechnique),
        ["Source.EntiteId"] = nameof(SourceId),
        ["Cible.EntiteId"] = nameof(CibleId),
        ["Source.Role"] = nameof(RoleSource),
        ["Cible.Role"] = nameof(RoleCible),
        ["Source.CardMin"] = nameof(CardMinSource),
        ["Cible.CardMin"] = nameof(CardMinCible),
    };

    public Guid SourceId { get; set; }

    public Guid CibleId { get; set; }

    public string Nom { get; set; } = "";

    public string NomTechnique { get; set; } = "";

    public short CardMinSource { get; set; }

    public CardinaliteMaxDto CardMaxSource { get; set; } = CardinaliteMaxDto.N;

    public short CardMinCible { get; set; } = 1;

    public CardinaliteMaxDto CardMaxCible { get; set; } = CardinaliteMaxDto.Un;

    public string? RoleSource { get; set; }

    public string? RoleCible { get; set; }

    public SaisieLienDiagrammeDto VersDto(decimal x, decimal y) => new(
        new SaisieAssociationDto(Nom.Trim(), NomTechnique.Trim()),
        new SaisiePatteDto(SourceId, CardMinSource, CardMaxSource, Vide(RoleSource), Ordre: 1),
        new SaisiePatteDto(CibleId, CardMinCible, CardMaxCible, Vide(RoleCible), Ordre: 2),
        x, y);

    public ValidationResult Valider()
    {
        var r = Validateur.Validate(VersDto(0, 0));
        foreach (var e in r.Errors)
        {
            e.PropertyName = Champs.GetValueOrDefault(e.PropertyName, e.PropertyName);
        }

        return r;
    }

    private static string? Vide(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
