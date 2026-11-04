using System.Security.Cryptography;
using System.Text;

namespace Gprojet.Backend.Services.Generation;

/// <summary>
/// Fichier produit : chemin relatif contrôlé (séparateur <c>/</c>), contenu à fins de ligne <c>\n</c>, template d'origine ;
/// <see cref="GenereUneSeuleFois"/> : à n'écrire que s'il n'existe pas encore (<see cref="DefinitionTemplate.GenereUneSeuleFois"/>).
/// </summary>
public sealed record FichierGenere(string Chemin, string Contenu, string Template, bool GenereUneSeuleFois = false)
{
    private static readonly UTF8Encoding Utf8SansBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Octets à écrire : UTF-8 sans BOM.</summary>
    public byte[] EnOctets() => Utf8SansBom.GetBytes(Contenu);

    /// <summary>SHA-256 hexadécimal minuscule des octets écrits (manifeste de régénération).</summary>
    public string Empreinte() => Convert.ToHexStringLower(SHA256.HashData(EnOctets()));
}
