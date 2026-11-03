using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Modelisation;

/// <summary>
/// Exports serveur d'un diagramme. SVG : MCD et classes uniquement (un diagramme documentaire est rendu par le navigateur : 422). PDF : MCD / classes
/// dessinés (positions, libellés, traits) ; diagramme documentaire = titre, type, liens et texte source. Le modèle est chargé en entier.
/// </summary>
public interface IExportDiagrammeService
{
    string Svg(Diagramme diagramme, ModeleDomaine modele);

    byte[] Pdf(Diagramme diagramme, ModeleDomaine modele);
}
