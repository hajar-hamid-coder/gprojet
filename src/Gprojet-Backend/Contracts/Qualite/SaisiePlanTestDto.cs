namespace Gprojet.Backend.Contracts.Qualite;

/// <summary>Création ou modification (contenu seulement) d'un plan de test ; le statut change par <see cref="ChangerStatutPlanTestDto"/>.</summary>
public sealed record SaisiePlanTestDto(string Titre, string? Description = null, string? VersionCible = null);
