using Gprojet.Backend.Entities.Planification;

namespace Gprojet.Backend.Services.Planification;

/// <summary>Code WBS « ordre de la phase . ordre de la tâche » (le modèle n'a pas de sous-tâche).</summary>
internal static class Wbs
{
    public static void Recalculer(IEnumerable<Tache> taches)
    {
        foreach (var t in taches)
        {
            var code = $"{t.Phase.Ordre}.{t.Ordre}";
            if (t.CodeWbs != code)
            {
                t.CodeWbs = code;
            }
        }
    }

    /// <summary>Numérote 1..n dans l'ordre donné puis recalcule les codes.</summary>
    public static void Renumeroter(IReadOnlyList<Tache> ordonnees)
    {
        for (var i = 0; i < ordonnees.Count; i++)
        {
            if (ordonnees[i].Ordre != i + 1)
            {
                ordonnees[i].Ordre = (short)(i + 1);
            }
        }

        Recalculer(ordonnees);
    }
}
