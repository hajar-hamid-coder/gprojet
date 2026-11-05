namespace Gprojet.Front.Models.Gitlab;

/// <summary>Présentation d'un état de pipeline GitLab : classe de badge de la charte, icône et clé de libellé. L'état reste porté par le texte, jamais par la seule couleur.</summary>
public static class ApparencePipeline
{
    public static string Classe(string statut) => statut switch
    {
        "success" => "termine",
        "failed" => "urgent",
        "running" => "en-cours",
        "pending" => "en-attente",
        "canceled" => "annule",
        _ => "a-faire",
    };

    public static string Icone(string statut) => statut switch
    {
        "success" => "fa-circle-check",
        "failed" => "fa-circle-xmark",
        "running" => "fa-spinner",
        "pending" => "fa-clock",
        "canceled" => "fa-ban",
        _ => "fa-circle-question",
    };

    /// <summary>Clé de ressource du libellé ; les états inconnus (skipped, manual…) partagent un libellé générique.</summary>
    public static string CleLibelle(string statut) => statut is "success" or "failed" or "running" or "pending" or "canceled"
        ? "CoPipeline" + char.ToUpperInvariant(statut[0]) + statut[1..]
        : "CoPipelineAutre";

    /// <summary>Un lien GitLab n'est rendu que s'il est en http(s) : jamais de schéma <c>javascript:</c>.</summary>
    public static string? LienSur(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" ? u.AbsoluteUri : null;
}
