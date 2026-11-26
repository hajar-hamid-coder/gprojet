using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Securite;

namespace Gprojet.Backend.Services.Securite;

/// <summary>Score de base CVSS 3.1 (spécification FIRST, §7) à partir d'un vecteur « CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:H/I:H/A:H ». Métriques temporelles et d'environnement non prises en charge.</summary>
public static class CalculCvss
{
    private static readonly string[] Metriques = ["AV", "AC", "PR", "UI", "S", "C", "I", "A"];

    /// <summary>Score de base 0.0 à 10.0 ; vecteur invalide : <see cref="RequeteInvalideException"/> (400).</summary>
    public static decimal Score(string vecteur)
    {
        var m = Lire(vecteur);
        var changee = m["S"] == "C";
        var av = Poids(m["AV"], ("N", 0.85), ("A", 0.62), ("L", 0.55), ("P", 0.2));
        var ac = Poids(m["AC"], ("L", 0.77), ("H", 0.44));
        var pr = Poids(m["PR"], ("N", 0.85), ("L", changee ? 0.68 : 0.62), ("H", changee ? 0.5 : 0.27));
        var ui = Poids(m["UI"], ("N", 0.85), ("R", 0.62));
        var cia = new[] { Impact(m["C"]), Impact(m["I"]), Impact(m["A"]) };
        _ = Poids(m["S"], ("U", 0), ("C", 0));

        var iss = 1 - (1 - cia[0]) * (1 - cia[1]) * (1 - cia[2]);
        var impact = changee ? 7.52 * (iss - 0.029) - 3.25 * Math.Pow(iss - 0.02, 15) : 6.42 * iss;
        if (impact <= 0)
        {
            return 0m;
        }

        var exploitabilite = 8.22 * av * ac * pr * ui;
        return (decimal)Arrondi(Math.Min(changee ? 1.08 * (impact + exploitabilite) : impact + exploitabilite, 10));
    }

    public static CriticiteVulnerabilite Criticite(decimal score) => score switch
    {
        0m => CriticiteVulnerabilite.Aucune,
        < 4m => CriticiteVulnerabilite.Faible,
        < 7m => CriticiteVulnerabilite.Moyenne,
        < 9m => CriticiteVulnerabilite.Elevee,
        _ => CriticiteVulnerabilite.Critique,
    };

    /// <summary>Roundup de la spécification : plus petit dixième supérieur ou égal, insensible aux erreurs de virgule flottante.</summary>
    private static double Arrondi(double x)
    {
        var entier = (long)Math.Round(x * 100000);
        return entier % 10000 == 0 ? entier / 100000.0 : (Math.Floor(entier / 10000.0) + 1) / 10.0;
    }

    private static double Impact(string v) => Poids(v, ("H", 0.56), ("L", 0.22), ("N", 0));

    private static double Poids(string valeur, params (string Code, double Poids)[] table)
    {
        foreach (var (code, poids) in table)
        {
            if (code == valeur)
            {
                return poids;
            }
        }

        throw new RequeteInvalideException("Vecteur CVSS invalide : valeur de métrique inconnue.");
    }

    private static Dictionary<string, string> Lire(string vecteur)
    {
        var parties = (vecteur ?? string.Empty).Trim().Split('/');
        if (parties.Length != Metriques.Length + 1 || parties[0] != "CVSS:3.1")
        {
            throw new RequeteInvalideException("Vecteur CVSS invalide : attendu CVSS:3.1/AV:./AC:./PR:./UI:./S:./C:./I:./A:.");
        }

        var m = new Dictionary<string, string>();
        foreach (var p in parties.Skip(1))
        {
            var kv = p.Split(':');
            if (kv.Length != 2 || !Metriques.Contains(kv[0]) || !m.TryAdd(kv[0], kv[1]))
            {
                throw new RequeteInvalideException("Vecteur CVSS invalide : métrique inconnue ou répétée.");
            }
        }

        return m;
    }
}
