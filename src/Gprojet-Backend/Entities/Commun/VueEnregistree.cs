using Gprojet.Backend.Entities.Organisation;

namespace Gprojet.Backend.Entities.Commun;

/// <summary>
/// Table commun.vue_enregistree : filtre enregistré d'un agent. Elle stocke la requête (texte du langage fermé), jamais de résultat :
/// chaque lecteur la rejoue dans son propre périmètre. Partagée, elle est lisible par les agents de <see cref="PartageEntite"/> et de ses sous-entités.
/// </summary>
public class VueEnregistree : EntiteAuditable
{
    public Guid AgentId { get; set; }

    public string Nom { get; set; } = null!;

    public CibleVue Cible { get; set; }

    public string Requete { get; set; } = null!;

    public Guid? PartageEntiteId { get; set; }

    public Agent Agent { get; set; } = null!;

    public EntiteOrganisationnelle? PartageEntite { get; set; }
}
