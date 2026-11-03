using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Templates par défaut embarqués dans l'assembly (<c>Services/Generation/Templates/*.scriban</c>, ressources <c>Generation.Templates.{nom}.scriban</c>) :
/// le catalogue fixe la couche, la portée et le chemin de sortie de chacun. Surchargeables en base par leur nom (<see cref="ResolutionTemplates"/>).
/// P11-T01 ne livre que des templates de démonstration du moteur ; les templates de couches arrivent avec P11-T02 et suivantes.
/// </summary>
internal static class TemplatesEmbarques
{
    private static readonly (string Nom, CoucheTemplate Couche, PorteeTemplate Portee, string CheminSortie)[] Catalogue =
    [
        ("demonstration-entite", CoucheTemplate.Entite, PorteeTemplate.Entite, "demonstration/{{ module.namespace }}/{{ entite.classe }}.g.cs"),
        ("demonstration-module", CoucheTemplate.Entite, PorteeTemplate.Module, "demonstration/{{ module.namespace }}/Module{{ module.code | pascal }}.g.cs"),
        ("demonstration-modele", CoucheTemplate.Sql, PorteeTemplate.Modele, "demonstration/schemas.sql"),
    ];

    public static IReadOnlyList<DefinitionTemplate> Tous { get; } = [.. Catalogue.Select(Charger)];

    private static DefinitionTemplate Charger((string Nom, CoucheTemplate Couche, PorteeTemplate Portee, string CheminSortie) t)
    {
        var ressource = $"Generation.Templates.{t.Nom}.scriban";
        using var flux = typeof(TemplatesEmbarques).Assembly.GetManifestResourceStream(ressource)
                         ?? throw new InvalidOperationException($"Template embarqué introuvable : {ressource}.");
        using var lecteur = new StreamReader(flux);
        return new DefinitionTemplate(t.Nom, t.Couche, t.Portee, t.CheminSortie, lecteur.ReadToEnd(), OrigineTemplate.Embarque);
    }
}
