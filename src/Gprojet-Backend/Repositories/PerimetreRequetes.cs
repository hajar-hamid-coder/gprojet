using System.Linq.Expressions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Organisation;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Temps;
using Microsoft.EntityFrameworkCore;

namespace Gprojet.Backend.Repositories;

/// <summary>
/// Filtres de périmètre (obligatoires sur toute requête de projets et de leurs éléments).
/// Un projet est visible si son <c>chemin_entite</c> est dans un sous-arbre du périmètre (<c>&lt;@</c>, index GiST)
/// ou si l'agent en est membre à la date du périmètre. Phase, tâche et ticket suivent leur projet.
/// Une saisie est visible par son auteur, ou si son agent ou son projet relève du périmètre.
/// </summary>
public static class PerimetreRequetes
{
    /// <summary>Entités de l'organigramme qui descendent d'une racine du périmètre (racines comprises).</summary>
    public static IQueryable<EntiteOrganisationnelle> DansPerimetre(this IQueryable<EntiteOrganisationnelle> requete, Perimetre perimetre)
    {
        ArgumentNullException.ThrowIfNull(perimetre);
        return requete.Where(SousChemins<EntiteOrganisationnelle>(e => e.Chemin, perimetre.Chemins));
    }

    /// <summary>Agents dont l'entité de rattachement est dans le périmètre, plus l'agent courant lui-même (sa propre fiche).</summary>
    public static IQueryable<Agent> DansPerimetre(this IQueryable<Agent> requete, Perimetre perimetre)
    {
        ArgumentNullException.ThrowIfNull(perimetre);
        var agentId = perimetre.AgentId;
        return requete.Where(Ou(a => a.Id == agentId, SousChemins<Agent>(a => a.Entite.Chemin, perimetre.Chemins)));
    }

    public static IQueryable<Projet> DansPerimetre(this IQueryable<Projet> requete, Perimetre perimetre) =>
        requete.Where(ProjetVisible(perimetre));

    public static IQueryable<Phase> DansPerimetre(this IQueryable<Phase> requete, Perimetre perimetre) =>
        requete.Where(ViaProjet<Phase>(x => x.Projet, perimetre));

    public static IQueryable<Tache> DansPerimetre(this IQueryable<Tache> requete, Perimetre perimetre) =>
        requete.Where(ViaProjet<Tache>(x => x.Projet, perimetre));

    public static IQueryable<Ticket> DansPerimetre(this IQueryable<Ticket> requete, Perimetre perimetre) =>
        requete.Where(ViaProjet<Ticket>(x => x.Projet, perimetre));

    public static IQueryable<SaisieTemps> DansPerimetre(this IQueryable<SaisieTemps> requete, Perimetre perimetre)
    {
        ArgumentNullException.ThrowIfNull(perimetre);
        var agentId = perimetre.AgentId;
        return requete.Where(Ou(
            s => s.AgentId == agentId,
            SousChemins<SaisieTemps>(s => s.Agent.Entite.Chemin, perimetre.Chemins),
            SousChemins<SaisieTemps>(s => s.Projet!.CheminEntite, perimetre.Chemins)));
    }

    private static Expression<Func<Projet, bool>> ProjetVisible(Perimetre perimetre)
    {
        ArgumentNullException.ThrowIfNull(perimetre);
        var agentId = perimetre.AgentId;
        var date = perimetre.Date;
        return Ou(
            p => p.MembreProjets.Any(m => m.AgentId == agentId
                && (m.DateDebut == null || m.DateDebut <= date) && (m.DateFin == null || m.DateFin >= date)),
            SousChemins<Projet>(p => p.CheminEntite, perimetre.Chemins));
    }

    private static Expression<Func<T, bool>> Ou<T>(params Expression<Func<T, bool>>[] conditions)
    {
        var x = Expression.Parameter(typeof(T), "x");
        var corps = conditions.Select(c => (Expression)Expression.Invoke(c, x)).Aggregate(Expression.OrElse);
        return Expression.Lambda<Func<T, bool>>(corps, x);
    }

    /// <summary>Applique le filtre projet à travers la navigation <paramref name="projet"/> (EF déplie l'Invoke).</summary>
    private static Expression<Func<T, bool>> ViaProjet<T>(Expression<Func<T, Projet>> projet, Perimetre perimetre) =>
        Expression.Lambda<Func<T, bool>>(Expression.Invoke(ProjetVisible(perimetre), projet.Body), projet.Parameters);

    /// <summary>« chemin &lt;@ c1 OR chemin &lt;@ c2 … » ; faux si le périmètre n'a aucun chemin.</summary>
    private static Expression<Func<T, bool>> SousChemins<T>(Expression<Func<T, string>> chemin, IReadOnlyList<string> racines)
    {
        Expression corps = Expression.Constant(false);
        foreach (var racine in racines)
        {
            Expression<Func<string, bool>> test = c => ((LTree)c).IsDescendantOf(new LTree(racine));
            corps = Expression.OrElse(corps, Expression.Invoke(test, chemin.Body));
        }

        return Expression.Lambda<Func<T, bool>>(corps, chemin.Parameters);
    }
}
