using Gprojet.Backend.Common.Gitlab;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Repositories.Projets;

namespace Gprojet.Backend.Services.Projets;

public sealed class DepotsGitlabService(IClientGitlab gitlab, IDepotGitlabRepository depots) : IDepotsGitlabService
{
    private const string Branche = "main";
    private const string CheminModeleMr = ".gitlab/merge_request_templates/Default.md";

    private const string ModeleMr = """
        ## Objet

        <!-- Ce que change cette merge request et pourquoi. -->

        ## Tickets liés

        <!-- Closes #numéro -->

        ## Vérifications

        - [ ] Les tests passent
        - [ ] Relecture par un pair
        """;

    public async Task ProvisionnerAsync(Projet projet, Func<DepotGitlab, CancellationToken, Task> apresChaqueDepot, CancellationToken ct = default)
    {
        var existants = await depots.ListerAsync(projet.Id, ct);
        var groupeId = existants.Select(d => (long?)d.GroupeGitlabId).FirstOrDefault();
        groupeId ??= (await gitlab.CreerGroupeAsync(projet.Code, projet.Code.ToLowerInvariant(), ct)).Id;

        foreach (var type in Enum.GetValues<TypeDepotGitlab>().Where(t => existants.All(d => d.TypeDepot != t)))
        {
            var chemin = type.ToString().ToLowerInvariant();
            var depot = await gitlab.CreerDepotAsync(groupeId.Value, type.ToString(), chemin, $"{projet.Intitule} : {chemin}", ct);
            await gitlab.ProtegerBrancheAsync(depot.Id, Branche, ct);
            await gitlab.CreerFichierAsync(depot.Id, Branche, CheminModeleMr, ModeleMr, "Modèle de merge request", ct);
            await apresChaqueDepot(new DepotGitlab
            {
                ProjetId = projet.Id,
                TypeDepot = type,
                GroupeGitlabId = groupeId.Value,
                DepotGitlabId = depot.Id,
                Chemin = depot.PathWithNamespace,
                UrlWeb = depot.WebUrl,
            }, ct);
        }
    }
}
