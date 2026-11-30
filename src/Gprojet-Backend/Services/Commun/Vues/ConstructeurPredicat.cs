using System.Linq.Expressions;
using System.Reflection;

namespace Gprojet.Backend.Services.Commun.Vues;

/// <summary>
/// Convertit un <see cref="NoeudRequete"/> en prédicat typé <c>Expression&lt;Func&lt;T, bool&gt;&gt;</c> : les seules propriétés lues sont celles du catalogue,
/// les valeurs entrent comme constantes typées (EF les paramètre). Aucun SQL, aucune expression dynamique.
/// </summary>
public static class ConstructeurPredicat
{
    private static readonly MethodInfo ToLower = typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!;
    private static readonly MethodInfo Contient = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;

    /// <param name="agentId">Valeur de <c>MOI</c> : l'agent qui exécute la requête.</param>
    /// <param name="aujourdhui">Valeur de <c>AUJOURDHUI</c>.</param>
    public static Expression<Func<T, bool>> Construire<T>(NoeudRequete noeud, Guid agentId, DateOnly aujourdhui)
    {
        var x = Expression.Parameter(typeof(T), "x");
        return Expression.Lambda<Func<T, bool>>(Convertir(noeud, x, agentId, aujourdhui), x);
    }

    private static Expression Convertir(NoeudRequete noeud, ParameterExpression x, Guid agentId, DateOnly jour) => noeud switch
    {
        NoeudRequete.Et e => Expression.AndAlso(Convertir(e.Gauche, x, agentId, jour), Convertir(e.Droite, x, agentId, jour)),
        NoeudRequete.Ou o => Expression.OrElse(Convertir(o.Gauche, x, agentId, jour), Convertir(o.Droite, x, agentId, jour)),
        NoeudRequete.Non n => Expression.Not(Convertir(n.Operande, x, agentId, jour)),
        NoeudRequete.Comparaison c => Comparer(c, x, agentId, jour),
        _ => throw new ArgumentOutOfRangeException(nameof(noeud)),
    };

    private static Expression Comparer(NoeudRequete.Comparaison c, ParameterExpression x, Guid agentId, DateOnly jour)
    {
        var propriete = c.Champ.Propriete.Split('.').Aggregate((Expression)x, Expression.Property);
        return c.Champ.Type switch
        {
            TypeChamp.Texte => Texte(c, propriete),
            TypeChamp.Enum => Enumeration(c, propriete),
            TypeChamp.Booleen => Simple(c.Operateur, propriete, Expression.Constant(c.Valeurs[0])),
            TypeChamp.Agent => Simple(c.Operateur, Expression.Convert(propriete, typeof(Guid?)),
                Expression.Constant(c.Valeurs[0] is ValeurSpeciale.Moi ? agentId : (Guid?)null, typeof(Guid?))),
            _ => Ordonne(c, propriete, jour), // nombre, date
        };
    }

    private static Expression Texte(NoeudRequete.Comparaison c, Expression propriete)
    {
        var minuscule = Expression.Call(propriete, ToLower);
        Expression Valeur(object v) => Expression.Constant(((string)v).ToLowerInvariant());
        return c.Operateur switch
        {
            OperateurRequete.Contient => Expression.Call(minuscule, Contient, Valeur(c.Valeurs[0])),
            OperateurRequete.Dans => OuDe(c.Valeurs.Select(v => Expression.Equal(minuscule, Valeur(v)))),
            _ => Simple(c.Operateur, minuscule, Valeur(c.Valeurs[0])),
        };
    }

    private static Expression Ordonne(NoeudRequete.Comparaison c, Expression propriete, DateOnly jour)
    {
        // Valeurs et propriété en type nullable : les opérateurs « levés » de C# gardent la comparaison valide pour les colonnes optionnelles.
        var nullable = typeof(Nullable<>).MakeGenericType(Nullable.GetUnderlyingType(propriete.Type) ?? propriete.Type);
        var gauche = Expression.Convert(propriete, nullable);
        Expression Valeur(object v) => Expression.Constant(v is ValeurSpeciale ? jour : v, nullable);
        return c.Operateur == OperateurRequete.Dans
            ? OuDe(c.Valeurs.Select(v => Expression.Equal(gauche, Valeur(v))))
            : Simple(c.Operateur, gauche, Valeur(c.Valeurs[0]));
    }

    /// <summary>Énumération : le prédicat devient « propriété = v1 OU propriété = v2 … » sur les membres retenus (l'ordre est celui de la déclaration).</summary>
    private static Expression Enumeration(NoeudRequete.Comparaison c, Expression propriete)
    {
        var tous = AnalyseurRequete.ValeursEnum(Nullable.GetUnderlyingType(propriete.Type) ?? propriete.Type);
        var rang = c.Valeurs.Select(v => tous.ToList().IndexOf((Enum)v)).ToArray();
        var retenus = tous.Where((_, i) => c.Operateur switch
        {
            OperateurRequete.Egal or OperateurRequete.Dans => rang.Contains(i),
            OperateurRequete.Different => i != rang[0],
            OperateurRequete.Inferieur => i < rang[0],
            OperateurRequete.InferieurOuEgal => i <= rang[0],
            OperateurRequete.Superieur => i > rang[0],
            _ => i >= rang[0],
        });
        return OuDe(retenus.Select(v => Expression.Equal(propriete, Expression.Constant(v, propriete.Type))));
    }

    private static BinaryExpression Simple(OperateurRequete op, Expression gauche, Expression droite) => op switch
    {
        OperateurRequete.Egal => Expression.Equal(gauche, droite),
        OperateurRequete.Different => Expression.NotEqual(gauche, droite),
        OperateurRequete.Inferieur => Expression.LessThan(gauche, droite),
        OperateurRequete.InferieurOuEgal => Expression.LessThanOrEqual(gauche, droite),
        OperateurRequete.Superieur => Expression.GreaterThan(gauche, droite),
        OperateurRequete.SuperieurOuEgal => Expression.GreaterThanOrEqual(gauche, droite),
        _ => throw new ArgumentOutOfRangeException(nameof(op)),
    };

    /// <summary>Disjonction ; ensemble vide : faux.</summary>
    private static Expression OuDe(IEnumerable<Expression> termes) =>
        termes.Aggregate((Expression)Expression.Constant(false), Expression.OrElse);
}
