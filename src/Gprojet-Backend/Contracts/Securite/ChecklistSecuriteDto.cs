namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Checklist de sécurité d'un projet, éventuellement rattachée à une phase.</summary>
public sealed record ChecklistSecuriteDto(
    Guid Id,
    Guid ProjetId,
    Guid? PhaseId,
    ReferentielDeSecurite Referentiel,
    string Titre,
    StatutDeChecklistSecurite Statut,
    IReadOnlyList<PointControleDto> Points);
