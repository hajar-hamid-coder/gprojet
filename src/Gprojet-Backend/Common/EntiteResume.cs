using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Common;

/// <summary>Entité de lecture avec ses données d'affichage : nom du responsable et effectif (agents actifs rattachés directement).</summary>
public sealed record EntiteResume(EntiteOrganisationnelle Entite, string? ResponsableNom, int Effectif);
