namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Ligne de la liste des projets (sans les phases).</summary>
public sealed record ProjetResumeDto(
    Guid Id,
    string Code,
    string Intitule,
    Guid TypeProjetId,
    PrioriteProjet Priorite,
    StatutDeProjet Statut,
    MeteoProjet Meteo,
    Guid EntiteCreatriceId,
    Guid? EntitePorteuseId,
    Guid? ChefProjetId,
    DateOnly? DateDebutPrevue,
    DateOnly? DateFinPrevue,
    decimal AvancementPct);
