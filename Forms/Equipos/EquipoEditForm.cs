using MiFutbolC.Data.Repositories;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Equipos;

public sealed class EquipoEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long? _id;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtNombre = UiHelper.Texto(maxLength: 100);

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly ComboBox _cboFutbol = UiHelper.Combo();

    private readonly ComboBox _cboPartido = UiHelper.Combo();

    private readonly ImagePicker _imagen = new() { Dock = DockStyle.Fill };

    private readonly CheckBox _chkActiva = UiHelper.Check("Activo");

    private readonly DataGridView _grid = UiHelper.CrearGrid();

    private readonly Label _lblPlantel = UiHelper.Etiqueta("");

    private List<Jugador> _jugadores = [];

    public EquipoEditForm(AppServices servicios, long? id)
    {
        _servicios = servicios;
        _id = id;
        _validador = new ValidadorForm(this);

        Text = id.HasValue ? "Editar equipo" : "Nuevo equipo";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(700, 640);
        ClientSize = new Size(780, 700);
        MinimizeBox = false;
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        UiHelper.CargarComboEnum(_cboTipo, EnumHelper.Opciones<TipoEquipo>());
        UiHelper.CargarComboEnum(_cboFutbol, EnumHelper.Opciones<TipoFutbol>());
        UiHelper.CargarOpciones(_cboPartido, [new OpcionEntidad(null, "(ninguno)")]);
        _chkActiva.Checked = true;
        _lblPlantel.Font = new Font("Segoe UI Semibold", 10f);

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblNombre = UiHelper.AgregarFila(tabla, "Nombre", _txtNombre, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Tipo", _cboTipo);
        UiHelper.AgregarFila(tabla, "Modalidad", _cboFutbol);
        UiHelper.AgregarFila(tabla, "Partido asignado", _cboPartido);
        UiHelper.AgregarFila(tabla, "Imagen", _imagen);
        UiHelper.AgregarFila(tabla, "Estado", _chkActiva);

        _validador.Texto(_txtNombre, "El nombre", 1, 100, lblNombre);
        _cboFutbol.SelectedIndexChanged += (_, _) => MostrarPlantel();

        UiHelper.AgregarColumna(_grid, nameof(Jugador.Numero), "Dorsal", 50);
        UiHelper.AgregarColumna(_grid, nameof(Jugador.Nombre), "Nombre", 200);
        UiHelper.AgregarColumna(_grid, nameof(Jugador.PosicionTexto), "Posición", 100);
        UiHelper.AgregarColumna(_grid, nameof(Jugador.CapitanTexto), "Capitán", 60);
        _grid.VirtualMode = false;
        _grid.Margin = new Padding(14, 0, 14, 8);
        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                EditarJugador(Seleccionado);
            }
        };
        _grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                QuitarJugador();
            }
            else if (e.KeyCode == Keys.Enter && Seleccionado is not null)
            {
                e.Handled = e.SuppressKeyPress = true;
                EditarJugador(Seleccionado);
            }
        };

        var btnAgregar = UiHelper.Boton("Agregar jugador");
        btnAgregar.Click += (_, _) => EditarJugador(null);
        var btnEditar = UiHelper.Boton("Editar");
        btnEditar.Click += (_, _) =>
        {
            if (Seleccionado is not null)
            {
                EditarJugador(Seleccionado);
            }
        };
        var btnQuitar = UiHelper.Boton("Quitar");
        btnQuitar.Click += (_, _) => QuitarJugador();
        var barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        barra.Controls.AddRange([btnAgregar, btnEditar, btnQuitar, _lblPlantel]);

        var btnGuardar = UiHelper.Boton("Guardar", primario: true);
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;

        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(AppBrand.CrearEncabezado("Equipo y plantel", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(tabla, 0, 1);
        raiz.Controls.Add(barra, 0, 2);
        raiz.Controls.Add(_grid, 0, 3);
        raiz.Controls.Add(UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, btnGuardar), 0, 4);
        Controls.Add(raiz);

        CancelButton = btnCancelar;
        Shown += async (_, _) => await CargarAsync();
    }

    private Jugador? Seleccionado => _grid.CurrentRow?.DataBoundItem as Jugador;

    private TipoFutbol Modalidad => (_cboFutbol.SelectedItem as EnumOption<TipoFutbol>)?.Valor ?? TipoFutbol.Futbol5;

    private void MostrarPlantel()
    {
        _jugadores = _jugadores.OrderBy(j => j.Numero).ToList();
        _grid.DataSource = _jugadores;
        _lblPlantel.Text = "Plantel: " + EquipoService.ResumenPlantel(
            new Equipo { TipoFutbol = Modalidad, Jugadores = _jugadores });
    }

    private void EditarJugador(Jugador? jugador)
    {
        if (jugador is null && _jugadores.Count >= EquipoService.MaximoJugadores)
        {
            UiHelper.Informar(this, $"El equipo ya tiene el máximo de {EquipoService.MaximoJugadores} jugadores.");
            return;
        }

        List<Jugador> otros = _jugadores.Where(j => !ReferenceEquals(j, jugador)).ToList();
        using var editor = new JugadorEditForm(jugador, otros);
        if (editor.ShowDialog(this) != DialogResult.OK || editor.Resultado is not Jugador nuevo)
        {
            return;
        }

        if (nuevo.EsCapitan)
        {
            otros.ForEach(j => j.EsCapitan = false);
        }
        _jugadores = [.. otros, nuevo];
        MostrarPlantel();
    }

    private void QuitarJugador()
    {
        if (Seleccionado is Jugador j && UiHelper.Confirmar(this, $"¿Quitar a {j.Nombre} del plantel?"))
        {
            _jugadores = _jugadores.Where(x => !ReferenceEquals(x, j)).ToList();
            MostrarPlantel();
        }
    }

    private async Task CargarAsync()
    {
        try
        {
            var (equipo, partidos) = await AsyncBackground.EjecutarAsync(async () => (
                _id is long id ? await _servicios.Equipos.ObtenerAsync(id) : null,
                await _servicios.Partidos.ObtenerListaAsync(new PartidoFiltro())));
            if (IsDisposed)
            {
                return;
            }

            if (_id.HasValue && equipo is null)
            {
                UiHelper.Informar(this, "El equipo ya no existe.");
                DialogResult = DialogResult.Cancel;
                return;
            }

            var opciones = new List<OpcionEntidad> { new(null, "(ninguno)") };
            opciones.AddRange(partidos.Select(p => new OpcionEntidad(p.Id,
                $"{p.FechaTexto} · {p.Cancha}" + (p.Rival.Length > 0 ? $" vs {p.Rival}" : ""))));
            UiHelper.CargarOpciones(_cboPartido, opciones);

            if (equipo is not null)
            {
                _txtNombre.Text = equipo.Nombre;
                UiHelper.SeleccionarValor(_cboTipo, equipo.Tipo);
                UiHelper.SeleccionarValor(_cboFutbol, equipo.TipoFutbol);
                _cboPartido.SelectedIndex = Math.Max(0, opciones.FindIndex(o => o.Id == equipo.PartidoId));
                _imagen.Ruta = equipo.ImagenRuta;
                _chkActiva.Checked = equipo.Activa;
                _jugadores = equipo.Jugadores;
            }
            MostrarPlantel();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cargar el equipo");
            DialogResult = DialogResult.Cancel;
        }
    }

    private async Task GuardarAsync()
    {
        if (!_validador.Validar())
        {
            return;
        }

        try
        {
            var equipo = new Equipo
            {
                Id = _id ?? 0,
                Nombre = _txtNombre.Text,
                Tipo = (_cboTipo.SelectedItem as EnumOption<TipoEquipo>)?.Valor ?? TipoEquipo.Fijo,
                TipoFutbol = Modalidad,
                PartidoId = (_cboPartido.SelectedItem as OpcionEntidad)?.Id,
                ImagenRuta = _imagen.Ruta,
                Activa = _chkActiva.Checked,
                Jugadores = _jugadores
            };
            await AsyncBackground.EjecutarAsync(() => _servicios.Equipos.GuardarAsync(equipo, esNuevo: !_id.HasValue));
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el equipo");
        }
    }
}
