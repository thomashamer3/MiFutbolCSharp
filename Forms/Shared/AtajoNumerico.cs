namespace MiFutbolC.Forms.Shared;

/// <summary>
/// Menú numerado de varias cifras como el de MiFutbolC/MiFutbolR: se teclean los
/// dígitos de la opción. Si ningún código más largo empieza igual, abre al
/// instante; si no (1 → 10, 16, 18), espera más dígitos, Enter o el tiempo límite.
/// </summary>
public sealed class AtajoNumerico
{
    public enum Accion
    { Esperar, Abrir, Invalido }

    private readonly HashSet<string> _codigos;

    private string _buffer = "";

    public AtajoNumerico(IEnumerable<int> codigos)
        => _codigos = codigos.Select(c => c.ToString()).ToHashSet();

    public string Buffer => _buffer;

    /// <summary>Agrega un dígito. Con <see cref="Accion.Abrir"/>, <paramref name="codigo"/> es la opción.</summary>
    public Accion Teclear(int digito, out int codigo)
    {
        codigo = 0;
        string candidato = _buffer + digito;
        if (!_codigos.Any(c => c.StartsWith(candidato, StringComparison.Ordinal)))
        {
            // Un dígito que no continúa nada empieza un código nuevo (p. ej. "1" y luego "7").
            _buffer = "";
            candidato = digito.ToString();
            if (!_codigos.Any(c => c.StartsWith(candidato, StringComparison.Ordinal)))
            {
                return Accion.Invalido;
            }
        }

        _buffer = candidato;
        bool hayMasLargos = _codigos.Any(c => c.Length > candidato.Length && c.StartsWith(candidato, StringComparison.Ordinal));
        return hayMasLargos ? Accion.Esperar : Confirmar(out codigo);
    }

    /// <summary>Enter o tiempo límite: abre lo tecleado si es un código completo.</summary>
    public Accion Confirmar(out int codigo)
    {
        codigo = 0;
        string buffer = _buffer;
        _buffer = "";
        if (_codigos.Contains(buffer))
        {
            codigo = int.Parse(buffer);
            return Accion.Abrir;
        }

        return buffer.Length == 0 ? Accion.Esperar : Accion.Invalido;
    }

    public void Cancelar() => _buffer = "";
}