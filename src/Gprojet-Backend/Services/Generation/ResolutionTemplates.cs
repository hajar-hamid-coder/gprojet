using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Résolution des templates par nom : template de la configuration du projet &gt; template global en base (<c>config_id</c> NULL) &gt; template
/// embarqué ; à niveau égal, la plus grande <c>version</c> l'emporte (puis l'id). Un template en base sans homologue embarqué s'ajoute ;
/// celui d'une autre configuration est ignoré. <c>est_defaut</c> n'intervient pas (informatif). La surcharge de portée MODULE d'un template embarqué
/// rendu par énumération l'est aussi (<see cref="DefinitionTemplate.ParEnumeration"/>), et celle d'un fichier de socle reste « généré une seule fois »
/// (<see cref="DefinitionTemplate.GenereUneSeuleFois"/>).
/// </summary>
internal static class ResolutionTemplates
{
    public static IReadOnlyList<DefinitionTemplate> Resoudre(IEnumerable<DefinitionTemplate> embarques, IEnumerable<TemplateGeneration> enBase, Guid? configId)
    {
        var resolus = embarques.ToDictionary(t => t.Nom, StringComparer.Ordinal);
        var parEnumeration = resolus.Values.Where(t => t.ParEnumeration).Select(t => t.Nom).ToHashSet(StringComparer.Ordinal);
        var uneSeuleFois = resolus.Values.Where(t => t.GenereUneSeuleFois).Select(t => t.Nom).ToHashSet(StringComparer.Ordinal);
        foreach (var t in Applicables(enBase, configId)) // le dernier l'emporte
        {
            resolus[t.Nom] = new DefinitionTemplate(t.Nom, t.Couche, t.Portee, t.CheminSortie, t.Contenu,
                t.ConfigId is null ? OrigineTemplate.Global : OrigineTemplate.Projet,
                t.Portee == PorteeTemplate.Module && parEnumeration.Contains(t.Nom), uneSeuleFois.Contains(t.Nom));
        }

        return [.. resolus.Values.OrderBy(t => t.Nom, StringComparer.Ordinal)];
    }

    /// <summary>Templates en base applicables à la configuration, du moins au plus prioritaire (global, puis projet ; version, puis id).</summary>
    public static IEnumerable<TemplateGeneration> Applicables(IEnumerable<TemplateGeneration> enBase, Guid? configId) =>
        enBase.Where(t => t.ConfigId is null || t.ConfigId == configId).OrderBy(t => t.ConfigId is null ? 0 : 1).ThenBy(t => t.Version).ThenBy(t => t.Id);
}
