using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Planification.Importation;

/// <summary>Ce que l'import fera d'un élément source : sa nature, son statut cible, sa tâche parente (tickets) ou la raison de son rejet.</summary>
public sealed record ElementPlanifie(
    ElementSource Source, NatureImport Nature, string? Statut, Guid? StatutId, Guid? TypeTicketId, Priorite Priorite, string? CleTache, string? Erreur)
{
    public int Ligne => Source.Ligne;

    public string? CleSource => Source.Cle;

    public string Titre => Source.Titre;
}
