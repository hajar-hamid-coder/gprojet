using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Temps;
using Gprojet.Backend.Repositories.Temps;

namespace Gprojet.Backend.Services.Temps;

public sealed class ChronometreService(
    IChronometreRepository chronometres,
    IFeuilleTempsRepository feuilles,
    ICategorieActiviteRepository categories,
    ISaisieTempsService saisies,
    IHorloge horloge) : IChronometreService
{
    /// <summary>Catégorie de projet retenue quand le démarrage n'en précise pas (H-116).</summary>
    public const string CodeCategorieParDefaut = "DEVELOPPEMENT";

    public Task<Chronometre?> ObtenirActifAsync(Guid agentId, CancellationToken ct = default) => chronometres.ObtenirActifAsync(agentId, ct);

    public async Task<Chronometre> DemarrerAsync(Guid agentId, Guid ticketId, Guid? categorieId, Perimetre perimetre, CancellationToken ct = default)
    {
        await chronometres.VerrouillerAsync(agentId, ct);
        var ticket = await feuilles.ObtenirTicketAsync(ticketId, perimetre, ct) ?? throw new IntrouvableException("Ticket introuvable.");
        var categorie = categorieId is { } id
            ? await categories.GetByIdAsync(id, ct) ?? throw new RequeteInvalideException("Catégorie d'activité inconnue.")
            : await categories.ObtenirParCodeAsync(CodeCategorieParDefaut, ct) ?? throw new RegleMetierException("Aucune catégorie par défaut : préciser la catégorie.");
        if (!categorie.Actif)
        {
            throw new RegleMetierException("Cette catégorie d'activité est désactivée.");
        }

        var essai = new SaisieTemps { DateSaisie = horloge.Aujourdhui, CategorieId = categorie.Id, TacheId = ticket.TacheId, TicketId = ticket.Id };
        await saisies.ControlerRattachementAsync(essai, agentId, perimetre, ct);

        var actif = await chronometres.ObtenirActifAsync(agentId, ct);
        if (actif is null)
        {
            actif = new Chronometre { AgentId = agentId };
            chronometres.Ajouter(actif);
        }
        else
        {
            await ConvertirAsync(actif, perimetre, false, ct);
        }

        // Une même ligne sert aux chronomètres successifs : l'index unique partiel interdit d'en insérer une seconde avant d'avoir supprimé la première.
        actif.TicketId = ticket.Id;
        actif.TacheId = ticket.TacheId;
        actif.ProjetId = essai.ProjetId!.Value;
        actif.CategorieId = categorie.Id;
        actif.Debut = horloge.Maintenant;
        return actif;
    }

    public async Task<SaisieTemps> ArreterAsync(Guid agentId, Perimetre perimetre, CancellationToken ct = default)
    {
        await chronometres.VerrouillerAsync(agentId, ct);
        var actif = await chronometres.ObtenirActifAsync(agentId, ct) ?? throw new IntrouvableException("Aucun chronomètre actif.");
        return await ConvertirAsync(actif, perimetre, true, ct);
    }

    /// <summary>Crée la saisie CHRONO (jour de début, quart d'heure supérieur) avec les règles de la saisie manuelle.</summary>
    private async Task<SaisieTemps> ConvertirAsync(Chronometre actif, Perimetre perimetre, bool supprimer, CancellationToken ct)
    {
        var fin = horloge.Maintenant;
        var jour = horloge.DateDe(actif.Debut);
        var semaine = SemaineTemps.LundiDe(jour);
        var feuille = await feuilles.VerrouillerAsync(actif.AgentId, semaine, ct) ?? saisies.CreerFeuille(actif.AgentId, semaine);
        var saisie = new SaisieTemps
        {
            DateSaisie = jour,
            DureeH = ArrondiChronometre.EnHeures(fin - actif.Debut),
            CategorieId = actif.CategorieId,
            TacheId = actif.TacheId,
            TicketId = actif.TicketId,
            Source = SourceSaisie.Chrono,
            ChronoDebut = actif.Debut,
            ChronoFin = fin,
        };
        await saisies.AjouterAsync(feuille, saisie, perimetre, ct);
        if (supprimer)
        {
            chronometres.Supprimer(actif);
        }

        return saisie;
    }
}
