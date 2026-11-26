using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Entities.Securite;
using Gprojet.Backend.Repositories.Securite;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Securite;

public sealed class MenaceService(IMenaceRepository menaces, ISuiviProjetService suivi) : IMenaceService
{
    public async Task CreerAsync(Projet projet, Menace menace, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        await ExigerDiagrammeAsync(projet.Id, menace.DiagrammeId, ct);
        menace.ProjetId = projet.Id;
        menace.Numero = await menaces.ProchainNumeroAsync(projet.Id, ct);
        menaces.Ajouter(menace);
    }

    public async Task ModifierAsync(Projet projet, Menace existante, Menace saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        await ExigerDiagrammeAsync(projet.Id, saisie.DiagrammeId, ct);
        existante.Titre = saisie.Titre;
        existante.Description = saisie.Description;
        existante.CategorieStride = saisie.CategorieStride;
        existante.ElementCible = saisie.ElementCible;
        existante.DiagrammeId = saisie.DiagrammeId;
        existante.Probabilite = saisie.Probabilite;
        existante.Impact = saisie.Impact;
        existante.ContreMesure = saisie.ContreMesure;
        existante.Statut = saisie.Statut;
    }

    private async Task ExigerDiagrammeAsync(Guid projetId, Guid? diagrammeId, CancellationToken ct)
    {
        if (diagrammeId is { } id && !await menaces.DiagrammeDuProjetAsync(projetId, id, ct))
        {
            throw new IntrouvableException("Diagramme introuvable.");
        }
    }
}
