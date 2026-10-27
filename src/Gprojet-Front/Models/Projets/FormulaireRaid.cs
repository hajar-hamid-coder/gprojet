using FluentValidation.Results;
using Gprojet.Backend.Contracts.Projets;

namespace Gprojet.Front.Models.Projets;

/// <summary>Saisie du dialogue RAID ; les noms de propriétés sont ceux de <see cref="SaisieRaidDto"/> (validateur partagé).</summary>
public sealed class FormulaireRaid
{
    private static readonly SaisieRaidDtoValidator Validateur = new();

    public TypeDeRaid Type { get; set; } = TypeDeRaid.Risque;

    public string Titre { get; set; } = "";

    public string? Description { get; set; }

    public short? Probabilite { get; set; }

    public short? Impact { get; set; }

    public StatutDeRaid Statut { get; set; } = StatutDeRaid.Ouvert;

    public string? PlanAction { get; set; }

    public DateOnly? Echeance { get; set; }

    public Guid? ResponsableId { get; set; }

    public static FormulaireRaid De(ElementRaidDto e) => new()
    {
        Type = e.Type,
        Titre = e.Titre,
        Description = e.Description,
        Probabilite = e.Probabilite,
        Impact = e.Impact,
        Statut = e.Statut,
        PlanAction = e.PlanAction,
        Echeance = e.Echeance,
        ResponsableId = e.ResponsableId,
    };

    public SaisieRaidDto VersDto() => new(Type, Titre.Trim(), Vide(Description),
        Type == TypeDeRaid.Risque ? Probabilite : null, Type == TypeDeRaid.Risque ? Impact : null, Statut, Vide(PlanAction), Echeance, ResponsableId);

    public ValidationResult Valider() => Validateur.Validate(VersDto());

    private static string? Vide(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
