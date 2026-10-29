using Gprojet.Backend.Contracts.Temps;

namespace Gprojet.Front.Models.Temps;

/// <summary>Saisie en cours d'édition. Le jour est l'indice 0..6 dans la semaine.</summary>
public sealed class FormulaireSaisie
{
    public Guid? SaisieId { get; set; }
    public uint Version { get; set; }
    public int Jour { get; set; }
    public decimal DureeH { get; set; } = 1m;
    public Guid CategorieId { get; set; }
    public string Cible { get; set; } = "";
    public string? Commentaire { get; set; }

    public static string CleDe(Guid? tacheId, Guid? ticketId) => ticketId is { } k ? "k:" + k : tacheId is { } t ? "t:" + t : "";

    public static FormulaireSaisie De(SaisieTempsDto s, GrilleSemaine g) => new()
    {
        SaisieId = s.Id,
        Version = s.Version,
        Jour = Math.Max(0, g.Jours.ToList().IndexOf(s.DateSaisie)),
        DureeH = s.DureeH,
        CategorieId = s.CategorieId,
        Cible = CleDe(s.TacheId, s.TicketId),
        Commentaire = s.Commentaire,
    };

    /// <summary>Clé de ressource de la première erreur détectée avant tout envoi, ou null. Le serveur reste l'autorité.</summary>
    public string? Controler(GrilleSemaine grille, bool categorieProjet, CibleSaisie? cible)
    {
        if (DureeH <= 0 || DureeH > GrilleSemaine.LimiteJour || decimal.Round(DureeH, 2) != DureeH)
        {
            return "TpErrDuree";
        }

        if (categorieProjet && cible is null)
        {
            return "TpErrCible";
        }

        return grille.Depasse(grille.Jours[Jour], DureeH, SaisieId) ? "TpErrJour24" : null;
    }

    public SaisirTempsDto ToDto(DateOnly debutSemaine, bool categorieProjet, CibleSaisie? cible) => new(
        debutSemaine.AddDays(Jour), DureeH, CategorieId,
        categorieProjet ? cible?.TacheId : null, categorieProjet ? cible?.TicketId : null,
        string.IsNullOrWhiteSpace(Commentaire) ? null : Commentaire.Trim(), Version);
}
