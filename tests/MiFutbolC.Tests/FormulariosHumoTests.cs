using MiFutbolC.Domain.Bienestar;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Services;

namespace MiFutbolC.Tests;

/// <summary>
/// Prueba de humo: cada ventana del menú abre, carga sus datos y se cierra sin errores, en una
/// paleta clara y una oscura. Atrapa fallos que solo aparecen al cargar (p. ej. una columna mal buscada).
/// </summary>
[Trait("Categoria", "UI")]
[Collection(ColeccionUi.Nombre)]
public sealed class FormulariosHumoTests : DatabaseTestBase
{
    private static readonly (string Nombre, Func<AppServices, Form> Crear)[] Formularios =
    [
        ("Panel", s => new MiFutbolC.Forms.MainForm(s)),
        ("Calendario", s => new MiFutbolC.Forms.Calendario.CalendarioForm(s)),
        ("Camisetas", s => new MiFutbolC.Forms.Camisetas.CamisetaListForm(s)),
        ("Canchas", s => new MiFutbolC.Forms.Canchas.CanchaListForm(s)),
        ("Botines", s => new MiFutbolC.Forms.Botines.BotinListForm(s)),
        ("Equipos", s => new MiFutbolC.Forms.Equipos.EquiposForm(s)),
        ("Partidos", s => new MiFutbolC.Forms.Partidos.PartidoListForm(s)),
        ("Lesiones", s => new MiFutbolC.Forms.Lesiones.LesionListForm(s)),
        ("Estadísticas: resumen", s => new MiFutbolC.Forms.Estadisticas.EstadisticasForm(s, 0)),
        ("Estadísticas: por mes", s => new MiFutbolC.Forms.Estadisticas.EstadisticasForm(s, 1)),
        ("Estadísticas: grupos", s => new MiFutbolC.Forms.Estadisticas.EstadisticasForm(s, 2)),
        ("Estadísticas: análisis", s => new MiFutbolC.Forms.Estadisticas.EstadisticasForm(s, 3)),
        ("Estadísticas: lesiones", s => new MiFutbolC.Forms.Estadisticas.EstadisticasForm(s, 4)),
        ("Estadísticas: comparar", s => new MiFutbolC.Forms.Estadisticas.EstadisticasForm(s, 5)),
        ("Logros", s => new MiFutbolC.Forms.Logros.LogrosForm(s)),
        ("Finanzas", s => new MiFutbolC.Forms.Finanzas.FinanzasForm(s)),
        ("Torneos", s => new MiFutbolC.Forms.Torneos.TorneosForm(s)),
        ("Temporadas", s => new MiFutbolC.Forms.Temporadas.TemporadasForm(s)),
        ("Bienestar", s => new MiFutbolC.Forms.Bienestar.BienestarForm(s)),
        ("Carrera", s => new MiFutbolC.Forms.Carrera.CarreraForm(s)),
        ("Recordatorios", s => new MiFutbolC.Forms.Recordatorios.RecordatoriosForm(s)),
        ("Colecciones", s => new MiFutbolC.Forms.Colecciones.ColeccionesForm(s)),
        ("Récords", s => new MiFutbolC.Forms.Records.RecordsForm(s)),
        ("Tiendas", s => new MiFutbolC.Forms.Tiendas.TiendasForm(s)),
        ("Multimedia", s => new MiFutbolC.Forms.Media.MediaForm(s)),
        ("Química", s => new MiFutbolC.Forms.Quimica.QuimicaForm(s)),
        ("Resumen compartible", s => new MiFutbolC.Forms.Resumen.ResumenCompartibleForm(s)),
        ("Ranking de amigos", s => new MiFutbolC.Forms.Amigos.AmigosForm(s)),
        ("Ajustes", s => new MiFutbolC.Forms.Ajustes.AjustesForm(s)),
        ("Copias de seguridad", s => new MiFutbolC.Forms.Backups.BackupForm(s)),
        ("Sincronización", s => new MiFutbolC.Forms.Sync.SyncForm(s))
    ];

