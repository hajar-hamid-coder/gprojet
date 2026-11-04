using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Generation;

/// <summary>
/// Sort d'un fichier lors d'une régénération : NOUVEAU, INCHANGE, MODIFIE_PAR_GENERATEUR (réécrit), CONFLIT (retouché à la main : écrasé seulement
/// sur confirmation), SUPPRIME_DU_MODELE (supprimé seulement sur confirmation), IGNORE_UNE_SEULE_FOIS et MANUEL (jamais touchés).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatutRegenerationDto
{
    Nouveau,
    Inchange,
    ModifieParGenerateur,
    Conflit,
    SupprimeDuModele,
    IgnoreUneSeuleFois,
    Manuel,
}
