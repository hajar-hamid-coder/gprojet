using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Exigences;

public sealed class ReferentielExigencesService(IRegleGestionRepository regles, ITermeGlossaireRepository glossaire, ISuiviProjetService suivi) : IReferentielExigencesService
{
    public async Task AjouterRegleAsync(Projet projet, RegleGestion saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        saisie.ProjetId = projet.Id;
        saisie.Numero = await regles.ProchainNumeroAsync(projet.Id, ct);
        regles.Ajouter(saisie);
    }

    public async Task ModifierRegleAsync(Projet projet, RegleGestion existante, RegleGestion saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        existante.Titre = saisie.Titre;
        existante.Description = saisie.Description;
    }

    public async Task SupprimerRegleAsync(Projet projet, RegleGestion regle, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        regles.Supprimer(regle);
    }

    public async Task AjouterTermeAsync(Projet projet, TermeGlossaire saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        await glossaire.VerrouillerAsync(projet.Id, ct);
        await ExigerUniqueAsync(projet.Id, saisie.Terme, null, ct);
        saisie.ProjetId = projet.Id;
        glossaire.Ajouter(saisie);
    }

    public async Task ModifierTermeAsync(Projet projet, TermeGlossaire existant, TermeGlossaire saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        await glossaire.VerrouillerAsync(projet.Id, ct);
        await ExigerUniqueAsync(projet.Id, saisie.Terme, existant.Id, ct);
        existant.Terme = saisie.Terme;
        existant.Definition = saisie.Definition;
        existant.Synonymes = saisie.Synonymes;
    }

    public async Task SupprimerTermeAsync(Projet projet, TermeGlossaire terme, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        glossaire.Supprimer(terme);
    }

    private async Task ExigerUniqueAsync(Guid projetId, string terme, Guid? sauf, CancellationToken ct)
    {
        if (await glossaire.ExisteAsync(projetId, terme, sauf, ct))
        {
            throw new ConflitException($"Le terme « {terme} » existe déjà dans le glossaire du projet.");
        }
    }
}
