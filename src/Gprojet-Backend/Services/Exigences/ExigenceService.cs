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