    private async Task SembrarAsync()
    {
        long camiseta = await CrearCamisetaAsync("Azul");
        long cancha = await CrearCanchaAsync();
        await CrearBotinAsync();
        long partido = await CrearPartidoAsync(cancha, camiseta);
        await CrearPartidoAsync(cancha, camiseta, ajustar: p => p.FechaHora = p.FechaHora.AddMonths(-2));
        // Segunda camiseta y cancha: el comparador A/B solo compara con dos opciones distintas.
        await CrearPartidoAsync(await CrearCanchaAsync(), await CrearCamisetaAsync("Roja"));
        await CrearLesionAsync(camiseta, partido);
        await Services.Quimica.GuardarAsync(new EstadisticaQuimica { PartidoId = partido, Jugador = "Juan", Rating = 7 });
        long tienda = await Services.Tiendas.GuardarAsync(new Tienda { Nombre = "Centro", Rating = 8 });
        await Services.Colecciones.GuardarEquipamientoAsync(new Equipamiento { Marca = "Nike", Precio = 100_00, TiendaId = tienda, Rating = 8 });
        await Services.Media.GuardarAsync(new Media { Titulo = "Video", Entidad = EntidadMedia.Partido, EntidadId = partido });
    }

    [Fact]
    public async Task CadaVentana_AbreYCargaSinErrores_EnTemaClaroYOscuro()
    {
        await SembrarAsync();
        var errores = new List<string>();
        EnHiloUi(errores, () =>
        {
            int clara = Tema.Opciones.ToList().FindIndex(p => !p.Oscura);
            int oscura = Tema.Opciones.ToList().FindIndex(p => p.Oscura);
            foreach (int tema in new[] { clara, oscura })
            {
                Tema.Iniciar(tema);
                foreach (var (nombre, crear) in Formularios)
                {
                    int antes = errores.Count;
                    try
                    {
                        using Form form = crear(Services);
                        form.ShowInTaskbar = false;
                        form.Show();
                        // Las ventanas cargan en Shown con tareas en segundo plano: se bombea hasta que terminen.
                        var fin = DateTime.UtcNow.AddMilliseconds(700);
                        while (DateTime.UtcNow < fin)
                        {
                            Application.DoEvents();
                            Thread.Sleep(10);
                        }
                        form.Close();
                    }
                    catch (Exception ex)
                    {
                        errores.Add(ex.Message);
                    }

                    for (int i = antes; i < errores.Count; i++)
                    {
                        errores[i] = $"{nombre} ({Tema.Actual.Nombre}): {errores[i]}";
                    }
                }
            }
        });

        Assert.Empty(errores);
    }

    /// <summary>
    /// Corre <paramref name="cuerpo"/> en un hilo STA (WinForms) y junta en <paramref name="avisos"/> cada
    /// aviso de error mostrado y cada excepción no controlada, en vez de abrir un MessageBox.
    /// </summary>
    private static void EnHiloUi(List<string> avisos, Action cuerpo)
    {
        var anterior = UiHelper.MostrarAviso;
        int temaAnterior = Tema.Indice;
        var hilo = new Thread(() =>
        {
            Application.ThreadException += (_, e) => avisos.Add($"excepción no controlada: {e.Exception.Message}");
            UiHelper.MostrarAviso = (_, mensaje) => avisos.Add(mensaje);
            cuerpo();
        })
        { IsBackground = true };
        hilo.SetApartmentState(ApartmentState.STA);

        try
        {
            hilo.Start();
            Assert.True(hilo.Join(TimeSpan.FromMinutes(6)), "Alguna ventana quedó bloqueada (¿un diálogo modal?).");
        }
        finally
        {
            UiHelper.MostrarAviso = anterior;
            Tema.Iniciar(temaAnterior);
        }
    }

