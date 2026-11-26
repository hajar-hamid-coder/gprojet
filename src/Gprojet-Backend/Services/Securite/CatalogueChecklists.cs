using Gprojet.Backend.Entities.Securite;

namespace Gprojet.Backend.Services.Securite;

/// <summary>Modèles de checklist fournis : OWASP Top 10 (2021) et chapitres ASVS 4.0. Les points sont copiés dans la checklist du projet (le modèle n'est pas versionné en base).</summary>
public static class CatalogueChecklists
{
    private static readonly (string Code, string Libelle)[] Owasp =
    [
        ("A01:2021", "Contrôle d'accès défaillant"),
        ("A02:2021", "Défaillances cryptographiques"),
        ("A03:2021", "Injection"),
        ("A04:2021", "Conception non sécurisée"),
        ("A05:2021", "Mauvaise configuration de sécurité"),
        ("A06:2021", "Composants vulnérables et obsolètes"),
        ("A07:2021", "Identification et authentification défaillantes"),
        ("A08:2021", "Manque d'intégrité des données et du logiciel"),
        ("A09:2021", "Carence de journalisation et de supervision"),
        ("A10:2021", "Falsification de requête côté serveur (SSRF)"),
    ];

    private static readonly (string Code, string Libelle)[] Asvs =
    [
        ("V1", "Architecture, conception et modélisation des menaces"),
        ("V2", "Authentification"),
        ("V3", "Gestion des sessions"),
        ("V4", "Contrôle d'accès"),
        ("V5", "Validation, assainissement et encodage"),
        ("V6", "Cryptographie des données stockées"),
        ("V7", "Gestion des erreurs et journalisation"),
        ("V8", "Protection des données"),
        ("V9", "Communications"),
        ("V10", "Code malveillant"),
        ("V11", "Logique métier"),
        ("V12", "Fichiers et ressources"),
        ("V13", "API et services web"),
        ("V14", "Configuration"),
    ];

    public static string Titre(ReferentielSecurite referentiel) => referentiel switch
    {
        ReferentielSecurite.OwaspTop10 => "OWASP Top 10 (2021)",
        ReferentielSecurite.Asvs => "OWASP ASVS 4.0",
        _ => throw new ArgumentOutOfRangeException(nameof(referentiel)),
    };

    public static IReadOnlyList<(string Code, string Libelle)> Points(ReferentielSecurite referentiel) => referentiel switch
    {
        ReferentielSecurite.OwaspTop10 => Owasp,
        ReferentielSecurite.Asvs => Asvs,
        _ => throw new ArgumentOutOfRangeException(nameof(referentiel)),
    };
}
