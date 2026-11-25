namespace MiFutbolC.Domain.Enums;

/// <summary>
/// Codificación heredada de MiFutbolC para tipo y superficie de cancha.
/// Tipo: 5/7/8/11/99 simple; 1000 + máscara para combinaciones.
/// Superficie: 0..4 simple; 2000 + máscara para combinaciones.
/// </summary>
public static class CanchaCatalogs
{
    public const int BaseComboTipo = 1000;

    public const int BaseComboSuperficie = 2000;

    private static readonly int[] TiposSimples = [5, 7, 8, 11, 99];

    private static readonly int[] SuperficiesSimples = [1, 2, 3, 4];

    public static IReadOnlyList<int> TiposDisponibles => TiposSimples;

    public static IReadOnlyList<int> SuperficiesDisponibles => SuperficiesSimples;

    public static IReadOnlyList<int> DecodificarTipo(int codigo)
    {
        if (codigo >= BaseComboTipo)
        {
            int mascara = codigo - BaseComboTipo;
            var seleccion = new List<int>();
            for (int i = 0; i < TiposSimples.Length; i++)
            {
                if ((mascara & (1 << i)) != 0)
                {
                    seleccion.Add(TiposSimples[i]);
                }
            }
            return seleccion;
        }

        return TiposSimples.Contains(codigo) ? [codigo] : [];
    }

    public static int CodificarTipo(IEnumerable<int> seleccion)
    {
        var valores = seleccion.Where(TiposSimples.Contains).Distinct().OrderBy(v => v).ToList();
        if (valores.Count == 0)
        {
            return 0;
        }

        if (valores.Count == 1)
        {
            return valores[0];
        }

        int mascara = 0;
        foreach (int valor in valores)
        {
            mascara |= 1 << Array.IndexOf(TiposSimples, valor);
        }
        return BaseComboTipo + mascara;
    }

    public static string DescribirTipo(int codigo)
    {
        var valores = DecodificarTipo(codigo);
        if (valores.Count == 0)
        {
            return codigo == 0 ? "No especificado" : $"Otro ({codigo})";
        }

        return string.Join(" + ", valores.Select(v => ((TipoCancha)v).Descripcion()));
    }

    public static string TipoCorto(int codigo)
    {
        var valores = DecodificarTipo(codigo);
        return valores.Count == 0 ? "-" : string.Join("/", valores);
    }

    public static IReadOnlyList<int> DecodificarSuperficie(int codigo)
    {
        if (codigo >= BaseComboSuperficie)
        {
            int mascara = codigo - BaseComboSuperficie;
            var seleccion = new List<int>();
            for (int i = 0; i < SuperficiesSimples.Length; i++)
            {
                if ((mascara & (1 << i)) != 0)
                {
                    seleccion.Add(SuperficiesSimples[i]);
                }
            }
            return seleccion;
        }

        if (codigo == 0)
        {
            return [];
        }

        return SuperficiesSimples.Contains(codigo) ? [codigo] : [];
    }

    public static int CodificarSuperficie(IEnumerable<int> seleccion)
    {
        var valores = seleccion.Where(SuperficiesSimples.Contains).Distinct().OrderBy(v => v).ToList();
        if (valores.Count == 0)
        {
            return 0;
        }

        if (valores.Count == 1)
        {
            return valores[0];
        }

        int mascara = 0;
        foreach (int valor in valores)
        {
            mascara |= 1 << Array.IndexOf(SuperficiesSimples, valor);
        }
        return BaseComboSuperficie + mascara;
    }

    public static string DescribirSuperficie(int codigo)
    {
        var valores = DecodificarSuperficie(codigo);
        if (valores.Count == 0)
        {
            return "No sé";
        }

        return string.Join(" + ", valores.Select(v => ((Superficie)v).Descripcion()));
    }

    public static string SuperficieCorta(int codigo)
    {
        var valores = DecodificarSuperficie(codigo);
        return valores.Count == 0 ? "No sé" : string.Join("/", valores.Select(v => ((Superficie)v).Descripcion()));
    }
}