using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Rules;
using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Services;

public sealed record PartidoPrerrequisitos(int CanchasActivas, int CamisetasActivas)
{
    public bool PuedeCrear => CanchasActivas > 0 && CamisetasActivas > 0;
}

public sealed class PartidoService
{
    private readonly PartidoRepository _repo;

    private readonly CanchaRepository _canchas;

    private readonly CamisetaRepository _camisetas;

    private readonly BotinRepository _botines;

    public PartidoService(
        PartidoRepository repo,
        CanchaRepository canchas,
        CamisetaRepository camisetas,
        BotinRepository botines)
    {
        _repo = repo;
        _canchas = canchas;
        _camisetas = camisetas;
        _botines = botines;
    }

    public Task<List<PartidoListItem>> ObtenerListaAsync(PartidoFiltro filtro, CancellationToken ct = default)
        => _repo.GetListAsync(filtro, ct);

    public Task<List<PartidoListItem>> ObtenerTodosAsync(CancellationToken ct = default)
        => _repo.GetListAsync(new PartidoFiltro(), ct);

    public Task<Partido?> ObtenerAsync(long id, CancellationToken ct = default)
        => _repo.GetByIdAsync(id, ct);

    public async Task<PartidoPrerrequisitos> VerificarPrerrequisitosAsync(CancellationToken ct = default)
    {
        int canchas = await _canchas.CountActivasAsync(ct);
        int camisetas = await _camisetas.CountActivasAsync(ct);
        return new PartidoPrerrequisitos(canchas, camisetas);
    }

    public async Task<long> GuardarAsync(Partido p, bool esNuevo, CancellationToken ct = default)
    {
        Normalizar(p);
        await ValidarAsync(p, ct);

        p.Dia = PartidoRules.CalcularFranja(p.FechaHora);
        p.DiferenciaGol = p.TipoPartido == TipoPartido.Entrenamiento
            ? 0
            : PartidoRules.CalcularDiferenciaGol(
                p.Resultado,
                PartidoRules.DiferenciaAbsoluta(p.GolesEquipo, p.GolesRival));

        if (esNuevo)
        {
            return await _repo.InsertAsync(p, ct);
        }

        await _repo.UpdateAsync(p, ct);
        return p.Id;
    }

    private static void Normalizar(Partido p)
    {
        p.GolesDetalle = p.GolesDetalle.Trim();
        p.AsistenciasDetalle = p.AsistenciasDetalle.Trim();
        p.ComentarioPersonal = p.ComentarioPersonal.Trim();
        p.RivalNombre = p.RivalNombre.Trim();
        p.TipoRival = p.TipoRival.Trim();
        p.FormatoPartido = p.FormatoPartido.Trim();
        p.PosicionJugada = p.PosicionJugada.Trim();
        p.Tags = p.Tags.Trim();
        p.EventosClave = p.EventosClave.Trim();

        if (p.TipoPartido == TipoPartido.Entrenamiento)
        {
            p.Resultado = ResultadoPartido.NoDefinido;
            p.RivalNombre = "";
            p.TipoRival = "";
            p.GolesEquipo = -1;
            p.GolesRival = -1;
            p.DiferenciaGol = 0;
        }

        p.LoMejor = PartidoRules.TextoOConValorPorDefecto(p.LoMejor, "(sin registro)");
        p.QueMejorar = PartidoRules.TextoOConValorPorDefecto(p.QueMejorar, "(sin registro)");
        p.EventosClave = PartidoRules.TextoOConValorPorDefecto(p.EventosClave, "(sin eventos)");
    }

