namespace Gprojet.Backend.Contracts.Temps;

/// <summary>Heures validées (VALIDEE ou VERROUILLEE) par agent, entité de rattachement de la semaine, projet et catégorie.</summary>
public sealed record LigneConsolidationTempsDto(
    Guid AgentId,
    string AgentNom,
    Guid EntiteId,
    string EntiteLibelle,
    Guid? ProjetId,
    string? ProjetCode,
    Guid CategorieId,
    string CategorieLibelle,
    decimal Heures);
