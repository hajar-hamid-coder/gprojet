namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Un élément du fichier : sa nature (TACHE ou TICKET), son statut cible (code du workflow) ou, s'il est rejeté, la raison (<see cref="Erreur"/>).</summary>
public sealed record ElementImporteDto(int Ligne, string? CleSource, string Titre, string Nature, string? Statut, string? Erreur);
