using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.Rules;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Partidos;

public sealed class PartidoEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long? _id;

    private readonly ValidadorForm _validador;

    private bool _cargando;

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly ComboBox _cboCancha = UiHelper.Combo();

    private readonly ComboBox _cboCamiseta = UiHelper.Combo();

    private readonly ComboBox _cboBotin = UiHelper.Combo();

    private readonly DateTimePicker _dtpFecha = new TemaDateTimePicker()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd/MM/yyyy HH:mm",
        ShowUpDown = true,
        Dock = DockStyle.Left,
        Width = 150,
        Font = new Font("Segoe UI", 9f)
    };

    private readonly ComboBox _cboEstadoCancha = UiHelper.Combo();

    private readonly ComboBox _cboFormato = UiHelper.Combo();

    private readonly ComboBox _cboResultado = UiHelper.Combo();

    private readonly NumericUpDown _numGoles = UiHelper.Numero(0, 99);

    private readonly NumericUpDown _numAsistencias = UiHelper.Numero(0, 99);

    private readonly NumericUpDown _numGolesContra = UiHelper.Numero(0, 99);

    private readonly Label _lblDiferencia = new()
    {
        Text = "0",
        AutoSize = true,
        Font = new Font("Segoe UI Semibold", 10f),
        ForeColor = Tema.Acento,
        Anchor = AnchorStyles.Left,
        Tag = RolTema.Acento
    };

    private readonly NumericUpDown _numPrecio = UiHelper.Dinero();

    private readonly ComboBox _cboClima = UiHelper.Combo();

    private readonly ComboBox _cboAtajaste = UiHelper.Combo();

    private readonly TextBox _txtGolesDetalle = UiHelper.Texto(multiline: true, maxLength: 500);

    private readonly TextBox _txtAsistenciasDetalle = UiHelper.Texto(multiline: true, maxLength: 500);

    private readonly NumericUpDown _numRendimiento = UiHelper.Numero(1, 10, 5);

    private readonly NumericUpDown _numCansancio = UiHelper.Numero(1, 10, 5);

    private readonly NumericUpDown _numAnimo = UiHelper.Numero(1, 10, 5);

    private readonly NumericUpDown _numRatingTecnico = UiHelper.Numero(1, 10, 5);

    private readonly NumericUpDown _numRatingFisico = UiHelper.Numero(1, 10, 5);

    private readonly NumericUpDown _numRatingMental = UiHelper.Numero(1, 10, 5);

    private readonly NumericUpDown _numIntensidad = UiHelper.Numero(1, 10, 5);

    private readonly NumericUpDown _numMinutos = UiHelper.Numero(0, 180, 60);

    private readonly ComboBox _cboTarjeta = UiHelper.Combo();

    private readonly ComboBox _cboDolor = UiHelper.Combo();

    private readonly ComboBox _cboArbitraje = UiHelper.Combo();

    private readonly TextBox _txtRival = UiHelper.Texto(maxLength: 100);

    private readonly TextBox _txtTipoRival = UiHelper.Texto(maxLength: 50);

    private readonly NumericUpDown _numGolesEquipo = UiHelper.Numero(-1, 99, -1);

    private readonly NumericUpDown _numGolesRival = UiHelper.Numero(-1, 99, -1);

    private readonly TextBox _txtPosicion = UiHelper.Texto(maxLength: 50);

    private readonly TextBox _txtLoMejor = UiHelper.Texto(multiline: true, maxLength: 500);

    private readonly TextBox _txtQueMejorar = UiHelper.Texto(multiline: true, maxLength: 500);

    private readonly TextBox _txtTags = UiHelper.Texto(maxLength: 200);

    private readonly TextBox _txtEventos = UiHelper.Texto(multiline: true, maxLength: 1000);

    private readonly TextBox _txtComentario = UiHelper.Texto(multiline: true, maxLength: 256);

    private readonly Button _btnGuardar;

    private readonly Label _lblCancha;

    private readonly Label _lblCamiseta;

    private readonly Label _lblFormato;

    private readonly Label _lblFecha;

    private readonly Label _lblRival;

    private readonly Label _lblPosicion;

    public PartidoEditForm(AppServices servicios, long? id)
    {
        _servicios = servicios;
        _id = id;
        _validador = new ValidadorForm(this);

        Text = id.HasValue ? "Editar partido" : "Nuevo partido";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(680, 560);
        ClientSize = new Size(860, 800);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        UiHelper.CargarComboEnum(_cboTipo, EnumHelper.Opciones<TipoPartido>());
        UiHelper.CargarComboEnum(_cboEstadoCancha, EnumHelper.Opciones<EstadoCancha>().Where(o => o.Valor != EstadoCancha.NoDefinido));
        UiHelper.CargarComboEnum(_cboResultado, EnumHelper.Opciones<ResultadoPartido>());
        UiHelper.CargarComboEnum(_cboClima, EnumHelper.Opciones<Clima>().Where(o => o.Valor != Clima.NoDefinido));
        UiHelper.CargarComboEnum(_cboAtajaste, EnumHelper.Opciones<AtajasteTodo>());
        UiHelper.CargarComboEnum(_cboTarjeta, EnumHelper.Opciones<Tarjeta>());
        UiHelper.CargarComboEnum(_cboDolor, EnumHelper.Opciones<DolorFisico>());
        UiHelper.CargarComboEnum(_cboArbitraje, EnumHelper.Opciones<Arbitraje>());

        _cboFormato.BeginUpdate();
        try
        {
            _cboFormato.Items.AddRange(["Fútbol 5", "Fútbol 7", "Fútbol 8", "Fútbol 11", "Otro"]);
        }
        finally
        {
            _cboFormato.EndUpdate();
        }
        _cboFormato.SelectedIndex = 0;

        var tabs = new TemaTabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9f),
            Tag = RolTema.Superficie
        };

        var tabBase = UiHelper.Pagina("Datos del partido");
        var tablaBase = UiHelper.Tabla(contenidoDesplazable: true);
        UiHelper.AgregarFila(tablaBase, "Tipo de partido", _cboTipo, obligatorio: true);
        _lblFecha = UiHelper.AgregarFila(tablaBase, "Fecha y hora", _dtpFecha, obligatorio: true);
        _lblCancha = UiHelper.AgregarFila(tablaBase, "Cancha", _cboCancha, obligatorio: true);
        _lblCamiseta = UiHelper.AgregarFila(tablaBase, "Camiseta", _cboCamiseta, obligatorio: true);
        UiHelper.AgregarFila(tablaBase, "Botín", _cboBotin);
        _lblFormato = UiHelper.AgregarFila(tablaBase, "Formato", _cboFormato, obligatorio: true);
        UiHelper.AgregarFila(tablaBase, "Estado de cancha", _cboEstadoCancha, obligatorio: true);
        UiHelper.AgregarFila(tablaBase, "Resultado", _cboResultado);
        UiHelper.AgregarFila(tablaBase, "Goles", _numGoles);
        UiHelper.AgregarFila(tablaBase, "Asistencias", _numAsistencias);
        UiHelper.AgregarFila(tablaBase, "Goles en contra", _numGolesContra);
        UiHelper.AgregarFila(tablaBase, "Diferencia de gol", _lblDiferencia);
        UiHelper.AgregarFila(tablaBase, "Precio", _numPrecio);
        UiHelper.AgregarFila(tablaBase, "Clima percibido", _cboClima, obligatorio: true);
        UiHelper.AgregarFila(tablaBase, "Atajaste todo", _cboAtajaste);
        UiHelper.AgregarFila(tablaBase, "Detalle de goles", _txtGolesDetalle);
        UiHelper.AgregarFila(tablaBase, "Detalle de asistencias", _txtAsistenciasDetalle);
        tabBase.Controls.Add(tablaBase);

        var tabMetricas = UiHelper.Pagina("Métricas y estado");
        var tablaMetricas = UiHelper.Tabla(contenidoDesplazable: true);
        UiHelper.AgregarFila(tablaMetricas, "Rendimiento", _numRendimiento, obligatorio: true);
        UiHelper.AgregarFila(tablaMetricas, "Cansancio", _numCansancio, obligatorio: true);
        UiHelper.AgregarFila(tablaMetricas, "Estado de ánimo", _numAnimo, obligatorio: true);
        UiHelper.AgregarFila(tablaMetricas, "Rating técnico", _numRatingTecnico, obligatorio: true);
        UiHelper.AgregarFila(tablaMetricas, "Rating físico", _numRatingFisico, obligatorio: true);
        UiHelper.AgregarFila(tablaMetricas, "Rating mental", _numRatingMental, obligatorio: true);
        UiHelper.AgregarFila(tablaMetricas, "Intensidad", _numIntensidad, obligatorio: true);
        UiHelper.AgregarFila(tablaMetricas, "Minutos jugados", _numMinutos);
        UiHelper.AgregarFila(tablaMetricas, "Tarjeta", _cboTarjeta);
        UiHelper.AgregarFila(tablaMetricas, "Dolor físico", _cboDolor);
        UiHelper.AgregarFila(tablaMetricas, "Arbitraje", _cboArbitraje);
        tabMetricas.Controls.Add(tablaMetricas);

        var tabFormal = UiHelper.Pagina("Rival y notas");
        var tablaFormal = UiHelper.Tabla(contenidoDesplazable: true);
        _lblRival = UiHelper.AgregarFila(tablaFormal, "Rival", _txtRival);
        UiHelper.AgregarFila(tablaFormal, "Tipo de rival", _txtTipoRival);
        UiHelper.AgregarFila(tablaFormal, "Goles del equipo", _numGolesEquipo);
        UiHelper.AgregarFila(tablaFormal, "Goles del rival", _numGolesRival);
        _lblPosicion = UiHelper.AgregarFila(tablaFormal, "Posición jugada", _txtPosicion, obligatorio: true);
        UiHelper.AgregarFila(tablaFormal, "Lo mejor", _txtLoMejor);
        UiHelper.AgregarFila(tablaFormal, "Qué mejorar", _txtQueMejorar);
        UiHelper.AgregarFila(tablaFormal, "Tags", _txtTags);
        UiHelper.AgregarFila(tablaFormal, "Eventos clave", _txtEventos);
        tabFormal.Controls.Add(tablaFormal);

        var tabNotas = UiHelper.Pagina("Comentario");
        var tablaNotas = UiHelper.Tabla(contenidoDesplazable: true);
        UiHelper.AgregarFila(tablaNotas, "Comentario personal", _txtComentario);
        tabNotas.Controls.Add(tablaNotas);

        tabs.TabPages.Add(tabBase);
        tabs.TabPages.Add(tabMetricas);
        tabs.TabPages.Add(tabFormal);
        tabs.TabPages.Add(tabNotas);

        _validador.Combo(_cboCancha, "una cancha", _lblCancha);
        _validador.Combo(_cboCamiseta, "una camiseta", _lblCamiseta);
        _validador.Combo(_cboTipo, "un tipo de partido");
        _validador.Combo(_cboFormato, "un formato de partido", _lblFormato);
        _validador.Combo(_cboEstadoCancha, "el estado de la cancha");
        _validador.Combo(_cboClima, "el clima percibido");
        _validador.Texto(_txtPosicion, "La posición jugada", 2, 50, _lblPosicion);
        _validador.Regla(_dtpFecha, "La fecha y hora", () =>
        {
            if (_dtpFecha.Value == default)
            {
                return "Indique la fecha y hora del partido.";
            }

            if (_dtpFecha.Value > DateTime.Now.AddYears(1))
            {
                return "La fecha del partido no puede superar un año desde hoy.";
            }

            if (_dtpFecha.Value < new DateTime(2000, 1, 1))
            {
                return "La fecha del partido no es válida.";
            }

            return null;
        }, _lblFecha);
        _validador.Regla(_cboResultado, "El resultado", () => ValidarResultado());
        _validador.Regla(_txtRival, "El rival", () =>
        {
            if (TipoSeleccionado() != TipoPartido.Torneo)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(_txtRival.Text))
            {
                return "El rival es obligatorio en un partido de torneo.";
            }

            return _txtRival.Text.Trim().Length > 100
                ? "El rival no puede superar los 100 caracteres."
                : null;
        }, _lblRival);
        _validador.Regla(_numGolesEquipo, "El marcador", () => ValidarMarcador());
        _validador.Regla(_numGolesRival, "El marcador", () => ValidarMarcador());

        _btnGuardar = UiHelper.Boton("Guardar", primario: true);
        _btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;

        var panelBotones = UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, _btnGuardar);

        var encabezado = AppBrand.CrearEncabezado("Partidos", 64, 36, 14f);
        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(encabezado, 0, 0);
        raiz.Controls.Add(tabs, 0, 1);
        raiz.Controls.Add(panelBotones, 0, 2);
        Controls.Add(raiz);

        AcceptButton = _btnGuardar;
        CancelButton = btnCancelar;

        _cboTipo.SelectedIndexChanged += (_, _) => ActualizarTipo();
        _cboResultado.SelectedIndexChanged += (_, _) => ActualizarDiferencia();
        _numGolesEquipo.ValueChanged += (_, _) => ActualizarDiferencia();
        _numGolesRival.ValueChanged += (_, _) => ActualizarDiferencia();
        _numGoles.ValueChanged += (_, _) => ActualizarDiferencia();

        Shown += async (_, _) => await InicializarAsync();
    }

    private TipoPartido TipoSeleccionado()
        => _cboTipo.SelectedItem is EnumOption<TipoPartido> tipo
            ? tipo.Valor
            : TipoPartido.Amistoso;

    private ResultadoPartido ResultadoSeleccionado()
        => _cboResultado.SelectedItem is EnumOption<ResultadoPartido> resultado
            ? resultado.Valor
            : ResultadoPartido.NoDefinido;

    private string? ValidarResultado()
    {
        if (TipoSeleccionado() == TipoPartido.Entrenamiento)
        {
            return null;
        }

        if (ResultadoSeleccionado() == ResultadoPartido.NoDefinido)
        {
            return "Seleccione el resultado del partido.";
        }

        int equipo = (int)_numGolesEquipo.Value;
        int rival = (int)_numGolesRival.Value;
        if (equipo >= 0 && rival >= 0)
        {
            bool coherente = ResultadoSeleccionado() switch
            {
                ResultadoPartido.Victoria => equipo > rival,
                ResultadoPartido.Derrota => equipo < rival,
                ResultadoPartido.Empate => equipo == rival,
                _ => true
            };

            if (!coherente)
            {
                return "El resultado no coincide con el marcador ingresado.";
            }
        }

        return null;
    }

    private string? ValidarMarcador()
    {
        TipoPartido tipo = TipoSeleccionado();
        if (tipo == TipoPartido.Entrenamiento)
        {
            return null;
        }

        int equipo = (int)_numGolesEquipo.Value;
        int rival = (int)_numGolesRival.Value;

        if (tipo == TipoPartido.Torneo && (equipo < 0 || rival < 0))
        {
            return "Indique el marcador del torneo (goles del equipo y del rival).";
        }

        if ((equipo < 0) != (rival < 0))
        {
            return "Indique ambos marcadores o deje ambos vacíos.";
        }

        return null;
    }

    private async Task InicializarAsync()
    {
        try
        {
            _cargando = true;
            await CargarCombosAsync();

            var cancha = (OpcionEntidad?)_cboCancha.SelectedItem;
            var camiseta = (OpcionEntidad?)_cboCamiseta.SelectedItem;
            if (cancha?.Id is null || camiseta?.Id is null)
            {
                UiHelper.Informar(this,
                    "Debe existir al menos una cancha y una camiseta activas para crear un partido.");
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            if (_id.HasValue)
            {
                var p = await AsyncBackground.EjecutarAsync(
                    () => _servicios.Partidos.ObtenerAsync(_id.Value));
                if (p is null)
                {
                    UiHelper.Informar(this, "El partido ya no existe.");
                    DialogResult = DialogResult.Cancel;
                    Close();
                    return;
                }

                CargarPartido(p);
            }
            else
            {
                _dtpFecha.Value = DateTime.Now;
                UiHelper.SeleccionarValor(_cboTipo, TipoPartido.Amistoso);
                UiHelper.SeleccionarValor(_cboEstadoCancha, EstadoCancha.Buena);
                UiHelper.SeleccionarValor(_cboResultado, ResultadoPartido.NoDefinido);
                UiHelper.SeleccionarValor(_cboClima, Clima.Despejado);
                UiHelper.SeleccionarValor(_cboAtajaste, AtajasteTodo.NoEspecificado);
                UiHelper.SeleccionarValor(_cboTarjeta, Tarjeta.No);
                UiHelper.SeleccionarValor(_cboDolor, DolorFisico.Ninguna);
                UiHelper.SeleccionarValor(_cboArbitraje, Arbitraje.NoDefinido);
                _numPrecio.Value = 0;
                _txtPosicion.Text = "";

                long? predeterminado = await AsyncBackground.EjecutarAsync(
                    () => _servicios.Botines.ObtenerPredeterminadoAsync());
                if (predeterminado.HasValue)
                {
                    SeleccionarEntidad(_cboBotin, predeterminado.Value);
                }
            }

            _cargando = false;
            ActualizarTipo();
            ActualizarDiferencia();
        }
        catch (Exception ex)
        {
            _cargando = false;
            UiHelper.MostrarError(this, ex, "cargar el partido");
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    private async Task CargarCombosAsync()
    {
        Task<List<Cancha>> tareaCanchas = AsyncBackground.EjecutarAsync(() => _id.HasValue
            ? ServiciosListaCanchasAsync()
            : _servicios.Canchas.ObtenerActivasAsync());
        Task<List<Camiseta>> tareaCamisetas = AsyncBackground.EjecutarAsync(() => _id.HasValue
            ? ServiciosListaCamisetasAsync()
            : _servicios.Camisetas.ObtenerActivasAsync());
        Task<List<Botin>> tareaBotines = AsyncBackground.EjecutarAsync(() => _id.HasValue
            ? _servicios.Botines.ObtenerTodosAsync(true)
            : _servicios.Botines.ObtenerActivosAsync());

        await Task.WhenAll(tareaCanchas, tareaCamisetas, tareaBotines);

        var opcionesCanchas = (await tareaCanchas)
            .Select(c => new OpcionEntidad(c.Id, c.Nombre + (c.Activa ? "" : " (inactiva)")))
            .ToList();
        UiHelper.CargarOpciones(_cboCancha, opcionesCanchas);

        var opcionesCamisetas = (await tareaCamisetas)
            .Select(c => new OpcionEntidad(c.Id, c.Nombre + (c.Activa ? "" : " (inactiva)")))
            .ToList();
        UiHelper.CargarOpciones(_cboCamiseta, opcionesCamisetas);

        var opcionesBotines = new List<OpcionEntidad> { new(null, "(Sin botín)") };
        opcionesBotines.AddRange((await tareaBotines)
            .Select(b => new OpcionEntidad(b.Id, b.Nombre + (b.Activa ? "" : " (inactivo)"))));
        UiHelper.CargarOpciones(_cboBotin, opcionesBotines);
    }

    private Task<List<Cancha>> ServiciosListaCanchasAsync() => _servicios.Canchas.ObtenerTodasAsync(true);

    private Task<List<Camiseta>> ServiciosListaCamisetasAsync() => _servicios.Camisetas.ObtenerTodasAsync(true);

    private void CargarPartido(Partido p)
    {
        UiHelper.SeleccionarValor(_cboTipo, p.TipoPartido);
        _dtpFecha.Value = p.FechaHora == default ? DateTime.Now : p.FechaHora;
        SeleccionarEntidad(_cboCancha, p.CanchaId);
        SeleccionarEntidad(_cboCamiseta, p.CamisetaId);
        if (p.BotinId.HasValue)
        {
            SeleccionarEntidad(_cboBotin, p.BotinId.Value);
        }

        if (!_cboFormato.Items.Contains(p.FormatoPartido) && !string.IsNullOrWhiteSpace(p.FormatoPartido))
        {
            _cboFormato.Items.Add(p.FormatoPartido);
        }
        if (!string.IsNullOrWhiteSpace(p.FormatoPartido))
        {
            _cboFormato.SelectedItem = p.FormatoPartido;
        }

        UiHelper.SeleccionarValor(_cboEstadoCancha, p.EstadoCancha == EstadoCancha.NoDefinido ? EstadoCancha.Buena : p.EstadoCancha);
        UiHelper.SeleccionarValor(_cboResultado, p.Resultado);
        UiHelper.SeleccionarValor(_cboClima, p.Clima == Clima.NoDefinido ? Clima.Despejado : p.Clima);
        UiHelper.SeleccionarValor(_cboAtajaste, p.AtajasteTodo);
        UiHelper.SeleccionarValor(_cboTarjeta, p.Tarjeta);
        UiHelper.SeleccionarValor(_cboDolor, p.DolorFisico);
        UiHelper.SeleccionarValor(_cboArbitraje, p.ArbitrajeScore);

        _numGoles.Value = Math.Clamp(p.Goles, 0, 99);
        _numAsistencias.Value = Math.Clamp(p.Asistencias, 0, 99);
        _numGolesContra.Value = Math.Clamp(p.GolesEnContra, 0, 99);
        _numPrecio.Value = Math.Clamp(p.Precio / 100m, _numPrecio.Minimum, _numPrecio.Maximum);
        _txtGolesDetalle.Text = p.GolesDetalle;
        _txtAsistenciasDetalle.Text = p.AsistenciasDetalle;

        _numRendimiento.Value = Math.Clamp(p.RendimientoGeneral, 1, 10);
        _numCansancio.Value = Math.Clamp(p.Cansancio, 1, 10);
        _numAnimo.Value = Math.Clamp(p.EstadoAnimo, 1, 10);
        _numRatingTecnico.Value = Math.Clamp(p.RatingTecnico, 1, 10);
        _numRatingFisico.Value = Math.Clamp(p.RatingFisico, 1, 10);
        _numRatingMental.Value = Math.Clamp(p.RatingMental, 1, 10);
        _numIntensidad.Value = Math.Clamp(p.Intensidad, 1, 10);
        _numMinutos.Value = Math.Clamp(p.MinutosJugados, 0, 180);

        _txtRival.Text = p.RivalNombre;
        _txtTipoRival.Text = p.TipoRival;
        _numGolesEquipo.Value = Math.Clamp(p.GolesEquipo, -1, 99);
        _numGolesRival.Value = Math.Clamp(p.GolesRival, -1, 99);
        _txtPosicion.Text = p.PosicionJugada;
        _txtLoMejor.Text = p.LoMejor;
        _txtQueMejorar.Text = p.QueMejorar;
        _txtTags.Text = p.Tags;
        _txtEventos.Text = p.EventosClave;
        _txtComentario.Text = p.ComentarioPersonal;
    }

    private static void SeleccionarEntidad(ComboBox combo, long id)
    {
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is OpcionEntidad opcion && opcion.Id == id)
            {
                combo.SelectedIndex = i;
                return;
            }
        }
    }

    private void ActualizarTipo()
    {
        if (_cargando || _cboTipo.SelectedItem is not EnumOption<TipoPartido> opcion)
        {
            return;
        }

        bool entrenamiento = opcion.Valor == TipoPartido.Entrenamiento;
        _cboResultado.Enabled = !entrenamiento;
        _txtRival.Enabled = !entrenamiento;
        _txtTipoRival.Enabled = !entrenamiento;
        _numGolesEquipo.Enabled = !entrenamiento;
        _numGolesRival.Enabled = !entrenamiento;
        _lblRival.Text = opcion.Valor == TipoPartido.Torneo ? "Rival *" : "Rival";

        if (entrenamiento)
        {
            UiHelper.SeleccionarValor(_cboResultado, ResultadoPartido.NoDefinido);
        }
        else if (opcion.Valor == TipoPartido.Torneo
                 && _numGolesEquipo.Value < 0
                 && _numGolesRival.Value < 0)
        {
            _numGolesEquipo.Value = 0;
            _numGolesRival.Value = 0;
        }

        ActualizarDiferencia();
    }

    private void ActualizarDiferencia()
    {
        if (_cboTipo.SelectedItem is not EnumOption<TipoPartido> tipo
            || _cboResultado.SelectedItem is not EnumOption<ResultadoPartido> resultado)
        {
            _lblDiferencia.Text = "0";
            return;
        }

        if (tipo.Valor == TipoPartido.Entrenamiento)
        {
            _lblDiferencia.Text = "0 (entrenamiento)";
            return;
        }

        int abs = PartidoRules.DiferenciaAbsoluta((int)_numGolesEquipo.Value, (int)_numGolesRival.Value);
        int dif = PartidoRules.CalcularDiferenciaGol(resultado.Valor, abs);
        _lblDiferencia.Text = dif > 0 ? $"+{dif}" : dif.ToString();
    }

    private async Task GuardarAsync()
    {
        if (!_validador.Validar())
        {
            return;
        }

        try
        {
            if (_cboCancha.SelectedItem is not OpcionEntidad cancha || cancha.Id is null)
            {
                throw new Domain.ValidationException("Seleccione una cancha.");
            }

            if (_cboCamiseta.SelectedItem is not OpcionEntidad camiseta || camiseta.Id is null)
            {
                throw new Domain.ValidationException("Seleccione una camiseta.");
            }

            var botin = _cboBotin.SelectedItem as OpcionEntidad;

            var p = new Partido
            {
                Id = _id ?? 0,
                CanchaId = cancha.Id.Value,
                CamisetaId = camiseta.Id.Value,
                BotinId = botin?.Id,
                FechaHora = _dtpFecha.Value,
                Goles = (int)_numGoles.Value,
                Asistencias = (int)_numAsistencias.Value,
                GolesDetalle = _txtGolesDetalle.Text,
                AsistenciasDetalle = _txtAsistenciasDetalle.Text,
                GolesEnContra = (int)_numGolesContra.Value,
                Precio = (int)Math.Round(_numPrecio.Value * 100m),
                GolesEquipo = (int)_numGolesEquipo.Value,
                GolesRival = (int)_numGolesRival.Value,
                RendimientoGeneral = (int)_numRendimiento.Value,
                Cansancio = (int)_numCansancio.Value,
                EstadoAnimo = (int)_numAnimo.Value,
                ComentarioPersonal = _txtComentario.Text,
                TipoPartido = _cboTipo.SelectedItem is EnumOption<TipoPartido> tipo ? tipo.Valor : TipoPartido.Amistoso,
                Resultado = _cboResultado.SelectedItem is EnumOption<ResultadoPartido> res ? res.Valor : ResultadoPartido.NoDefinido,
                Clima = _cboClima.SelectedItem is EnumOption<Clima> clima ? clima.Valor : Clima.Despejado,
                EstadoCancha = _cboEstadoCancha.SelectedItem is EnumOption<EstadoCancha> estado ? estado.Valor : EstadoCancha.Buena,
                FormatoPartido = _cboFormato.SelectedItem?.ToString() ?? "",
                RivalNombre = _txtRival.Text,
                TipoRival = _txtTipoRival.Text,
                PosicionJugada = _txtPosicion.Text,
                MinutosJugados = (int)_numMinutos.Value,
                Intensidad = (int)_numIntensidad.Value,
                Tarjeta = _cboTarjeta.SelectedItem is EnumOption<Tarjeta> tarjeta ? tarjeta.Valor : Tarjeta.No,
                DolorFisico = _cboDolor.SelectedItem is EnumOption<DolorFisico> dolor ? dolor.Valor : DolorFisico.Ninguna,
                ArbitrajeScore = _cboArbitraje.SelectedItem is EnumOption<Arbitraje> arbitraje ? arbitraje.Valor : Arbitraje.NoDefinido,
                RatingTecnico = (int)_numRatingTecnico.Value,
                RatingFisico = (int)_numRatingFisico.Value,
                RatingMental = (int)_numRatingMental.Value,
                LoMejor = _txtLoMejor.Text,
                QueMejorar = _txtQueMejorar.Text,
                Tags = _txtTags.Text,
                EventosClave = _txtEventos.Text,
                AtajasteTodo = _cboAtajaste.SelectedItem is EnumOption<AtajasteTodo> atajaste ? atajaste.Valor : AtajasteTodo.NoEspecificado
            };

            await AsyncBackground.EjecutarAsync(
                () => _servicios.Partidos.GuardarAsync(p, esNuevo: !_id.HasValue));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el partido");
        }
    }
}