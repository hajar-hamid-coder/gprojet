namespace Gprojet.Backend.Contracts.Temps;

/// <summary>Feuille SOUMISE que l'utilisateur courant peut valider (file de validation).</summary>
public sealed record FeuilleAValiderDto(
    Guid Id,
    Guid AgentId,
    string AgentNom,
    DateOnly SemaineDebut,
    DateTimeOffset? DateSoumission,
    Guid? ValideurId,
    decimal TotalH);
