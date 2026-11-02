using Gprojet.Backend.Contracts.Modelisation;

namespace Gprojet.Front.Models.Modelisation;

/// <summary>Saisie du dialogue « héritage » : parent (ou aucun) d'une entité ; cycles et parent d'un autre modèle sont refusés par le serveur (422).</summary>
public sealed class FormulaireHeritage
{
    public Guid EntiteId { get; set; }

    public Guid? ParentId { get; set; }

    /// <summary>Saisie complète de l'entité (PUT) dont seul le parent change.</summary>
    public static SaisieEntiteDto VersDto(EntiteDto e, Guid? parentId) => new(
        e.ModuleId, e.Nom, e.NomTechnique, e.NomPluriel, e.LibelleUi, e.Description, e.Stereotype, e.EstAbstraite, e.StrategieHeritage,
        parentId, e.EstRacineAgregat, e.AvecAudit, e.AvecSuppressionLogique, e.AvecConcurrence, e.GenererApi, e.GenererPages,
        e.AttributLibelleId, e.Version);
}
