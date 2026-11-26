namespace Gprojet.Backend.Contracts.Securite;

/// <summary>Création d'une checklist à partir d'un modèle (OWASP Top 10 ou ASVS) ; titre par défaut = nom du modèle.</summary>
public sealed record SaisieChecklistSecuriteDto(ReferentielDeSecurite Referentiel, Guid? PhaseId, string? Titre);
