using Gprojet.Backend.Contracts.Conception;

namespace Gprojet.Front.Models.Conception;

/// <summary>Présentation des statuts d'écran : classe de badge de la charte et icône (l'état reste porté par le libellé, jamais par la seule couleur).</summary>
public static class ApparenceEcrans
{
    public static string Classe(StatutDeEcran s) => s switch
    {
        StatutDeEcran.Brouillon => "a-faire",
        StatutDeEcran.AValider => "en-attente",
        _ => "termine",
    };

    public static string Icone(StatutDeEcran s) => s switch
    {
        StatutDeEcran.Brouillon => "fa-pen",
        StatutDeEcran.AValider => "fa-hourglass-half",
        _ => "fa-circle-check",
    };

    public static string IconeComposant(TypeDeChamp t) => t switch
    {
        TypeDeChamp.ZoneTexte => "fa-align-left",
        TypeDeChamp.Nombre => "fa-hashtag",
        TypeDeChamp.Date => "fa-calendar-days",
        TypeDeChamp.Liste => "fa-list",
        TypeDeChamp.CaseACocher => "fa-square-check",
        TypeDeChamp.Fichier => "fa-paperclip",
        _ => "fa-font",
    };

    /// <summary>Nouvel ordre des identifiants quand <paramref name="id"/> est déplacé avant <paramref name="avant"/> (null : en fin de liste).</summary>
    public static IReadOnlyList<Guid> Deplacer(IReadOnlyList<Guid> ids, Guid id, Guid? avant)
    {
        var liste = ids.Where(x => x != id).ToList();
        var index = avant is { } a ? liste.IndexOf(a) : -1;
        liste.Insert(index < 0 ? liste.Count : index, id);
        return liste;
    }

    /// <summary>Nouvel ordre quand <paramref name="id"/> monte (<paramref name="delta"/> = -1) ou descend (+1) d'un rang.</summary>
    public static IReadOnlyList<Guid> Decaler(IReadOnlyList<Guid> ids, Guid id, int delta)
    {
        var liste = ids.ToList();
        var i = liste.IndexOf(id);
        var j = i + delta;
        if (i < 0 || j < 0 || j >= liste.Count)
        {
            return liste;
        }

        (liste[i], liste[j]) = (liste[j], liste[i]);
        return liste;
    }
}
