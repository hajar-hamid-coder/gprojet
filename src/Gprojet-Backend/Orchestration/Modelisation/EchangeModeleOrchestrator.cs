using System.Text.Json;
using Gprojet.Backend.Common;
using Gprojet.Backend.Contracts.Modelisation;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Mapping.Modelisation;
using Gprojet.Backend.Repositories;
using Gprojet.Backend.Repositories.Modelisation;
using Gprojet.Backend.Repositories.Projets;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Orchestration.Modelisation;

/// <summary>
/// Export / import d'un modèle complet au format d'échange JSON versionné (P10-T05). L'import crée une nouvelle version BROUILLON du projet en une seule
/// transaction (tout ou rien) : fichier lu en flux borné (413 au-delà de <see cref="FormatEchangeModele.TailleMaxOctets"/>), version de format contrôlée,
/// contrôle complet du fichier (<see cref="ControleFichierModele"/>), puis chaque élément est créé par le service de la saisie unitaire (mêmes règles, mêmes
/// droits). Projet hors périmètre : 404 avant toute lecture du fichier.
/// </summary>
public sealed class EchangeModeleOrchestrator(
    IModeleRepository modeles,
    IProjetRepository projets,
    IPerimetreCourant perimetre,
    ICurrentUser utilisateur,
    IHorloge horloge,
    IUnitOfWork unite,
    IModeleService modeleService,
    IEnumerationService enumerationService,
    IEntiteService entiteService,
    IAttributService attributService,
    IIndexService indexService,
    IMethodeService methodeService,
    IAssociationService associationService,
    IDiagrammeRepository diagrammes)
    : OrchestrateurModelisation(modeles, projets, perimetre, utilisateur, horloge, unite)
{
    /// <summary>Fichier JSON du modèle (octets UTF-8 déterministes) et nom de fichier proposé.</summary>
    public async Task<(byte[] Contenu, string NomFichier)> ExporterAsync(Guid projetId, Guid modeleId, CancellationToken ct = default)
    {
        await ExigerProjetVisibleAsync(projetId, ct);
        var complet = Trouve(await Modeles.ChargerModeleCompletAsync(projetId, modeleId, ct), "Modèle");
        return (JsonSerializer.SerializeToUtf8Bytes(EchangeModeleMapper.VersEchange(complet), FormatEchangeModele.Options), $"modele-v{complet.Version}.json");
    }

    /// <summary>
    /// Nouvelle version par copie profonde du modèle <paramref name="sourceId"/> (même statut de départ que tout import : BROUILLON, numéro = dernier + 1) :
    /// modèle, éléments (via l'export / import, mêmes règles et mêmes droits) puis diagrammes avec leurs éléments, remappés vers les nouveaux
    /// identifiants. Tout ou rien : en cas d'échec la transaction est annulée et rien n'est créé.
    /// </summary>
    public async Task<ModeleDto> NouvelleVersionAsync(Guid projetId, Guid sourceId, CancellationToken ct = default)
    {
        var neuf = await EcrireRetourAsync(projetId, null, async (c, t) =>
        {
            var source = Trouve(await Modeles.ChargerModeleCompletAsync(projetId, sourceId, t), "Modèle");
            var cree = await CreerAsync(c, EchangeModeleMapper.VersEchange(source), _ => { }, t);
            await CopierDiagrammesAsync(source, Trouve(await Modeles.ChargerModeleCompletAsync(projetId, cree.Id, t), "Modèle"), t);
            return cree;
        }, ct);
        return ModelisationMapper.VersDto(neuf);
    }

    private async Task CopierDiagrammesAsync(ModeleDomaine source, ModeleDomaine neuf, CancellationToken t)
    {
        var anciens = Cles(source).ToDictionary(x => x.Id, x => (x.Type, x.Cle));
        var nouveaux = Cles(neuf).ToDictionary(x => (x.Type, x.Cle), x => x.Id);
        foreach (var d in await diagrammes.ListerAsync(source.Id, t))
        {
            var copie = new Diagramme { ModeleId = neuf.Id, Type = d.Type, Nom = d.Nom, Contenu = d.Contenu, SourceTexte = d.SourceTexte };
            diagrammes.Ajouter(copie);
            foreach (var e in d.ElementDiagrammes.Where(e => anciens.ContainsKey(e.ElementId)))
            {
                diagrammes.Ajouter(new ElementDiagramme
                {
                    DiagrammeId = copie.Id,
                    TypeElement = e.TypeElement,
                    ElementId = nouveaux[anciens[e.ElementId]],
                    X = e.X,
                    Y = e.Y,
                    Largeur = e.Largeur,
                    Hauteur = e.Hauteur,
                    Style = e.Style,
                });
            }
        }
    }

    /// <summary>Entités, énumérations et associations du modèle par clé logique (identique d'une version à l'autre).</summary>
    private static IEnumerable<(Guid Id, TypeElementDiagramme Type, string Cle)> Cles(ModeleDomaine modele) =>
        modele.Modules.SelectMany(m => m.Entites.Select(e => (e.Id, TypeElementDiagramme.Entite, $"{m.Code}.{e.NomTechnique}"))
            .Concat(m.Enumerations.Select(e => (e.Id, TypeElementDiagramme.Enumeration, $"{m.Code}.{e.NomTechnique}"))))
            .Concat(modele.Associations.Select(a => (a.Id, TypeElementDiagramme.Association, a.NomTechnique)));

    /// <summary>Modèle créé, ou (null, erreurs avec chemin JSON) si le fichier est refusé ; rien n'est alors enregistré.</summary>
    public async Task<(ModeleDto? Modele, IReadOnlyList<ErreurImportDto> Erreurs)> ImporterAsync(Guid projetId, Stream corps, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(corps);
        await ExigerProjetVisibleAsync(projetId, ct);
        var (fichier, erreur) = Lire(await LireBorneAsync(corps, ct));
        if (fichier is null)
        {
            return (null, [erreur!]);
        }

        var erreurs = ControleFichierModele.Controler(fichier);
        if (erreurs.Count > 0)
        {
            return (null, erreurs);
        }

        var chemin = "$";
        try
        {
            var modele = await EcrireRetourAsync(projetId, null, async (c, t) =>
            {
                var cree = await CreerAsync(c, fichier, x => chemin = x, t);
                return cree;
            }, ct);
            return (ModelisationMapper.VersDto(modele), []);
        }
        catch (Exception e) when (e is RegleMetierException or ConflitException)
        {
            // Règle vérifiée par un service à la création : la transaction est annulée, l'erreur porte le chemin de l'élément en cours.
            return (null, [new ErreurImportDto(chemin, e.Message)]);
        }
    }

    private async Task<ModeleDomaine> CreerAsync(ContexteEcriture c, ModeleEchangeDto fichier, Action<string> etape, CancellationToken t)
    {
        var modele = new ModeleDomaine();
        SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(fichier), modele);
        await modeleService.CreerAsync(c, modele, t);
        await Unite.CommitAsync(t);
        var cm = c with { Modele = modele };

        // Chaque élément est enregistré aussitôt : les contrôles des services (unicités, appartenance au modèle) interrogent la base.
        async Task Creer(string chemin, Func<Task> creation)
        {
            etape(chemin);
            await creation();
            await Unite.CommitAsync(t);
        }

        var modules = new Dictionary<string, Module>(StringComparer.Ordinal);
        var enumerations = new Dictionary<(string, string), Guid>();
        for (var i = 0; i < fichier.Modules.Count; i++)
        {
            var m = fichier.Modules[i];
            var module = new Module();
            SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(m), module);
            await Creer($"$.modules[{i}]", () => modeleService.CreerModuleAsync(cm, module, t));
            modules[m.Code] = module;
            for (var j = 0; j < m.Enumerations.Count; j++)
            {
                var e = m.Enumerations[j];
                var enumeration = new Enumeration();
                SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(e, module.Id), enumeration);
                await Creer($"$.modules[{i}].enumerations[{j}]", () => enumerationService.CreerAsync(cm, enumeration, t));
                enumerations[(m.Code, e.NomTechnique)] = enumeration.Id;
                for (var k = 0; k < e.Valeurs.Count; k++)
                {
                    var valeur = new ValeurEnumeration();
                    SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(e.Valeurs[k]), valeur);
                    await Creer($"$.modules[{i}].enumerations[{j}].valeurs[{k}]", () => enumerationService.AjouterValeurAsync(cm, enumeration, valeur, t));
                }
            }
        }

        var entites = new Dictionary<(string, string), Entite>();
        foreach (var (code, e, chemin) in OrdreHeritage(fichier))
        {
            var entite = new Entite();
            var parent = e.Parent is { } p ? entites[(p.Module, p.NomTechnique)].Id : (Guid?)null;
            SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(e, modules[code].Id, parent), entite);
            await Creer(chemin, () => entiteService.CreerAsync(cm, entite, t));
            entites[(code, e.NomTechnique)] = entite;
        }

        Guid? Enumeration(ReferenceElementDto? r) => r is null ? null : enumerations[(r.Module, r.NomTechnique)];

        for (var i = 0; i < fichier.Modules.Count; i++)
        {
            for (var j = 0; j < fichier.Modules[i].Entites.Count; j++)
            {
                var e = fichier.Modules[i].Entites[j];
                var chemin = $"$.modules[{i}].entites[{j}]";
                var entite = entites[(fichier.Modules[i].Code, e.NomTechnique)];
                var attributs = new Dictionary<string, Guid>(StringComparer.Ordinal);
                for (var k = 0; k < e.Attributs.Count; k++)
                {
                    var attribut = new Attribut();
                    SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(e.Attributs[k], Enumeration(e.Attributs[k].Enumeration)), attribut);
                    await Creer($"{chemin}.attributs[{k}]", () => attributService.CreerAsync(cm, entite, null, attribut, t));
                    attributs[attribut.NomTechnique] = attribut.Id;
                }

                if (e.AttributLibelle is { } libelle)
                {
                    entite.AttributLibelleId = attributs[libelle];
                    await Creer($"{chemin}.attributLibelle", () => entiteService.ModifierAsync(cm, entite, t));
                }

                for (var k = 0; k < e.Index.Count; k++)
                {
                    var index = new IndexEntite();
                    SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(e.Index[k]), index);
                    await Creer($"{chemin}.index[{k}]", () => indexService.CreerAsync(cm, entite, index, t));
                    for (var l = 0; l < e.Index[k].Attributs.Count; l++)
                    {
                        var ligne = new IndexAttribut();
                        var source = e.Index[k].Attributs[l];
                        SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(source, attributs[source.Attribut]), ligne);
                        await Creer($"{chemin}.index[{k}].attributs[{l}]", () => indexService.AjouterAttributAsync(cm, index, ligne, t));
                    }
                }

                for (var k = 0; k < e.Methodes.Count; k++)
                {
                    var methode = new Methode();
                    SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(e.Methodes[k]), methode);
                    await Creer($"{chemin}.methodes[{k}]", () => methodeService.CreerAsync(cm, entite, methode, t));
                    for (var l = 0; l < e.Methodes[k].Parametres.Count; l++)
                    {
                        var parametre = new ParametreMethode();
                        SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(e.Methodes[k].Parametres[l]), parametre);
                        await Creer($"{chemin}.methodes[{k}].parametres[{l}]", () => methodeService.AjouterParametreAsync(cm, methode, parametre, t));
                    }
                }
            }
        }

        for (var i = 0; i < fichier.Associations.Count; i++)
        {
            var a = fichier.Associations[i];
            var association = new Association();
            SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(a), association);
            await Creer($"$.associations[{i}]", () => associationService.CreerAsync(cm, association, t));
            for (var k = 0; k < a.Attributs.Count; k++)
            {
                var attribut = new Attribut();
                SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(a.Attributs[k], Enumeration(a.Attributs[k].Enumeration)), attribut);
                await Creer($"$.associations[{i}].attributs[{k}]", () => attributService.CreerAsync(cm, null, association, attribut, t));
            }

            for (var k = 0; k < a.Pattes.Count; k++)
            {
                var patte = new Patte();
                var r = a.Pattes[k].Entite;
                SaisieModelisationMapper.Appliquer(EchangeModeleMapper.VersSaisie(a.Pattes[k], entites[(r.Module, r.NomTechnique)].Id), patte);
                await Creer($"$.associations[{i}].pattes[{k}]", () => associationService.AjouterPatteAsync(cm, association, patte, t));
            }
        }

        return modele;
    }

    /// <summary>Entités du fichier, chaque parent d'héritage avant ses enfants (le contrôle du fichier a exclu références inconnues et cycles).</summary>
    private static List<(string Module, EntiteEchangeDto Entite, string Chemin)> OrdreHeritage(ModeleEchangeDto fichier)
    {
        var restantes = fichier.Modules.SelectMany((m, i) => m.Entites.Select((e, j) => (m.Code, e, $"$.modules[{i}].entites[{j}]"))).ToList();
        var ordre = new List<(string, EntiteEchangeDto, string)>();
        var placees = new HashSet<(string, string)>();
        while (restantes.Count > 0)
        {
            var pretes = restantes.Where(x => x.e.Parent is not { } p || placees.Contains((p.Module, p.NomTechnique))).ToList();
            if (pretes.Count == 0)
            {
                throw new InvalidOperationException("Héritage cyclique non détecté par le contrôle du fichier.");
            }

            ordre.AddRange(pretes);
            placees.UnionWith(pretes.Select(x => (x.Code, x.e.NomTechnique)));
            restantes.RemoveAll(pretes.Contains);
        }

        return ordre;
    }

    /// <summary>Corps lu en entier, sans jamais dépasser la taille maximale (413).</summary>
    private static async Task<byte[]> LireBorneAsync(Stream corps, CancellationToken ct)
    {
        using var tampon = new MemoryStream();
        var bloc = new byte[81920];
        int lus;
        while ((lus = await corps.ReadAsync(bloc, ct)) > 0)
        {
            if (tampon.Length + lus > FormatEchangeModele.TailleMaxOctets)
            {
                throw new FichierTropGrosException($"Le fichier dépasse {FormatEchangeModele.TailleMaxOctets / (1024 * 1024)} Mo.");
            }

            tampon.Write(bloc, 0, lus);
        }

        return tampon.ToArray();
    }

    /// <summary>Fichier désérialisé, ou l'erreur : JSON invalide, version de format absente ou inconnue, structure non conforme.</summary>
    private static (ModeleEchangeDto? Fichier, ErreurImportDto? Erreur) Lire(byte[] contenu)
    {
        try
        {
            using var document = JsonDocument.Parse(contenu);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("formatVersion", out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out var version))
            {
                return (null, new ErreurImportDto("$.formatVersion", "Version de format absente : ce fichier n'est pas un export de modèle."));
            }

            if (version != FormatEchangeModele.VersionCourante)
            {
                return (null, new ErreurImportDto("$.formatVersion",
                    $"Version de format {version} non prise en charge : seule la version {FormatEchangeModele.VersionCourante} est acceptée."));
            }

            return (document.RootElement.Deserialize<ModeleEchangeDto>(FormatEchangeModele.Options), null);
        }
        catch (JsonException e)
        {
            return (null, new ErreurImportDto(e.Path ?? "$",
                $"JSON non conforme au format d'échange (ligne {(e.LineNumber ?? 0) + 1}) : valeur absente, nulle, de mauvais type ou propriété inconnue."));
        }
    }
}
