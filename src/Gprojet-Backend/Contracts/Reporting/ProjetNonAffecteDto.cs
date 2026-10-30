namespace Gprojet.Backend.Contracts.Reporting;

/// <summary>Projet dont l'affectation à <paramref name="EntiteCible"/> attend une réponse depuis <paramref name="JoursDAttente"/> jours.</summary>
public sealed record ProjetNonAffecteDto(Guid ProjetId, string ProjetCode, string ProjetIntitule, string EntiteCible, int JoursDAttente);
