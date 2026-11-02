using System.Text.Json;
using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>
/// Format d'échange JSON d'un modèle (export / import, P10-T05). Écriture déterministe : indentée, fins de ligne <c>\n</c>, valeurs nulles omises,
/// énumérations en texte. Lecture stricte (frontière de confiance) : propriété inconnue, paramètre obligatoire absent, null interdit, nombre en texte
/// ou énumération numérique refusés.
/// </summary>
public static class FormatEchangeModele
{
    /// <summary>Seule version du format prise en charge ; un fichier d'une autre version est refusé.</summary>
    public const int VersionCourante = 1;

    /// <summary>Taille maximale d'un fichier importé (5 Mo).</summary>
    public const long TailleMaxOctets = 5 * 1024 * 1024;

    public const string TypeContenu = "application/json";

    public static JsonSerializerOptions Options { get; } = Creer();

    private static JsonSerializerOptions Creer()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            NewLine = "\n",
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true,
            NumberHandling = JsonNumberHandling.Strict,
        };
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}
