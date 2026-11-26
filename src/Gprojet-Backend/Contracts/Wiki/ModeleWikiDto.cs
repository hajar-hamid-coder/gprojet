namespace Gprojet.Backend.Contracts.Wiki;

/// <summary>Modèle de page proposé à la création (compte rendu, décision, procédure…).</summary>
public sealed record ModeleWikiDto(string Code, string Libelle, string Titre, string Contenu);
