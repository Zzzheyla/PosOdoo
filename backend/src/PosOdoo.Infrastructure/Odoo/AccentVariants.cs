namespace PosOdoo.Infrastructure.Odoo;

/// <summary>
/// Búsqueda por nombre que ignora tildes y la ñ: el cajero escribe "boli" y debe encontrar "Bolígrafo".
/// No se usa la extensión unaccent de PostgreSQL porque con 1 millón de productos pasa de 1 s. En su lugar se
/// generan las variantes con y sin tilde de lo escrito ("boli", "bolí", "bóli", "bólí") y Odoo las busca con OR:
/// cada una es un ilike normal, así que el tiempo de respuesta casi no cambia y no hay falsos positivos.
/// </summary>
public static class AccentVariants
{
    /// <summary>Máximo de variantes por búsqueda (si se pasa, solo se busca el texto tal como se escribió).</summary>
    public const int MaxVariants = 32;

    static readonly Dictionary<char, char[]> Options = new()
    {
        ['a'] = ['a', 'á'], ['e'] = ['e', 'é'], ['i'] = ['i', 'í'], ['o'] = ['o', 'ó'], ['u'] = ['u', 'ú', 'ü'], ['n'] = ['n', 'ñ'],
    };

    public static IReadOnlyList<string> Of(string text)
    {
        List<string> variants = [""];
        foreach (char c in text)
        {
            char[] alternatives = Options.TryGetValue(char.ToLowerInvariant(c), out var o) ? o : [c];
            List<string> next = new(variants.Count * alternatives.Length);
            foreach (var prefix in variants)
                foreach (char a in alternatives)
                    next.Add(prefix + (alternatives.Length == 1 ? c : a));
            if (next.Count > MaxVariants) return [text];
            variants = next;
        }
        return variants;
    }

    /// <summary>Condiciones "<campo> ilike" unidas con OR, en notación polaca de los dominios de Odoo.</summary>
    public static object[] NameDomain(string text, string field = "name")
    {
        var variants = Of(text);
        List<object> domain = [.. Enumerable.Repeat<object>("|", variants.Count - 1)];
        domain.AddRange(variants.Select(v => (object)new object[] { field, "ilike", v }));
        return [.. domain];
    }
}
