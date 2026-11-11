using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Conception;
using Gprojet.Backend.Entities.Modelisation;

namespace Gprojet.Backend.Services.Conception;

/// <summary>
/// Héritage des contraintes de l'attribut du modèle par un champ d'écran (fonctions pures). Un champ lié hérite de l'attribut (obligatoire, longueur,
/// unicité, bornes, expression, énumération) ; il peut être plus strict mais jamais moins : relâcher un attribut obligatoire, ou dépasser sa longueur, est une règle métier violée (422).
/// </summary>
public static class ContraintesChamp
{
    /// <param name="attribut">Attribut lié (null : champ libre).</param>
    /// <param name="obligatoireChamp">Obligation propre au champ (valeur enregistrée).</param>
    /// <param name="longueurChamp">Longueur propre au champ (plus stricte que celle de l'attribut) ; non persistée dans le schéma actuel.</param>
    public static ContraintesEffectives Calculer(Attribut? attribut, bool obligatoireChamp, int? longueurChamp = null)
    {
        var herite = attribut?.EstObligatoire == true;
        var longueur = attribut?.Longueur;
        if (longueurChamp is { } l)
        {
            longueur = longueur is { } m ? Math.Min(l, m) : l;
        }

        return new ContraintesEffectives(herite || obligatoireChamp, herite, longueur, attribut?.EstUnique == true, attribut?.ValeurMin, attribut?.ValeurMax,
            attribut?.RegexValidation, attribut?.EnumerationId, ComposantParDefaut(attribut));
    }

    /// <summary>Valeur à enregistrer : l'obligation héritée est recopiée, sinon la demande (absente = facultatif).</summary>
    public static bool ObligatoireAEnregistrer(Attribut? attribut, bool? demande) => attribut?.EstObligatoire == true || demande == true;

    /// <summary>Un champ ne peut pas être moins strict que son attribut (422).</summary>
    public static void ExigerNonRelache(Attribut? attribut, bool? obligatoireDemande, int? longueurChamp = null)
    {
        if (attribut?.EstObligatoire == true && obligatoireDemande == false)
        {
            throw new RegleMetierException($"Le champ est lié à l'attribut obligatoire « {attribut.Nom} » : il ne peut pas être facultatif.");
        }

        if (attribut?.Longueur is { } max && longueurChamp > max)
        {
            throw new RegleMetierException($"La longueur du champ ne peut pas dépasser celle de l'attribut « {attribut.Nom} » ({max}).");
        }
    }

    /// <summary>Composant par défaut : contrôle d'interface de l'attribut s'il est défini, sinon déduit du type logique ; Texte sans attribut.</summary>
    public static TypeChamp ComposantParDefaut(Attribut? attribut)
    {
        if (attribut is null)
        {
            return TypeChamp.Texte;
        }

        if (attribut.ControleUi is { } controle)
        {
            return controle switch
            {
                ControleUi.Zone => TypeChamp.ZoneTexte,
                ControleUi.Nombre => TypeChamp.Nombre,
                ControleUi.Date => TypeChamp.Date,
                ControleUi.Liste => TypeChamp.Liste,
                ControleUi.Case => TypeChamp.CaseACocher,
                ControleUi.Fichier => TypeChamp.Fichier,
                _ => TypeChamp.Texte,
            };
        }

        return attribut.TypeLogique switch
        {
            TypeLogique.TexteLong or TypeLogique.Json => TypeChamp.ZoneTexte,
            TypeLogique.Entier or TypeLogique.Decimal => TypeChamp.Nombre,
            TypeLogique.Booleen => TypeChamp.CaseACocher,
            TypeLogique.Date or TypeLogique.DateHeure => TypeChamp.Date,
            TypeLogique.Enum => TypeChamp.Liste,
            TypeLogique.Fichier => TypeChamp.Fichier,
            _ => TypeChamp.Texte,
        };
    }
}
