using Gprojet.Backend.Contracts.Planification;
using Gprojet.Backend.Contracts.Temps;

namespace Gprojet.Front.Models.Temps;

/// <summary>Feuille d'une semaine avec ce qu'il faut pour la libeller et saisir : catégories actives et tâches/tickets imputables.</summary>
public sealed record SemaineTemps(FeuilleTempsDto Feuille, IReadOnlyList<CategorieActiviteDto> Categories, IReadOnlyList<CibleSaisie> Cibles)
{
    public bool Modifiable => Feuille.Statut is StatutDeFeuilleTemps.Brouillon or StatutDeFeuilleTemps.Rejetee;

    public string Categorie(Guid id) => Categories.FirstOrDefault(c => c.Id == id)?.Libelle ?? "-";

    public CibleSaisie? Cible(string cle) => Cibles.FirstOrDefault(c => c.Cle == cle);

    public static IReadOnlyList<CibleSaisie> CiblesDe(IEnumerable<TicketDto> tickets, IEnumerable<TacheDto> taches) =>
    [
        .. tickets.Select(k => new CibleSaisie("k:" + k.Id, $"{k.Numero} - {k.Titre}", k.TacheId, k.Id)),
        .. taches.Select(t => new CibleSaisie("t:" + t.Id, $"{t.CodeWbs} - {t.Titre}", t.Id, null)),
    ];

    public static string ClasseStatut(StatutDeFeuilleTemps s) => s switch
    {
        StatutDeFeuilleTemps.Soumise => "soumise",
        StatutDeFeuilleTemps.Validee or StatutDeFeuilleTemps.Verrouillee => "validee",
        StatutDeFeuilleTemps.Rejetee => "rejete",
        _ => "brouillon",
    };
}