    private static void Bombear(int milisegundos, Func<bool>? hasta = null)
    {
        var fin = DateTime.UtcNow.AddMilliseconds(milisegundos);
        while (DateTime.UtcNow < fin && hasta?.Invoke() != true)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    /// <summary>Abre el formulario, pulsa Guardar (AcceptButton) y devuelve si cerró con OK y el aviso de validación visible.</summary>
    private static (bool Guardo, string? Validacion) PulsarGuardar(Form form, Action<Form>? editar = null)
    {
        form.ShowInTaskbar = false;
        form.Show();
        Bombear(400);
        editar?.Invoke(form);
        // Equipo, Temporada y Torneo no declaran AcceptButton: se busca el botón por su texto.
        var guardar = form.AcceptButton as Button
            ?? Controles(form).OfType<Button>().FirstOrDefault(b => b.Text == "Guardar");
        Assert.NotNull(guardar);
        guardar.PerformClick();
        Bombear(3000, () => form.DialogResult == DialogResult.OK);
        bool guardo = form.DialogResult == DialogResult.OK;
        string? validacion = Controles(form).OfType<Label>()
            .FirstOrDefault(l => l.Visible && l.Text.StartsWith('⚠'))?.Text;
        form.Close();
        return (guardo, validacion);
    }

    private static readonly string TextoLargo = new('x', 1001);

    private static int LlenarTextos(Form form)
    {
        int llenados = 0;
        // El TextBox interno de un NumericUpDown no cuenta: el control descarta lo que no es número.
        foreach (TextBox texto in Controles(form).OfType<TextBox>().Where(t => t.Visible && t.Enabled && !t.ReadOnly && t.Parent is not UpDownBase))
        {
            texto.Text = TextoLargo;
            llenados++;
        }

        return llenados;
    }

    private static IEnumerable<Control> Controles(Control raiz)
        => raiz.Controls.Cast<Control>().SelectMany(c => Controles(c).Prepend(c));

    private sealed record Datos(
        long Camiseta, long CamisetaCompleta, long Cancha, long CanchaCompleta, long Usuario, long Botin, long Partido, long Lesion, long Amigo, long Equipo,
        long Movimiento, long Recordatorio, long Temporada, long Torneo);

    private async Task<Datos> SembrarEdicionAsync()
    {
        long camiseta = await CrearCamisetaAsync("Azul");
        long cancha = await CrearCanchaAsync();
        long partido = await CrearPartidoAsync(cancha, camiseta);
        long equipoA = await Services.Equipos.GuardarAsync(new Equipo { Nombre = "Los Pibes" }, esNuevo: true);
        long equipoB = await Services.Equipos.GuardarAsync(new Equipo { Nombre = "Rivales" }, esNuevo: true);
        await Services.Quimica.GuardarAsync(new EstadisticaQuimica { PartidoId = partido, Jugador = "Juan", Rating = 7 });
        long tienda = await Services.Tiendas.GuardarAsync(new Tienda { Nombre = "Centro", Rating = 8 });
        await Services.Colecciones.GuardarEquipamientoAsync(new Equipamiento { Marca = "Nike", Precio = 100_00, TiendaId = tienda, Rating = 8 });
        long item = await Services.Colecciones.GuardarItemAsync(new InventarioItem { Nombre = "Pelota", Valor = 50_00, CamisetaId = camiseta });
        await Services.Colecciones.GuardarColeccionAsync(new Coleccion { Nombre = "Retro" }, [item]);
        await Services.Media.GuardarAsync(new Media { Titulo = "Video", Entidad = EntidadMedia.Partido, EntidadId = partido });
        await Services.Carrera.GuardarHitoAsync(new HitoCarrera { PartidoId = partido, Tipo = "Debut" });
        // El modo avanzado exige los datos completos: una camiseta simple no se puede guardar ahí sin completarla.
        long completa = await Services.Camisetas.GuardarAsync(new Camiseta
        {
            Nombre = "Titular",
            ColorPrincipal = "Azul",
            ColorSecundario = "Blanco",
            Marca = "Adidas",
            Modelo = "Tiro",
            Temporada = "2026",
            Proveedor = "Tienda",
            FechaCompra = new DateOnly(2026, 1, 10)
        }, esNueva: true, modoAvanzado: true);
        long canchaCompleta = await Services.Canchas.GuardarAsync(new Cancha
        {
            Nombre = "Club Sur",
            Direccion = "Calle 2",
            Localidad = "Centro",
            Telefono = "4444-1234",
            CantidadCanchas = 2,
            TipoCancha = CanchaCatalogs.CodificarTipo([CanchaCatalogs.TiposDisponibles[0]]),
            Superficie = CanchaCatalogs.CodificarSuperficie([CanchaCatalogs.SuperficiesDisponibles[0]])
        }, esNueva: true, modoCompleto: true);
        long usuario = await Services.Usuarios.GuardarAsync(new Usuario { NombreUsuario = "ana", Activo = true },
            passwordNueva: null, esNuevo: true, quitarPassword: true);
        await Services.Bienestar.GuardarAsync(SeccionesBienestar.Habitos,
            new RegistroBienestar { Valores = { ["fecha"] = DateTime.Today, ["hidratacion"] = 5, ["nervios"] = 5, ["confianza"] = 5, ["motivacion"] = 5 } }, esNuevo: true);
        return new Datos(
            camiseta, completa, cancha, canchaCompleta, usuario, await CrearBotinAsync(), partido, await CrearLesionAsync(camiseta, partido),
            await Services.Amigos.GuardarAsync(new Amigo { Nombre = "Ana", Partidos = 2, Goles = 1 }, esNuevo: true),
            equipoA,
            await Services.Finanzas.GuardarAsync(new MovimientoFinanciero { Fecha = new DateTime(2026, 1, 5), Tipo = TipoMovimiento.Gasto, Monto = 100_00, Descripcion = "Cancha" }, esNuevo: true),
            await Services.Recordatorios.GuardarAsync(new Recordatorio { Titulo = "Pagar", Fecha = DateTime.Today.AddDays(3) }, esNuevo: true),
            await Services.Temporadas.GuardarAsync(new Temporada { Nombre = "2026" }, esNueva: true),
            await Services.Torneos.GuardarAsync(new Torneo { Nombre = "Copa" }, [equipoA, equipoB], true));
    }

    /// <summary>Cada formulario de edición: (nombre, vacío, con un registro guardado).</summary>
    private IEnumerable<(string Nombre, Func<Form>? Vacio, Func<Form> Existente)> FormulariosEdicion(Datos d)
    {
        AppServices s = Services;
        var colecciones = s.Colecciones.ObtenerDatosAsync().GetAwaiter().GetResult();
        var tiendas = s.Tiendas.ObtenerTodasAsync().GetAwaiter().GetResult();
        var camisetas = s.Camisetas.ObtenerTodasAsync().GetAwaiter().GetResult();
        var partidos = s.Estadisticas.ObtenerPartidosAsync().GetAwaiter().GetResult();
        var carrera = s.Carrera.ObtenerDatosAsync().GetAwaiter().GetResult();
        var quimica = s.Quimica.ObtenerTodasAsync().GetAwaiter().GetResult();
        var medias = s.Media.ObtenerTodasAsync().GetAwaiter().GetResult();
        var habito = s.Bienestar.ObtenerDatosAsync().GetAwaiter().GetResult().Registros[SeccionesBienestar.Habitos][0];
        s.Torneos.GenerarFixtureAsync(d.Torneo).GetAwaiter().GetResult();
        var encuentro = s.Torneos.ObtenerFichaAsync(d.Torneo).GetAwaiter().GetResult()!.Encuentros[0];
        var jugador = new Jugador { Nombre = "Juan", Numero = 9 };
        var entidades = Enum.GetValues<EntidadMedia>().ToDictionary(e => e, _ => new List<OpcionEntidad> { new(d.Partido, "Partido") });

        return
        [
            ("Camiseta", () => new MiFutbolC.Forms.Camisetas.CamisetaEditForm(s, null, false), () => new MiFutbolC.Forms.Camisetas.CamisetaEditForm(s, d.Camiseta, false)),
            ("Camiseta avanzada", () => new MiFutbolC.Forms.Camisetas.CamisetaEditForm(s, null, true), () => new MiFutbolC.Forms.Camisetas.CamisetaEditForm(s, d.CamisetaCompleta, true)),
            ("Cancha", () => new MiFutbolC.Forms.Canchas.CanchaEditForm(s, null, false), () => new MiFutbolC.Forms.Canchas.CanchaEditForm(s, d.Cancha, false)),
            ("Cancha completa", () => new MiFutbolC.Forms.Canchas.CanchaEditForm(s, null, true), () => new MiFutbolC.Forms.Canchas.CanchaEditForm(s, d.CanchaCompleta, true)),
            ("Usuario", () => new MiFutbolC.Forms.Usuarios.UsuarioEditForm(s, null), () => new MiFutbolC.Forms.Usuarios.UsuarioEditForm(s, d.Usuario)),
            // Un hábito nuevo ya es válido (fecha de hoy y escalas al medio): el vacío se prueba con un objetivo, que exige nombre.
            ("Bienestar", () => new MiFutbolC.Forms.Bienestar.RegistroBienestarEditForm(s, SeccionesBienestar.Objetivos, null), () => new MiFutbolC.Forms.Bienestar.RegistroBienestarEditForm(s, SeccionesBienestar.Habitos, habito)),
            // El resultado siempre edita un cruce del fixture: no tiene versión vacía.
            ("Resultado de torneo", null, () => new MiFutbolC.Forms.Torneos.ResultadoEditForm(s, encuentro)),
            ("Jugador", () => new MiFutbolC.Forms.Equipos.JugadorEditForm(null, []), () => new MiFutbolC.Forms.Equipos.JugadorEditForm(jugador, [])),
            ("Botín", () => new MiFutbolC.Forms.Botines.BotinEditForm(s, null), () => new MiFutbolC.Forms.Botines.BotinEditForm(s, d.Botin)),
            ("Partido", () => new MiFutbolC.Forms.Partidos.PartidoEditForm(s, null), () => new MiFutbolC.Forms.Partidos.PartidoEditForm(s, d.Partido)),
            ("Lesión", () => new MiFutbolC.Forms.Lesiones.LesionEditForm(s, null), () => new MiFutbolC.Forms.Lesiones.LesionEditForm(s, d.Lesion)),
            ("Amigo", () => new MiFutbolC.Forms.Amigos.AmigoEditForm(s, null), () => new MiFutbolC.Forms.Amigos.AmigoEditForm(s, d.Amigo)),
            ("Equipo", () => new MiFutbolC.Forms.Equipos.EquipoEditForm(s, null), () => new MiFutbolC.Forms.Equipos.EquipoEditForm(s, d.Equipo)),
            ("Movimiento", () => new MiFutbolC.Forms.Finanzas.MovimientoEditForm(s, null), () => new MiFutbolC.Forms.Finanzas.MovimientoEditForm(s, d.Movimiento)),
            ("Recordatorio", () => new MiFutbolC.Forms.Recordatorios.RecordatorioEditForm(s, null), () => new MiFutbolC.Forms.Recordatorios.RecordatorioEditForm(s, d.Recordatorio)),
            ("Temporada", () => new MiFutbolC.Forms.Temporadas.TemporadaEditForm(s, null), () => new MiFutbolC.Forms.Temporadas.TemporadaEditForm(s, d.Temporada)),
            ("Torneo", () => new MiFutbolC.Forms.Torneos.TorneoEditForm(s, null), () => new MiFutbolC.Forms.Torneos.TorneoEditForm(s, d.Torneo)),
            ("Química", () => new MiFutbolC.Forms.Quimica.QuimicaEditForm(s, partidos, null), () => new MiFutbolC.Forms.Quimica.QuimicaEditForm(s, partidos, quimica[0])),
            ("Hito", () => new MiFutbolC.Forms.Carrera.HitoEditForm(s, carrera.Partidos, null), () => new MiFutbolC.Forms.Carrera.HitoEditForm(s, carrera.Partidos, carrera.Hitos[0])),
            ("Tienda", () => new MiFutbolC.Forms.Tiendas.TiendaEditForm(s, null), () => new MiFutbolC.Forms.Tiendas.TiendaEditForm(s, tiendas[0])),
            ("Equipamiento", () => new MiFutbolC.Forms.Colecciones.EquipamientoEditForm(s, tiendas, null), () => new MiFutbolC.Forms.Colecciones.EquipamientoEditForm(s, tiendas, colecciones.Equipamiento[0])),
            ("Ítem de inventario", () => new MiFutbolC.Forms.Colecciones.InventarioItemEditForm(s, camisetas, null), () => new MiFutbolC.Forms.Colecciones.InventarioItemEditForm(s, camisetas, colecciones.Items[0])),
            ("Colección", () => new MiFutbolC.Forms.Colecciones.ColeccionEditForm(s, colecciones.Items, null), () => new MiFutbolC.Forms.Colecciones.ColeccionEditForm(s, colecciones.Items, colecciones.Colecciones[0])),
            ("Multimedia", () => new MiFutbolC.Forms.Media.MediaEditForm(s, entidades, null), () => new MiFutbolC.Forms.Media.MediaEditForm(s, entidades, medias[0]))
        ];
    }

    private static T Campo<T>(Form form, string nombre)
        => (T)form.GetType().GetField(nombre, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(form)!;

    [Fact]
    public async Task Edicion_ValoresConFormatoInvalido_SeRechazanConSuMensaje()
    {
        Datos d = await SembrarEdicionAsync();
        AppServices s = Services;
        var tienda = (await s.Tiendas.ObtenerTodasAsync())[0];
        var media = (await s.Media.ObtenerTodasAsync())[0];
        var entidades = Enum.GetValues<EntidadMedia>().ToDictionary(e => e, _ => new List<OpcionEntidad> { new(d.Partido, "Partido") });
        // (nombre, formulario con un registro válido, cómo volverlo inválido, parte del mensaje esperado)
        (string, Func<Form>, Action<Form>, string)[] casos =
        [
            ("Tienda: web sin http", () => new MiFutbolC.Forms.Tiendas.TiendaEditForm(s, tienda),
                f => Campo<TextBox>(f, "_txtUrl").Text = "example.com", "La dirección web debe empezar con http:// o https://."),
            ("Cancha: teléfono sin dígitos", () => new MiFutbolC.Forms.Canchas.CanchaEditForm(s, d.CanchaCompleta, true),
                f => Campo<TextBox>(f, "_txtTelefono").Text = "sin número", "El teléfono debe contener al menos un dígito."),
            ("Camiseta: compra futura", () => new MiFutbolC.Forms.Camisetas.CamisetaEditForm(s, d.CamisetaCompleta, true),
                f => Campo<DateTimePicker>(f, "_dtpFechaCompra").Value = DateTime.Today.AddDays(10), "La fecha de compra no puede ser futura."),
            ("Temporada: fin antes del inicio", () => new MiFutbolC.Forms.Temporadas.TemporadaEditForm(s, d.Temporada),
                f => Campo<DateTimePicker>(f, "_dtpFin").Value = Campo<DateTimePicker>(f, "_dtpInicio").Value.AddDays(-1),
                "La fecha de fin no puede ser anterior al inicio."),
            ("Usuario: contraseñas distintas", () => new MiFutbolC.Forms.Usuarios.UsuarioEditForm(s, d.Usuario), f =>
            {
                // El usuario sembrado no tiene contraseña: se le pone una, como haría la persona.
                Campo<CheckBox>(f, "_chkSinPassword").Checked = false;
                Campo<CheckBox>(f, "_chkCambiarPassword").Checked = true;
                Campo<TextBox>(f, "_txtPassword").Text = "clave-segura-1";
                Campo<TextBox>(f, "_txtConfirmar").Text = "otra-clave";
            }, "Las contraseñas no coinciden."),
            ("Multimedia: dirección que no es web ni archivo", () => new MiFutbolC.Forms.Media.MediaEditForm(s, entidades, media),
                f => Campo<TextBox>(f, "_txtUrl").Text = "no es una dirección", "")
        ];
        var avisos = new List<string>();
        var problemas = new List<string>();

        EnHiloUi(avisos, () =>
        {
            foreach (var (nombre, crear, invalidar, esperado) in casos)
            {
                int antes = avisos.Count;
                try
                {
                    var (guardo, validacion) = PulsarGuardar(crear(), invalidar);
                    string mensaje = validacion ?? string.Join(" | ", avisos.Skip(antes));
                    if (guardo)
                    {
                        problemas.Add($"{nombre}: se guardó.");
                    }
                    else if (mensaje.Length == 0 || !mensaje.Contains(esperado) || mensaje.Contains("error inesperado"))
                    {
                        problemas.Add($"{nombre}: mensaje «{mensaje}», se esperaba «{esperado}».");
                    }
                }
                catch (Exception ex)
                {
                    problemas.Add($"{nombre}: {ex.GetType().Name}: {ex.Message}");
                }
            }
        });

        Assert.True(problemas.Count == 0, string.Join(Environment.NewLine, problemas));
    }

    [Fact]
    public async Task Edicion_VacioNoGuardaYAvisaQueFalta_ExistenteGuardaSinCambios()
    {
        Datos datos = await SembrarEdicionAsync();
        var formularios = FormulariosEdicion(datos).ToList();
        var avisos = new List<string>();
        var problemas = new List<string>();

        EnHiloUi(avisos, () =>
        {
            foreach (var (nombre, vacio, existente) in formularios)
            {
                int antes = avisos.Count;
                try
                {
                    // Vacío: la validación lo frena y dice qué falta, sin errores inesperados.
                    var (guardo, validacion) = vacio is null ? (false, "—") : PulsarGuardar(vacio());
                    if (guardo)
                    {
                        problemas.Add($"{nombre}: se guardó vacío.");
                    }
                    else if (validacion is null && avisos.Count == antes)
                    {
                        problemas.Add($"{nombre}: vacío no se guardó pero no dijo por qué.");
                    }

                    problemas.AddRange(avisos.Skip(antes).Where(a => a.StartsWith("Se produjo un error inesperado"))
                        .Select(a => $"{nombre} (vacío): {a}"));

                    // Texto desmedido en cada campo: se rechaza con un aviso de validación, no con un error inesperado.
                    antes = avisos.Count;
                    int llenados = 0;
                    (guardo, validacion) = PulsarGuardar(existente(), f => llenados = LlenarTextos(f));
                    // Sin campos de texto libre (p. ej. el resultado de un torneo) no hay nada que rechazar.
                    if (guardo && llenados > 0)
                    {
                        problemas.Add($"{nombre}: guardó textos de {TextoLargo.Length} caracteres.");
                    }
                    else if (!guardo && validacion is null && avisos.Count == antes)
                    {
                        problemas.Add($"{nombre}: rechazó los textos largos sin decir por qué.");
                    }

                    problemas.AddRange(avisos.Skip(antes).Where(a => a.StartsWith("Se produjo un error inesperado"))
                        .Select(a => $"{nombre} (textos largos): {a}"));

                    // Existente: abrir y guardar sin tocar nada debe funcionar.
                    antes = avisos.Count;
                    (guardo, validacion) = PulsarGuardar(existente());
                    if (!guardo)
                    {
                        string motivo = validacion ?? string.Join(" | ", avisos.Skip(antes));
                        problemas.Add($"{nombre}: no guardó un registro existente sin cambios ({motivo}).");
                    }
                }
                catch (Exception ex)
                {
                    problemas.Add($"{nombre}: {ex.GetType().Name}: {ex.Message}");
                }
            }
        });

        Assert.True(problemas.Count == 0, string.Join(Environment.NewLine, problemas));
    }
}

/// <summary>
/// Las pruebas de UI esperan tiempos fijos a que cada ventana cargue: corren solas, sin competir por la CPU
/// con el resto de la suite en paralelo (con carga, una ventana podía cerrarse antes de terminar de cargar).
/// </summary>
[CollectionDefinition(Nombre, DisableParallelization = true)]
public sealed class ColeccionUi
{
    public const string Nombre = "UI";
}