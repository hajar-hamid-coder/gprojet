namespace Gprojet.Backend.Contracts.Projets;

/// <summary>
/// Membre de l'équipe d'un projet. <see cref="Avertissement"/> n'est renseigné que dans la réponse à un ajout ou une
/// modification : texte non bloquant quand la charge cumulée de l'agent dépasse 100 % sur la période.
/// <see cref="AgentLibelle"/> (« Prénom Nom ») n'est renseigné que dans la liste.
/// </summary>
public sealed record MembreProjetDto(
    Guid Id,
    Guid ProjetId,
    Guid AgentId,
    RoleDeProjet RoleProjet,
    decimal QuotaPct,
    DateOnly? DateDebut,
    DateOnly? DateFin,
    Guid? AffecteParId,
    uint Version,
    string? Avertissement = null,
    string? AgentLibelle = null);
