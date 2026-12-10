using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Infrastructure;
using System.Globalization;

namespace MiFutbolC.Services;

public sealed record ResumenMedia(
    int Cantidad,
    int Web,
    int Archivos,
    int NoDisponibles,
    int Asociadas,
    IReadOnlyList<(string Nombre, int Cantidad)> PorTipo,
    IReadOnlyList<(string Nombre, int Cantidad)> PorEntidad,
    IReadOnlyList<(string Nombre, int Cantidad)> PorMes);

/// <summary>Referencias multimedia (opción 20 de MiFutbolC).</summary>
public sealed class MediaService
{
    public const string OrigenWeb = "Web";

    public const string OrigenArchivo = "Archivo";

    public const string OrigenNoDisponible = "No disponible";

    private const int MesesHistorial = 12;

    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-ES");

    private readonly MediaRepository _repo;

    public MediaService(MediaRepository repo) => _repo = repo;

    /// <summary>Mira si los archivos siguen en su lugar: llamar fuera del hilo de la interfaz.</summary>
    public async Task<List<Media>> ObtenerTodasAsync(CancellationToken ct = default)
    {
        List<Media> lista = await _repo.GetAllAsync(ct);
        lista.ForEach(m => m.Origen = DescribirOrigen(m.Url));
        return lista;
    }

    public async Task<long> GuardarAsync(Media m, CancellationToken ct = default)
    {
        m.Titulo = m.Titulo.Trim();
        m.Url = m.Url.Trim();
        m.Descripcion = m.Descripcion.Trim();
        if (m.Titulo.Length is 0 or > 200)
        {
            throw new ValidationException("El título debe tener entre 1 y 200 caracteres.");
        }

        if (m.Descripcion.Length > 1000)
        {
            throw new ValidationException("La descripción no puede superar los 1000 caracteres.");
        }

        if (!Enum.IsDefined(m.Tipo) || !Enum.IsDefined(m.Entidad))
        {
            throw new ValidationException("El tipo o la asociación no son válidos.");
        }

        if (m.Entidad == EntidadMedia.Ninguna)
        {
            m.EntidadId = null;
        }
        else if (m.EntidadId is not long entidadId)
        {
            throw new ValidationException("Elija a qué se asocia la referencia.");
        }
        else
        {
            (string tabla, string nombre) = m.Entidad switch
            {
                EntidadMedia.Partido => ("partido", "partido"),
                EntidadMedia.Camiseta => ("camiseta", "camiseta"),
                EntidadMedia.Cancha => ("cancha", "cancha"),
                _ => ("botin", "botín")
            };
            if (!await _repo.ExisteAsync(tabla, entidadId, ct))
            {
                throw new ValidationException($"El {nombre} seleccionado no existe.");
            }
        }

        // Al editar la fecha no se modifica: no se exige a una fila vieja con fecha ilegible.
        if (m.Id == 0 && m.Fecha.Year is < 1900 or > 2100)
        {
            throw new ValidationException("La fecha no es válida.");
        }

        if (m.Id != 0 && !await _repo.ExisteAsync("media", m.Id, ct))
        {
            throw new ValidationException("La referencia ya no existe.");
        }

        if (m.Url.Length > 0)
        {
            // Un archivo que se movió después no debe impedir corregir el título: solo se exige al cambiar la ruta.
            string? anterior = m.Id == 0 ? null : (await _repo.GetAllAsync(ct)).Find(x => x.Id == m.Id)?.Url;
            m.Url = ReferenciaExterna.Validar(m.Url, debeExistir: m.Url != anterior);
        }

        return await _repo.GuardarAsync(m, ct);
    }

    /// <summary>Borra la referencia, nunca el archivo.</summary>
    public Task EliminarAsync(long id, CancellationToken ct = default) => _repo.DeleteAsync(id, ct);

    public static string DescribirOrigen(string url)
    {
        if (url.Length == 0)
        {
            return "";
        }

        try
        {
            ReferenciaExterna.Validar(url);
            return ReferenciaExterna.EsWeb(url) ? OrigenWeb : OrigenArchivo;
        }
        catch (ValidationException)
        {
            return OrigenNoDisponible;
        }
    }

    public static List<Media> Filtrar(IEnumerable<Media> lista, TipoMedia? tipo, EntidadMedia? entidad, string buscar)
        => lista
            .Where(m => (tipo is null || m.Tipo == tipo) && (entidad is null || m.Entidad == entidad))
            .Where(m => $"{m.Titulo}\n{m.Descripcion}\n{m.AsociadoTexto}".Contains(buscar.Trim(), StringComparison.CurrentCultureIgnoreCase))
            .ToList();

    public static ResumenMedia Resumir(IReadOnlyList<Media> lista, DateTime hoy)
    {
        var primerMes = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-(MesesHistorial - 1));
        return new ResumenMedia(
            lista.Count,
            lista.Count(m => m.Origen == OrigenWeb),
            lista.Count(m => m.Origen == OrigenArchivo),
            lista.Count(m => m.Origen == OrigenNoDisponible),
            lista.Count(m => m.Entidad != EntidadMedia.Ninguna),
            EnumHelper.Opciones<TipoMedia>().Select(o => (o.Texto, lista.Count(m => m.Tipo == o.Valor)))
                .Where(x => x.Item2 > 0).ToList(),
            EnumHelper.Opciones<EntidadMedia>().Select(o => (o.Texto, lista.Count(m => m.Entidad == o.Valor)))
                .Where(x => x.Item2 > 0).ToList(),
            Enumerable.Range(0, MesesHistorial).Select(primerMes.AddMonths)
                .Select(mes => (mes.ToString("MMM yy", Cultura).Replace(".", ""),
                    lista.Count(m => m.Fecha.Year == mes.Year && m.Fecha.Month == mes.Month)))
                .ToList());
    }
}