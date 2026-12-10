using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Bienestar;

namespace MiFutbolC.Services;

public sealed class BienestarService
{
    private readonly BienestarRepository _repo;

    private readonly EstadisticasService _estadisticas;

    public BienestarService(BienestarRepository repo, EstadisticasService estadisticas)
    {
        _repo = repo;
        _estadisticas = estadisticas;
    }

    public async Task<DatosBienestar> ObtenerDatosAsync(CancellationToken ct = default)
    {
        var registros = new Dictionary<SeccionBienestar, List<RegistroBienestar>>();
        foreach (SeccionBienestar s in SeccionesBienestar.Todas)
        {
            registros[s] = await _repo.GetAllAsync(s, ct);
        }
        return new DatosBienestar(registros, await _estadisticas.ObtenerPartidosAsync(ct));
    }

    public async Task<long> GuardarAsync(SeccionBienestar s, RegistroBienestar r, bool esNuevo, CancellationToken ct = default)
    {
        foreach (CampoBienestar c in s.Campos)
        {
            r.Valores[c.Clave] = Validar(c, r.Valores.GetValueOrDefault(c.Clave));
        }

        if (s == SeccionesBienestar.Objetivos && r.Fecha("fecha_fin") < r.Fecha("fecha_inicio"))
        {
            throw new ValidationException("La fecha de fin no puede ser anterior a la de inicio.");
        }

        if (s.FechaUnica && await _repo.ExisteFechaAsync(s, r.Fecha(s.CampoFecha), esNuevo ? 0 : r.Id, ct))
        {
            throw new ValidationException($"Ya existe un {s.Singular} para esa fecha: edite el registro existente.");
        }

        if (esNuevo)
        {
            return await _repo.InsertAsync(s, r, ct);
        }

        if (!await _repo.UpdateAsync(s, r, ct))
        {
            throw new ValidationException("El registro ya no existe.");
        }

        return r.Id;
    }

    public Task EliminarAsync(SeccionBienestar s, long id, CancellationToken ct = default) => _repo.DeleteAsync(s, id, ct);

    private static object? Validar(CampoBienestar c, object? valor)
    {
        switch (c.Tipo)
        {
            case TipoCampoBienestar.Fecha:
                return valor is DateTime { Year: >= 1900 and <= 2100 } f
                    ? f.Date
                    : throw new ValidationException($"{c.Etiqueta}: la fecha no es válida.");

            case TipoCampoBienestar.Entero:
                return valor is int n && n >= c.Min && n <= c.Max
                    ? n
                    : throw new ValidationException($"{c.Etiqueta}: debe estar entre {c.Min} y {c.Max}.");

            case TipoCampoBienestar.Decimal:
                return valor is null || valor is double x && x >= c.Min && x <= c.Max
                    ? valor
                    : throw new ValidationException($"{c.Etiqueta}: debe estar entre {c.Min} y {c.Max}.");

            case TipoCampoBienestar.Booleano:
                return valor is true;

            case TipoCampoBienestar.Opcion:
                return valor is string o && c.Opciones!.Contains(o)
                    ? o
                    : throw new ValidationException($"{c.Etiqueta}: elija una opción válida.");

            default:
                string texto = (valor as string ?? "").Trim();
                if (c.Obligatorio && texto.Length == 0)
                {
                    throw new ValidationException($"{c.Etiqueta}: es obligatorio.");
                }
                return texto.Length <= c.Max
                    ? texto
                    : throw new ValidationException($"{c.Etiqueta}: no puede superar los {c.Max} caracteres.");
        }
    }
}