using System.Collections.Frozen;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Commun.Vues;

/// <summary>Liste blanche des champs filtrables de chaque cible : tout ce qui n'y figure pas est refusé par l'analyseur.</summary>
public static class CatalogueChamps
{
    private static readonly FrozenDictionary<CibleVue, FrozenDictionary<string, ChampFiltrable>> Champs = new Dictionary<CibleVue, ChampFiltrable[]>
    {
        [CibleVue.Projet] =
        [
            new("code", nameof(Projet.Code), TypeChamp.Texte),
            new("intitule", nameof(Projet.Intitule), TypeChamp.Texte),
            new("statut", nameof(Projet.Statut), TypeChamp.Enum, typeof(StatutProjet)),
            new("priorite", nameof(Projet.Priorite), TypeChamp.Enum, typeof(Priorite)),
            new("meteo", nameof(Projet.Meteo), TypeChamp.Enum, typeof(Meteo)),
            new("avancement", nameof(Projet.AvancementPct), TypeChamp.Nombre),
            new("date_debut_prevue", nameof(Projet.DateDebutPrevue), TypeChamp.Date),
            new("date_fin_prevue", nameof(Projet.DateFinPrevue), TypeChamp.Date),
            new("chef", nameof(Projet.ChefProjetId), TypeChamp.Agent),
        ],
        [CibleVue.Tache] =
        [
            new("code", nameof(Tache.CodeWbs), TypeChamp.Texte),
            new("titre", nameof(Tache.Titre), TypeChamp.Texte),
            new("statut", "Statut.Code", TypeChamp.Texte),
            new("categorie", "Statut.Categorie", TypeChamp.Enum, typeof(CategorieStatut)),
            new("priorite", nameof(Tache.Priorite), TypeChamp.Enum, typeof(Priorite)),
            new("avancement", nameof(Tache.AvancementPct), TypeChamp.Nombre),
            new("date_debut_prevue", nameof(Tache.DateDebutPrevue), TypeChamp.Date),
            new("date_fin_prevue", nameof(Tache.DateFinPrevue), TypeChamp.Date),
            new("est_critique", nameof(Tache.EstCritique), TypeChamp.Booleen),
            new("responsable", nameof(Tache.ResponsableId), TypeChamp.Agent),
        ],
        [CibleVue.Ticket] =
        [
            new("numero", nameof(Ticket.Numero), TypeChamp.Texte),
            new("titre", nameof(Ticket.Titre), TypeChamp.Texte),
            new("statut", "Statut.Code", TypeChamp.Texte),
            new("categorie", "Statut.Categorie", TypeChamp.Enum, typeof(CategorieStatut)),
            new("priorite", nameof(Ticket.Priorite), TypeChamp.Enum, typeof(Priorite)),
            new("severite", nameof(Ticket.Severite), TypeChamp.Enum, typeof(Severite)),
            new("est_bloquant", nameof(Ticket.EstBloquant), TypeChamp.Booleen),
            new("date_echeance", nameof(Ticket.DateEcheance), TypeChamp.Date),
            new("assigne", nameof(Ticket.AssigneId), TypeChamp.Agent),
            new("rapporteur", nameof(Ticket.RapporteurId), TypeChamp.Agent),
        ],
    }.ToFrozenDictionary(p => p.Key, p => p.Value.ToFrozenDictionary(c => c.Nom, StringComparer.Ordinal));

    public static IReadOnlyCollection<ChampFiltrable> Pour(CibleVue cible) => Champs[cible].Values;

    public static bool TryGet(CibleVue cible, string nom, out ChampFiltrable champ) =>
        Champs[cible].TryGetValue(nom.ToLowerInvariant(), out champ!);
}
