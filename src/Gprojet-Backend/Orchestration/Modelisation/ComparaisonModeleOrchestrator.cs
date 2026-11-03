using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Common.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Mapping.Modelisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;

namespace Gprojet.Backend.Orchestration.Modelisation;

/// <summary>Comparaison de deux versions d'un même projet (lecture seule, périmètre du projet : 404 sinon).</summary>
public sealed class ComparaisonModeleOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IDiagrammeRepository diagrammes)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    public async Task<IReadOnlyList<ChangementModeleDto>> ComparerAsync(Guid projetId, Guid deId, Guid versId, CancellationToken ct = default)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        return ComparateurModeles.Comparer(await DocumentAsync(projetId, deId, ct), await DocumentAsync(projetId, versId, ct));
    }

    /// <summary>Format d'échange (sans identifiant) complété des diagrammes, dont les éléments sont désignés par la clé logique de l'élément placé.</summary>
    private async Task<JsonObject> DocumentAsync(Guid projetId, Guid modeleId, CancellationToken ct)
    {
        var complet = Trouve(await Modeles.ChargerModeleCompletAsync(projetId, modeleId, ct), "Modèle");
        var racine = JsonSerializer.SerializeToNode(EchangeModeleMapper.VersEchange(complet), FormatEchangeModele.Options)!.AsObject();
        var refs = new Dictionary<Guid, string>();
        foreach (var m in complet.Modules)
        {
            foreach (var e in m.Entites)
            {
                refs[e.Id] = $"{m.Code}.{e.NomTechnique}";
            }

            foreach (var e in m.Enumerations)
            {
                refs[e.Id] = $"{m.Code}.{e.NomTechnique}";
            }
        }

        foreach (var a in complet.Associations)
        {
            refs[a.Id] = a.NomTechnique;
        }

        var liste = new JsonArray();
        foreach (var d in await diagrammes.ListerAsync(modeleId, ct))
        {
            var contenu = ContenuDiagramme.Lire(d.Contenu);
            var elements = new JsonArray();
            foreach (var e in d.ElementDiagrammes.Where(x => refs.ContainsKey(x.ElementId)))
            {
                elements.Add(new JsonObject
                {
                    ["typeElement"] = e.TypeElement.ToString(),
                    ["ref"] = refs[e.ElementId],
                    ["x"] = Nombre(e.X),
                    ["y"] = Nombre(e.Y),
                    ["largeur"] = e.Largeur is { } l ? Nombre(l) : null,
                    ["hauteur"] = e.Hauteur is { } h ? Nombre(h) : null,
                });
            }

            liste.Add(new JsonObject
            {
                ["type"] = d.Type.ToString(),
                ["nom"] = d.Nom,
                ["langage"] = d.Contenu is null ? null : contenu.Langage.ToString(),
                ["sourceTexte"] = d.SourceTexte,
                ["liens"] = contenu.Liens.Count == 0 ? null : string.Join(", ", contenu.Liens.Select(l => $"{l.Type}:{l.Id}").Order(StringComparer.Ordinal)),
                ["elements"] = elements,
            });
        }

        racine["diagrammes"] = liste;
        return racine;
    }

    private static string Nombre(decimal valeur) => valeur.ToString("0.##", CultureInfo.InvariantCulture);
}