    private async Task ValidarAsync(Partido p, CancellationToken ct)
    {
        if (p.FechaHora == default)
        {
            throw new ValidationException("La fecha y hora son obligatorias.");
        }

        if (!Enum.IsDefined(p.TipoPartido))
        {
            throw new ValidationException("El tipo de partido no es válido.");
        }

        if (p.Goles < 0 || p.Asistencias < 0 || p.GolesEnContra < 0)
        {
            throw new ValidationException("Los goles, asistencias y goles en contra deben ser mayores o iguales a 0.");
        }

        if (p.Precio < 0)
        {
            throw new ValidationException("El precio debe ser mayor o igual a 0.");
        }

        if (p.Clima is < Clima.Despejado or > Clima.CanchaInundada)
        {
            throw new ValidationException("Seleccione un clima válido.");
        }

        if (p.EstadoCancha is < EstadoCancha.Excelente or > EstadoCancha.Pesima)
        {
            throw new ValidationException("Seleccione el estado de la cancha.");
        }

        if (!Enum.IsDefined(p.Tarjeta) || !Enum.IsDefined(p.DolorFisico) || !Enum.IsDefined(p.AtajasteTodo))
        {
            throw new ValidationException("Uno de los catálogos seleccionados no es válido.");
        }

        if (p.ArbitrajeScore is < Arbitraje.NoDefinido or > Arbitraje.Excelente)
        {
            throw new ValidationException("El arbitraje debe estar entre 0 y 5.");
        }

        ValidarRango(p.RendimientoGeneral, 1, 10, "El rendimiento general");
        ValidarRango(p.Cansancio, 1, 10, "El cansancio");
        ValidarRango(p.EstadoAnimo, 1, 10, "El estado de ánimo");
        ValidarRango(p.RatingTecnico, 1, 10, "El rating técnico");
        ValidarRango(p.RatingFisico, 1, 10, "El rating físico");
        ValidarRango(p.RatingMental, 1, 10, "El rating mental");
        ValidarRango(p.Intensidad, 1, 10, "La intensidad");
        ValidarRango(p.MinutosJugados, 0, 180, "Los minutos jugados");

        if (string.IsNullOrWhiteSpace(p.FormatoPartido))
        {
            throw new ValidationException("El formato del partido es obligatorio.");
        }

        // El mayor entre el formulario y los buffers de MiFutbolC (char[512], [256], [64]): así un partido
        // traído de C se puede volver a guardar. El MaxLength de la pantalla no cubre otros caminos.
        ValidarLargo(p.GolesDetalle, 511, "El detalle de los goles no puede");
        ValidarLargo(p.AsistenciasDetalle, 511, "El detalle de las asistencias no puede");
        ValidarLargo(p.ComentarioPersonal, 511, "El comentario no puede");
        ValidarLargo(p.RivalNombre, 100, "El rival no puede");
        ValidarLargo(p.TipoRival, 50, "El tipo de rival no puede");
        ValidarLargo(p.PosicionJugada, 63, "La posición jugada no puede");
        ValidarLargo(p.LoMejor, 511, "Lo mejor no puede");
        ValidarLargo(p.QueMejorar, 511, "Qué mejorar no puede");
        ValidarLargo(p.Tags, 255, "Las etiquetas no pueden");
        ValidarLargo(p.EventosClave, 1000, "Los eventos clave no pueden");

        if (string.IsNullOrWhiteSpace(p.PosicionJugada))
        {
            throw new ValidationException("La posición jugada es obligatoria.");
        }

        if (p.TipoPartido != TipoPartido.Entrenamiento && p.Resultado == ResultadoPartido.NoDefinido)
        {
            throw new ValidationException("Seleccione el resultado del partido.");
        }

        if (p.TipoPartido == TipoPartido.Torneo)
        {
            if (string.IsNullOrWhiteSpace(p.RivalNombre))
            {
                throw new ValidationException("El rival es obligatorio en un partido de torneo.");
            }

            if (p.GolesEquipo < 0 || p.GolesRival < 0)
            {
                throw new ValidationException("Indique el marcador global del torneo (goles del equipo y del rival).");
            }
        }
        else if (p.TipoPartido == TipoPartido.Amistoso)
        {
            if ((p.GolesEquipo < 0) != (p.GolesRival < 0))
            {
                throw new ValidationException("Indique ambos marcadores o deje ambos vacíos.");
            }
        }

        Cancha? cancha = await _canchas.GetByIdAsync(p.CanchaId, ct);
        if (cancha is null)
        {
            throw new ValidationException("La cancha seleccionada no existe.");
        }

        if (!cancha.Activa)
        {
            throw new ValidationException("La cancha seleccionada está inactiva.");
        }

        Camiseta? camiseta = await _camisetas.GetByIdAsync(p.CamisetaId, ct);
        if (camiseta is null)
        {
            throw new ValidationException("La camiseta seleccionada no existe.");
        }

        if (!camiseta.Activa)
        {
            throw new ValidationException("La camiseta seleccionada está inactiva.");
        }

        if (p.BotinId.HasValue)
        {
            Botin? botin = await _botines.GetByIdAsync(p.BotinId.Value, ct);
            if (botin is null)
            {
                throw new ValidationException("El botín seleccionado no existe.");
            }
        }
    }

    private static void ValidarLargo(string valor, int maximo, string sujeto)
    {
        if (valor.Length > maximo)
        {
            throw new ValidationException($"{sujeto} superar los {maximo} caracteres.");
        }
    }

    private static void ValidarRango(int valor, int min, int max, string campo)
    {
        if (valor < min || valor > max)
        {
            throw new ValidationException($"{campo} debe estar entre {min} y {max}.");
        }
    }

    public Task EliminarAsync(long id, CancellationToken ct = default)
        => _repo.DeleteAsync(id, ct);

    public Task<int> ContarTodosAsync(CancellationToken ct = default)
        => _repo.CountAllAsync(ct);

    public Task<int> ContarDelMesAsync(DateTime fecha, CancellationToken ct = default)
        => _repo.CountDelMesAsync(fecha, ct);
}