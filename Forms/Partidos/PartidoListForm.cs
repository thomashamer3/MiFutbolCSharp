using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Camisetas;
using MiFutbolC.Forms.Canchas;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Partidos;

public sealed class PartidoListForm : ListFormBase
{
    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly ComboBox _cboResultado = UiHelper.Combo();

    private readonly ComboBox _cboCancha = UiHelper.Combo();

    private readonly ComboBox _cboCamiseta = UiHelper.Combo();

    private readonly ComboBox _cboClima = UiHelper.Combo();

    private readonly ComboBox _cboOrden = UiHelper.Combo();

    private readonly CheckBox _chkFechas = UiHelper.Check("Filtrar fechas");

    private readonly DateTimePicker _dtpDesde = new TemaDateTimePicker()
    {
        Format = DateTimePickerFormat.Short,
        Width = 110,
        Dock = DockStyle.None,
        Enabled = false,
        Font = new Font("Segoe UI", 9f)
    };

    private readonly DateTimePicker _dtpHasta = new TemaDateTimePicker()
    {
        Format = DateTimePickerFormat.Short,
        Width = 110,
        Dock = DockStyle.None,
        Enabled = false,
        Font = new Font("Segoe UI", 9f)
    };

    private readonly ErrorProvider _erroresFechas = new()
    {
        BlinkStyle = ErrorBlinkStyle.NeverBlink
    };

    public PartidoListForm(AppServices servicios) : base(servicios, "Partidos")
    {
        _erroresFechas.ContainerControl = this;
        AgregarBoton("Nuevo", async (_, _) => await NuevoAsync());
        AgregarBoton("Editar", async (_, _) => await EditarSeleccionadoAsync());
        AgregarBoton("Eliminar", async (_, _) => await EliminarSeleccionadoAsync());
        AgregarSeparador();
        AgregarBoton("Exportar", async (_, _) => await ExportarAsync("partidos"));

        _cboTipo.Width = 120;
        _cboTipo.Dock = DockStyle.None;
        _cboResultado.Width = 120;
        _cboResultado.Dock = DockStyle.None;
        _cboCancha.Width = 160;
        _cboCancha.Dock = DockStyle.None;
        _cboCamiseta.Width = 160;
        _cboCamiseta.Dock = DockStyle.None;
        _cboClima.Width = 130;
        _cboClima.Dock = DockStyle.None;
        _cboOrden.Width = 170;
        _cboOrden.Dock = DockStyle.None;
    }

    protected override void CrearColumnas()
    {
        UiHelper.AgregarColumna(Grid, nameof(PartidoListItem.Id), "ID", 45);
        UiHelper.AgregarColumna(Grid, nameof(PartidoListItem.TipoTexto), "Tipo", 80);
        UiHelper.AgregarColumna(Grid, nameof(PartidoListItem.FechaTexto), "Fecha", 105);
        UiHelper.AgregarColumna(Grid, nameof(PartidoListItem.Cancha), "Cancha", 120);
        UiHelper.AgregarColumna(Grid, nameof(PartidoListItem.Rival), "Rival", 110);
        UiHelper.AgregarColumna(Grid, nameof(PartidoListItem.Goles), "Goles", 55);
        UiHelper.AgregarColumna(Grid, nameof(PartidoListItem.Asistencias), "Asist.", 55);
        UiHelper.AgregarColumna(Grid, nameof(PartidoListItem.ResultadoTexto), "Resultado", 75);
        UiHelper.AgregarColumna(Grid, nameof(PartidoListItem.Camiseta), "Camiseta", 120);
        UiHelper.AgregarColumna(Grid, nameof(PartidoListItem.BotinTexto), "Botín", 90);
        UiHelper.AgregarColumna(Grid, nameof(PartidoListItem.Rendimiento), "Rend.", 55);
        UiHelper.AgregarColumna(Grid, nameof(PartidoListItem.Precio), "Precio", 70, "N2");
    }

