namespace Gprojet.Backend.Common;

/// <summary>Projection de lecture : total d'heures validées par agent, entité, projet et catégorie.</summary>
public sealed record LigneConsolidationTemps(
    Guid AgentId,
    string AgentNom,
    Guid EntiteId,
    string EntiteLibelle,
    Guid? ProjetId,
    string? ProjetCode,
    Guid CategorieId,
    string CategorieLibelle,
    decimal Heures);
