namespace Gprojet.Backend.Services.Planification.Importation;

/// <summary>
/// Plan d'un import : éléments (valides ou rejetés), correspondances de statuts, avertissements. <see cref="TacheParDefaut"/> : un ticket
/// n'a pas de tâche parente dans le fichier, l'import crée une tâche d'accueil.
/// </summary>
public sealed record PlanImport(
    IReadOnlyList<ElementPlanifie> Elements, IReadOnlyList<CorrespondanceStatut> Statuts, IReadOnlyList<string> Avertissements, bool TacheParDefaut)
{
    public int Taches => Elements.Count(e => e.Erreur is null && e.Nature == NatureImport.Tache) + (TacheParDefaut ? 1 : 0);

    public int Tickets => Elements.Count(e => e.Erreur is null && e.Nature == NatureImport.Ticket);

    public int Rejetees => Elements.Count(e => e.Erreur is not null);
}
