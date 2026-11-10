using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Cadrage;
using Gprojet.Backend.Repositories.Cadrage;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Cadrage;

namespace Gprojet.Backend.Orchestration.Cadrage;

/// <summary>Note de cadrage d'un projet. Projet hors périmètre : 404. Tout le contenu vient du seul projet demandé (idées, exigences, ateliers).</summary>
public sealed class NoteCadrageOrchestrator(
    IProjetRepository projets,
    IIdeeRepository idees,
    IAtelierRepository ateliers,
    IExigenceRepository exigences,
    IPerimetreCourant perimetre)
{
    public async Task<NoteCadrageDto> GenererAsync(Guid projetId, CancellationToken ct = default)
    {
        var projet = await projets.ObtenirPourSuiviAsync(projetId, await perimetre.ObtenirAsync(ct), ct) ?? throw new IntrouvableException("Projet introuvable.");
        var classement = Priorisation.Classer(await idees.ListerAsync(projetId, ct), MethodeClassement.Rice);
        var sessions = new List<AtelierAvecPostIts>();
        foreach (var s in await ateliers.ListerSessionsAsync(projetId, ct))
        {
            sessions.Add(new AtelierAvecPostIts(s, await ateliers.ListerPostItsAsync(s.Id, ct)));
        }

        var contenu = NoteCadrage.Generer(projet, classement, await exigences.ListerAsync(projetId, ct), sessions);
        return new NoteCadrageDto(NoteCadrage.NomFichier(projet.Code), contenu);
    }
}