    protected override void CrearFiltros()
    {
        UiHelper.CargarOpciones(_cboTipo, CrearFiltroEnum<TipoPartido>());
        _cboTipo.SelectedIndexChanged += (_, _) => ProgramarRecarga();

        UiHelper.CargarOpciones(_cboResultado, CrearFiltroEnum<ResultadoPartido>());
        _cboResultado.SelectedIndexChanged += (_, _) => ProgramarRecarga();

        UiHelper.CargarOpciones(_cboClima, CrearFiltroEnum<Clima>());
        _cboClima.SelectedIndexChanged += (_, _) => ProgramarRecarga();

        UiHelper.CargarOpciones(_cboOrden, new[] { "Más recientes primero", "Más antiguos primero" });
        _cboOrden.SelectedIndexChanged += (_, _) => ProgramarRecarga();

        _cboCancha.SelectedIndexChanged += (_, _) => ProgramarRecarga();
        _cboCamiseta.SelectedIndexChanged += (_, _) => ProgramarRecarga();

        _chkFechas.CheckedChanged += (_, _) =>
        {
            _dtpDesde.Enabled = _chkFechas.Checked;
            _dtpHasta.Enabled = _chkFechas.Checked;
            ProgramarRecarga();
        };
        _dtpDesde.ValueChanged += (_, _) => ProgramarRecarga();
        _dtpHasta.ValueChanged += (_, _) => ProgramarRecarga();

        var btnLimpiar = UiHelper.Boton("Limpiar filtros");
        btnLimpiar.Click += (_, _) => LimpiarFiltros();

        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Tipo:", _cboTipo));
        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Resultado:", _cboResultado));
        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Cancha:", _cboCancha));
        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Camiseta:", _cboCamiseta));
        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Clima:", _cboClima));
        PanelFiltros.Controls.Add(UiHelper.CampoFiltro("Orden:", _cboOrden));

        var panelFechas = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0),
            BackColor = Color.White
        };
        panelFechas.Controls.Add(_chkFechas);
        panelFechas.Controls.Add(new Label
        {
            Text = "Desde",
            AutoSize = true,
            Margin = new Padding(8, 8, 2, 4)
        });
        panelFechas.Controls.Add(_dtpDesde);
        panelFechas.Controls.Add(new Label
        {
            Text = "Hasta",
            AutoSize = true,
            Margin = new Padding(8, 8, 2, 4)
        });
        panelFechas.Controls.Add(_dtpHasta);
        PanelFiltros.Controls.Add(panelFechas);
        PanelFiltros.Controls.Add(btnLimpiar);

        _ = CargarCombosFiltroAsync();
    }

    private static List<FiltroOpcion<T>> CrearFiltroEnum<T>() where T : struct, Enum
    {
        var lista = new List<FiltroOpcion<T>> { new(null, "(Todos)") };
        lista.AddRange(EnumHelper.Opciones<T>().Select(o => new FiltroOpcion<T>(o.Valor, o.Texto)));
        return lista;
    }

    private async Task CargarCombosFiltroAsync()
    {
        try
        {
            var canchas = await Servicios.Canchas.ObtenerTodasAsync(true);
            var listaCanchas = new List<OpcionEntidad> { new(null, "(Todas)") };
            listaCanchas.AddRange(canchas.Select(c => new OpcionEntidad(c.Id, c.Nombre)));
            UiHelper.CargarOpciones(_cboCancha, listaCanchas);

            var camisetas = await Servicios.Camisetas.ObtenerTodasAsync(true);
            var listaCamisetas = new List<OpcionEntidad> { new(null, "(Todas)") };
            listaCamisetas.AddRange(camisetas.Select(c => new OpcionEntidad(c.Id, c.Nombre)));
            UiHelper.CargarOpciones(_cboCamiseta, listaCamisetas);
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cargar los filtros");
        }
    }

    protected override async Task CargarAsync()
    {
        var desde = _chkFechas.Checked ? _dtpDesde.Value.Date : (DateTime?)null;
        var hasta = _chkFechas.Checked ? _dtpHasta.Value.Date : (DateTime?)null;
        _erroresFechas.SetError(_dtpHasta, "");
        if (desde.HasValue && hasta.HasValue && desde.Value > hasta.Value)
        {
            _erroresFechas.SetError(_dtpHasta, "«Desde» no puede ser mayor que «Hasta».");
            MostrarLista(Array.Empty<PartidoListItem>());
            MensajeEstado = "Rango de fechas inválido: «Desde» no puede ser mayor que «Hasta».";
            return;
        }

        var filtro = new PartidoFiltro
        {
            Buscar = TxtBuscar.Text,
            Tipo = (_cboTipo.SelectedItem as FiltroOpcion<TipoPartido>)?.Valor,
            Resultado = (_cboResultado.SelectedItem as FiltroOpcion<ResultadoPartido>)?.Valor,
            CanchaId = (_cboCancha.SelectedItem as OpcionEntidad)?.Id,
            CamisetaId = (_cboCamiseta.SelectedItem as OpcionEntidad)?.Id,
            Clima = (_cboClima.SelectedItem as FiltroOpcion<Clima>)?.Valor,
            Desde = desde,
            Hasta = hasta,
            OrdenAscendente = _cboOrden.SelectedIndex == 1
        };

        var lista = await EnSegundoPlano(() => Servicios.Partidos.ObtenerListaAsync(filtro));
        MostrarLista(lista);
    }

    protected override async Task CrearAsync() => await NuevoAsync();

    protected override async Task EditarAsync(long id)
    {
        var partido = await Servicios.Partidos.ObtenerAsync(id);
        if (partido is null)
        {
            UiHelper.Informar(this, "El partido ya no existe.");
            await RecargarAsync();
            return;
        }

        using var formulario = new PartidoEditForm(Servicios, id);
        if (formulario.ShowDialog(this) == DialogResult.OK)
        {
            await RecargarAsync();
        }
    }

    protected override async Task EliminarAsync(long id)
    {
        if (!UiHelper.Confirmar(this,
                "¿Eliminar el partido? Las lesiones asociadas quedarán sin partido vinculado."))
        {
            return;
        }

        try
        {
            await Servicios.Partidos.EliminarAsync(id);
            UiHelper.Informar(this, "Registro eliminado correctamente.");
            await RecargarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "eliminar el partido");
        }
    }

    private async Task NuevoAsync()
    {
        try
        {
            var pre = await Servicios.Partidos.VerificarPrerrequisitosAsync();

            if (pre.CanchasActivas == 0)
            {
                if (UiHelper.Confirmar(this,
                        "No hay canchas activas. ¿Desea crear una ahora?"))
                {
                    using var editor = new CanchaEditForm(Servicios, null, modoCompleto: true);
                    if (editor.ShowDialog(this) == DialogResult.OK)
                    {
                        pre = await Servicios.Partidos.VerificarPrerrequisitosAsync();
                    }
                }
            }

            if (pre.CamisetasActivas == 0)
            {
                if (UiHelper.Confirmar(this,
                        "No hay camisetas activas. ¿Desea crear una ahora?"))
                {
                    using var editor = new CamisetaEditForm(Servicios, null, modoAvanzado: false);
                    if (editor.ShowDialog(this) == DialogResult.OK)
                    {
                        pre = await Servicios.Partidos.VerificarPrerrequisitosAsync();
                    }
                }
            }

            if (pre.CanchasActivas == 0)
            {
                UiHelper.Informar(this,
                    "No hay canchas activas. Cree o reactive una cancha para continuar.");
                return;
            }

            if (pre.CamisetasActivas == 0)
            {
                UiHelper.Informar(this,
                    "No hay camisetas activas. Cree o reactive una camiseta para continuar.");
                return;
            }

            using var formulario = new PartidoEditForm(Servicios, null);
            if (formulario.ShowDialog(this) == DialogResult.OK)
            {
                await RecargarAsync();
            }
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "abrir el alta de partido");
        }
    }

    private async Task EditarSeleccionadoAsync()
    {
        if (IdSeleccionado is long id)
        {
            await EditarAsync(id);
        }
    }

    private async Task EliminarSeleccionadoAsync()
    {
        if (IdSeleccionado is long id)
        {
            await EliminarAsync(id);
        }
    }

    private void LimpiarFiltros()
    {
        TxtBuscar.Text = "";
        _cboTipo.SelectedIndex = 0;
        _cboResultado.SelectedIndex = 0;
        _cboClima.SelectedIndex = 0;
        _cboCancha.SelectedIndex = 0;
        _cboCamiseta.SelectedIndex = 0;
        _cboOrden.SelectedIndex = 0;
        _chkFechas.Checked = false;
        _erroresFechas.SetError(_dtpHasta, "");
        ProgramarRecarga();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _erroresFechas.Dispose();
        }

        base.Dispose(disposing);
    }
}