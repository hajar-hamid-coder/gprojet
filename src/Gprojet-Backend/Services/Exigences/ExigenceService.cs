using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Cadrage;
using Gprojet.Backend.Entities.Exigences;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Exigences;
using Gprojet.Backend.Services.Cadrage;
using Gprojet.Backend.Services.Projets;

namespace Gprojet.Backend.Services.Exigences;

public sealed class ExigenceService(IExigenceRepository exigences, ISuiviProjetService suivi, IAtelierService ateliers) : IExigenceService
{
    private const int TitreMax = 250;
    private const int SourceMax = 200;

    private static readonly Dictionary<StatutExigence, StatutExigence[]> Transitions = new Dictionary<StatutExigence, StatutExigence[]>
    {
        [StatutExigence.Brouillon] = [StatutExigence.AValider, StatutExigence.Obsolete],
        [StatutExigence.AValider] = [StatutExigence.Validee, StatutExigence.Rejetee, StatutExigence.Brouillon],
        [StatutExigence.Validee] = [StatutExigence.Obsolete],
        [StatutExigence.Rejetee] = [StatutExigence.Brouillon, StatutExigence.Obsolete],
        [StatutExigence.Obsolete] = [],
    };

    public async Task<Exigence> ConvertirPostItAsync(Projet projet, SessionAtelier session, PostIt postIt, TypeExigence type, PrioriteExigence priorite, Perimetre perimetre, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, perimetre.AgentId, jour, ct);
        if (!ateliers.PeutAnimer(session, perimetre))
        {
            throw new AccesRefuseException("Seul l'animateur de la session (ou un chef) peut convertir un post-it.");
        }

        await exigences.VerrouillerAsync(projet.Id, ct); // avant le contrôle : deux conversions simultanées se sérialisent
        if (await exigences.ExisteParPostItAsync(postIt.Id, ct))
        {
            throw new ConflitException("Ce post-it a déjà été converti en exigence.");
        }

        return await CreerAsync(projet, type, priorite, postIt.Libelle, $"Atelier : {session.Titre}", ideeId: null, postIt.Id, ct);
    }

    public async Task<Exigence> ConvertirIdeeAsync(Projet projet, Idee idee, TypeExigence type, PrioriteExigence priorite, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        await exigences.VerrouillerAsync(projet.Id, ct);
        if (idee.Statut == StatutIdee.Convertie || await exigences.ExisteParIdeeAsync(idee.Id, ct))
        {
            throw new ConflitException("Cette idée a déjà été convertie en exigence.");
        }

        var exigence = await CreerAsync(projet, type, priorite, idee.Titre, $"Idée IDE-{idee.Numero:D3}", idee.Id, postItId: null, ct);
        exigence.Description = idee.Problematique ?? idee.Contexte;
        idee.Statut = StatutIdee.Convertie;
        return exigence;
    }

    public async Task<Exigence> AjouterAsync(Projet projet, Exigence saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        await exigences.VerrouillerAsync(projet.Id, ct);
        var exigence = await CreerAsync(projet, saisie.TypeExigence, saisie.Priorite, saisie.Titre, saisie.Source ?? string.Empty, ideeId: null, postItId: null, ct);
        exigence.Description = saisie.Description;
        exigence.Source = saisie.Source;
        return exigence;
    }

    public async Task ModifierAsync(Projet projet, Exigence existante, Exigence saisie, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        ExigerModifiable(existante);
        if (existante.Statut is StatutExigence.Validee)
        {
            throw new ConflitException("Une exigence validée ne se modifie que par une demande de changement.");
        }

        existante.TypeExigence = saisie.TypeExigence;
        existante.Titre = saisie.Titre;
        existante.Description = saisie.Description;
        existante.Priorite = saisie.Priorite;
        existante.Source = saisie.Source;
    }

    public async Task ChangerStatutAsync(Projet projet, Exigence exigence, StatutExigence statut, Perimetre perimetre, DateOnly jour, DateTimeOffset maintenant, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, perimetre.AgentId, jour, ct);
        ExigerModifiable(exigence);
        if (!Transitions[exigence.Statut].Contains(statut))
        {
            throw new ConflitException($"Transition de statut impossible : {exigence.Statut} vers {statut}.");
        }

        if (statut is StatutExigence.Validee or StatutExigence.Rejetee)
        {
            if (perimetre.Role == RoleHierarchique.Agent)
            {
                throw new AccesRefuseException("La validation ou le rejet d'une exigence est réservé aux chefs (service, division, direction).");
            }

            exigence.ValideParId = perimetre.AgentId;
            exigence.ValideLe = maintenant;
        }
        else
        {
            exigence.ValideParId = null;
            exigence.ValideLe = null;
        }

        exigence.Statut = statut;
    }

    public async Task SupprimerAsync(Projet projet, Exigence exigence, Guid acteurId, DateOnly jour, CancellationToken ct = default)
    {
        await suivi.ExigerEcritureAsync(projet, acteurId, jour, ct);
        if (!exigence.EstCourante || exigence.Statut != StatutExigence.Brouillon || exigence.Version != 1)
        {
            throw new ConflitException("Seule une exigence en brouillon, jamais validée, peut être supprimée (sinon : statut obsolète).");
        }

        exigences.Supprimer(exigence);
    }

    private static void ExigerModifiable(Exigence exigence)
    {
        if (!exigence.EstCourante)
        {
            throw new ConflitException("Une ancienne version d'exigence est en lecture seule.");
        }

        if (exigence.Statut == StatutExigence.Obsolete)
        {
            throw new ConflitException("Une exigence obsolète n'est plus modifiable.");
        }
    }

    private async Task<Exigence> CreerAsync(Projet projet, TypeExigence type, PrioriteExigence priorite, string texte, string source, Guid? ideeId, Guid? postItId, CancellationToken ct)
    {
        var exigence = new Exigence
        {
            ProjetId = projet.Id,
            Numero = await exigences.ProchainNumeroAsync(projet.Id, ct),
            TypeExigence = type,
            Titre = texte.Length <= TitreMax ? texte : texte[..TitreMax],
            Description = texte.Length <= TitreMax ? null : texte,
            Priorite = priorite,
            Source = source.Length <= SourceMax ? source : source[..SourceMax],
            Statut = StatutExigence.Brouillon,
            IdeeId = ideeId,
            PostItId = postItId,
        };
        exigences.Ajouter(exigence);
        return exigence;
    }
}
