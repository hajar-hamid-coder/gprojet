using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Cadrage;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Cadrage;

public sealed class IdeeService(IIdeeRepository idees, ISuiviProjetService suivi) : IIdeeService
{
    public async Task CreerAsync(Projet projet, Idee saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        saisie.ProjetId = projet.Id;
        saisie.AuteurId = acteurId;
        saisie.Numero = await idees.ProchainNumeroAsync(projet.Id, ct);
        idees.Ajouter(saisie);
    }

    public async Task ModifierAsync(Projet projet, Idee existante, Idee saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (existante.Statut == StatutIdee.Convertie)
        {
            throw new ConflitException("Une idée convertie en exigence n'est plus modifiable.");
        }

        existante.Titre = saisie.Titre;
        existante.Contexte = saisie.Contexte;
        existante.Problematique = saisie.Problematique;
        existante.Objectifs = saisie.Objectifs;
        existante.Beneficiaires = saisie.Beneficiaires;
        existante.ContraintesReglementaires = saisie.ContraintesReglementaires;
        existante.Statut = saisie.Statut;
        existante.Valeur = saisie.Valeur;
        existante.Effort = saisie.Effort;
    }

    public async Task NoterAsync(Projet projet, Idee idee, Idee scoring, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (idee.Statut == StatutIdee.Convertie)
        {
            throw new ConflitException("Une idée convertie en exigence n'est plus modifiable.");
        }

        idee.Reach = scoring.Reach;
        idee.Impact = scoring.Impact;
        idee.Confiance = scoring.Confiance;
        idee.Valeur = scoring.Valeur;
        idee.Effort = scoring.Effort;
    }

    public async Task SupprimerAsync(Projet projet, Idee idee, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        idees.Supprimer(idee);
    }
}
