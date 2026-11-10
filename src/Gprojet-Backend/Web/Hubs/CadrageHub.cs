using Gprojet.Backend.Common;
using Gprojet.Backend.Orchestration.Cadrage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Gprojet.Backend.Web.Hubs;

/// <summary>
/// Canal temps réel d'un atelier : un groupe par session. Un client ne peut rejoindre que les sessions des projets de son périmètre ;
/// les événements sont ensuite poussés par le serveur (<see cref="ICadrageDiffuseur"/>) : aucune écriture ne passe par le hub.
/// </summary>
[Authorize]
public sealed class CadrageHub(AtelierOrchestrator ateliers, IHttpContextAccessor accesseur) : Hub
{
    public const string Chemin = "/hubs/cadrage";
    public const string MethodeClient = "Evenement";

    public static string Groupe(Guid sessionId) => $"cadrage:{sessionId}";

    /// <summary>Rejoint le groupe de la session si le projet est dans le périmètre de l'appelant (sinon : erreur, groupe non rejoint).</summary>
    public async Task RejoindreSession(Guid projetId, Guid sessionId)
    {
        // Le contexte HTTP de la connexion porte l'identité : on le rend visible au périmètre de l'appelant.
        accesseur.HttpContext ??= Context.GetHttpContext();
        try
        {
            await ateliers.VerifierAccesAsync(projetId, sessionId, Context.ConnectionAborted);
        }
        catch (IntrouvableException)
        {
            throw new HubException("Session introuvable.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, Groupe(sessionId));
    }

    public Task QuitterSession(Guid sessionId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, Groupe(sessionId));
}
