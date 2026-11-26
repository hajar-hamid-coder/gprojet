using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Securite;
using Gprojet.Backend.Repositories.Securite;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Securite;

public sealed class ChecklistSecuriteService(IChecklistSecuriteRepository checklists, ISuiviProjetService suivi) : IChecklistSecuriteService
{
    public async Task<ChecklistSecurite> CreerAsync(Projet projet, Phase? phase, ReferentielSecurite referentiel, string? titre, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var checklist = new ChecklistSecurite
        {
            ProjetId = projet.Id,
            PhaseId = phase?.Id,
            Referentiel = referentiel,
            Titre = string.IsNullOrWhiteSpace(titre) ? CatalogueChecklists.Titre(referentiel) : titre.Trim(),
        };
        short ordre = 0;
        foreach (var (code, libelle) in CatalogueChecklists.Points(referentiel))
        {
            checklist.Points.Add(new PointControle { Ordre = ++ordre, Code = code, Libelle = libelle });
        }

        checklists.Ajouter(checklist);
        return checklist;
    }

    public async Task DeciderPointAsync(Projet projet, ChecklistSecurite checklist, Guid pointId, StatutPointControle statut, string? commentaire, Guid acteurId, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        var point = checklist.Points.FirstOrDefault(p => p.Id == pointId) ?? throw new IntrouvableException("Point de contrôle introuvable.");
        var aVerifier = statut == StatutPointControle.AVerifier;
        point.Statut = statut;
        point.Commentaire = string.IsNullOrWhiteSpace(commentaire) ? null : commentaire.Trim();
        point.VerifieParId = aVerifier ? null : acteurId;
        point.VerifieLe = aVerifier ? null : maintenant;
        checklist.Statut = EstComplete(checklist) ? StatutChecklistSecurite.Terminee : StatutChecklistSecurite.EnCours;
    }

    public async Task ExigerCompletesAsync(Phase phase, CancellationToken ct = default)
    {
        if (!await checklists.ObligatoireAsync(ct))
        {
            return;
        }

        var deLaPhase = await checklists.ListerDePhaseAsync(phase.Id, ct);
        if (deLaPhase.Count == 0 || deLaPhase.Any(c => !EstComplete(c)))
        {
            throw new ConflitException($"Checklist de sécurité incomplète : la phase « {phase.Nom} » exige au moins une checklist dont tous les points ont un verdict.");
        }
    }

    private static bool EstComplete(ChecklistSecurite c) => c.Points.All(p => p.Statut != StatutPointControle.AVerifier);
}
