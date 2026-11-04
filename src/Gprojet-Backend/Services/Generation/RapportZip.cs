namespace Gprojet.Backend.Services.Generation;

/// <summary>Rapport JSON d'une génération ZIP réussie (<c>execution_generation.rapport</c>) : ni chemin absolu ni contenu.</summary>
public sealed record RapportZip(string Sortie, int Fichiers, long Octets, long DureeMs);
