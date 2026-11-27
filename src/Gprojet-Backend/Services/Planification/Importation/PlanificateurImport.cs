using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Planification.Importation;

/// <summary>
/// Construit le plan d'un import, sans rien écrire : nature de chaque élément (type source → ticket, sinon tâche), statut cible dans le workflow
/// (tâche : workflow par défaut ; ticket : celui de son type), priorité, tâche parente des tickets, rejets (titre vide, clé en double, type introuvable).
/// La simulation s'arrête ici : c'est le même plan qui sert ensuite à l'import réel.
/// </summary>
public static class PlanificateurImport
{
    /// <summary>Types sources importés comme tickets (normalisés) et leur type de ticket ; les autres types deviennent des tâches.</summary>
    private static readonly Dictionary<string, string> TypesParDefaut = new()
    {
        ["bug"] = "BUG", ["defect"] = "BUG", ["anomalie"] = "BUG", ["incident"] = "INCIDENT",
        ["subtask"] = "SOUS_TACHE", ["soustache"] = "SOUS_TACHE", ["question"] = "QUESTION",
    };

    private static readonly string[] MotsCritique = ["highest", "critical", "blocker", "urgent", "immediate", "critique", "bloquante", "immediat"];
    private static readonly string[] MotsHaute = ["high", "major", "haute", "elevee", "majeure"];
    private static readonly string[] MotsBasse = ["low", "minor", "trivial", "basse", "faible", "mineure"];

    private const string TypeParDefautPersonnalise = "SOUS_TACHE";

    public static PlanImport Construire(
        IReadOnlyList<ElementSource> sources,
        IReadOnlyList<StatutWorkflow> statutsTache,
        IReadOnlyDictionary<string, TypeTicketImport> typesTickets,
        IReadOnlyDictionary<string, string>? statutsExplicites,
        IReadOnlyList<string>? typesSourcesTickets,
        IReadOnlyList<string> avertissementsLecture)
    {
        var personnalises = typesSourcesTickets?.Select(CorrespondanceStatuts.Normaliser).ToHashSet();
        var correspondances = new Dictionary<(string, NatureImport), CorrespondanceStatut>();
        var vues = new HashSet<string>();
        var elements = new List<ElementPlanifie>();
        foreach (var s in sources)
        {
            var type = CorrespondanceStatuts.Normaliser(s.Type);
            var codeType = personnalises is null
                ? TypesParDefaut.GetValueOrDefault(type)
                : personnalises.Contains(type) ? TypesParDefaut.GetValueOrDefault(type, TypeParDefautPersonnalise) : null;
            var nature = codeType is null ? NatureImport.Tache : NatureImport.Ticket;
            var erreur = s.Titre.Length == 0 ? "Titre manquant."
                : s.Cle is not null && !vues.Add(s.Cle) ? "Clé en double dans le fichier."
                : null;
            TypeTicketImport? typeTicket = null;
            if (erreur is null && codeType is not null && !typesTickets.TryGetValue(codeType, out typeTicket))
            {
                erreur = $"Type de ticket {codeType} introuvable ou inactif.";
            }

            StatutWorkflow? statut = null;
            if (erreur is null)
            {
                var (st, origine) = CorrespondanceStatuts.Resoudre(s.Statut, typeTicket?.Statuts ?? statutsTache, statutsExplicites);
                statut = st;
                if (s.Statut is not null)
                {
                    correspondances.TryAdd((s.Statut, nature), new CorrespondanceStatut(s.Statut, nature, st.Libelle, origine));
                }
            }

            elements.Add(new ElementPlanifie(s, nature, statut?.Code, statut?.Id, typeTicket?.Id, DeduirePriorite(s.Priorite), null, erreur));
        }

        return Rattacher(elements, [.. correspondances.Values], avertissementsLecture);
    }

    /// <summary>Tâche parente de chaque ticket : suit les parents (ticket ou tâche) jusqu'à une tâche valide du fichier, sinon tâche d'accueil.</summary>
    private static PlanImport Rattacher(List<ElementPlanifie> elements, IReadOnlyList<CorrespondanceStatut> statuts, IReadOnlyList<string> avertissements)
    {
        var parCle = elements.Where(e => e.CleSource is not null && e.Erreur is null).GroupBy(e => e.CleSource!).ToDictionary(g => g.Key, g => g.First());
        var avert = avertissements.ToList();
        var accueil = 0;
        for (var i = 0; i < elements.Count; i++)
        {
            var e = elements[i];
            if (e.Erreur is not null || e.Nature != NatureImport.Ticket)
            {
                continue;
            }

            var parent = e.Source.ParentCle;
            for (var profondeur = 0; parent is not null && parent != e.CleSource && profondeur < 50
                && parCle.TryGetValue(parent, out var p) && p.Nature == NatureImport.Ticket; profondeur++)
            {
                parent = p.Source.ParentCle;
            }

            if (parent is not null && parCle.TryGetValue(parent, out var tache) && tache.Nature == NatureImport.Tache)
            {
                elements[i] = e with { CleTache = parent };
            }
            else
            {
                accueil++;
            }
        }

        if (accueil > 0)
        {
            avert.Add($"{accueil} ticket(s) sans tâche parente dans le fichier seront rangés dans une tâche d'accueil « Tickets importés ».");
        }

        return new PlanImport(elements, statuts, avert, accueil > 0);
    }

    private static Priorite DeduirePriorite(string? source)
    {
        var p = CorrespondanceStatuts.Normaliser(source);
        if (MotsCritique.Any(p.Contains))
        {
            return Priorite.Critique;
        }

        if (MotsHaute.Any(p.Contains))
        {
            return Priorite.Haute;
        }

        return MotsBasse.Any(p.Contains) ? Priorite.Basse : Priorite.Normale;
    }
}
