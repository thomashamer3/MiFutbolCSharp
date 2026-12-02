using MiFutbolC.Domain.Enums;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using MediaItem = MiFutbolC.Domain.Entities.Media;

namespace MiFutbolC.Forms.Media;

public sealed class MediaEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly MediaItem? _original;

    private readonly IReadOnlyDictionary<EntidadMedia, List<OpcionEntidad>> _entidades;

    private readonly ValidadorForm _validador;

    private readonly ComboBox _cboTipo = UiHelper.Combo();

    private readonly TextBox _txtTitulo = UiHelper.Texto(maxLength: 200);

    private readonly TextBox _txtUrl = UiHelper.Texto(maxLength: 1024);

    private readonly TextBox _txtDescripcion = UiHelper.Texto(multiline: true, maxLength: 1000);

    private readonly ComboBox _cboEntidad = UiHelper.Combo();

    private readonly ComboBox _cboRegistro = UiHelper.Combo();

    public MediaEditForm(
        AppServices servicios, IReadOnlyDictionary<EntidadMedia, List<OpcionEntidad>> entidades, MediaItem? media)
    {
        _servicios = servicios;
        _entidades = entidades;
        _original = media;
        _validador = new ValidadorForm(this);

        Text = media is null ? "Nueva referencia" : "Editar referencia";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(560, 460);
        ClientSize = new Size(680, 500);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        UiHelper.CargarComboEnum(_cboTipo, EnumHelper.Opciones<TipoMedia>());
        UiHelper.CargarComboEnum(_cboEntidad, EnumHelper.Opciones<EntidadMedia>());
        _txtUrl.PlaceholderText = "https://... o la ruta de un archivo";
        _cboEntidad.SelectedIndexChanged += (_, _) => CargarRegistros();
        CargarRegistros();
        if (media is not null)
        {
            UiHelper.SeleccionarValor(_cboTipo, media.Tipo);
            _txtTitulo.Text = media.Titulo;
            _txtUrl.Text = media.Url;
            _txtDescripcion.Text = media.Descripcion;
            UiHelper.SeleccionarValor(_cboEntidad, media.Entidad);
            _cboRegistro.SelectedIndex = Registros.FindIndex(o => o.Id == media.EntidadId);
        }

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        Label lblTipo = UiHelper.AgregarFila(tabla, "Tipo", _cboTipo, obligatorio: true);
        Label lblTitulo = UiHelper.AgregarFila(tabla, "Título", _txtTitulo, obligatorio: true);
        Label lblUrl = UiHelper.AgregarFila(tabla, "Dirección o archivo", CrearCampoUrl(),
            ayuda: "Las imágenes se copian a la carpeta de la aplicación.");
        UiHelper.AgregarFila(tabla, "Descripción", _txtDescripcion);
        UiHelper.AgregarFila(tabla, "Asociar a", _cboEntidad);
        Label lblRegistro = UiHelper.AgregarFila(tabla, "Registro", _cboRegistro);
        _validador.Combo(_cboTipo, "un tipo", lblTipo);
        _validador.Texto(_txtTitulo, "El título", 1, 200, lblTitulo);
        _validador.Regla(_txtUrl, "Dirección", () =>
        {
            if (_txtUrl.Text.Trim().Length > 0)
            {
                ReferenciaExterna.Validar(_txtUrl.Text, debeExistir: CambioUrl);
            }
            return null;
        }, lblUrl);
        _validador.Regla(_cboRegistro, "Registro",
            () => EntidadElegida != EntidadMedia.Ninguna && _cboRegistro.SelectedItem is null
                ? "Elija a qué se asocia la referencia." : null,
            lblRegistro);

        var btnGuardar = Grillas.Boton("Guardar", GuardarAsync, primario: true);
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;
        Controls.Add(Paginas.Columna(
            (AppBrand.CrearEncabezado("Referencia multimedia", 64, 36, 14f), SizeType.AutoSize, 0),
            (UiHelper.PanelDesplazable(tabla), SizeType.Percent, 100),
            (UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, btnGuardar), SizeType.AutoSize, 0)));
        AcceptButton = btnGuardar;
        CancelButton = btnCancelar;
    }

    private EntidadMedia EntidadElegida => ((EnumOption<EntidadMedia>)_cboEntidad.SelectedItem!).Valor;

    private List<OpcionEntidad> Registros => _entidades.GetValueOrDefault(EntidadElegida, []);

    private bool CambioUrl => _txtUrl.Text.Trim() != _original?.Url;

    private void CargarRegistros()
    {
        UiHelper.CargarOpciones(_cboRegistro, Registros);
        _cboRegistro.Enabled = EntidadElegida != EntidadMedia.Ninguna;
    }

    private Control CrearCampoUrl()
    {
        var panel = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 1,
            Height = 42,
            Margin = new Padding(0),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _txtUrl.Dock = DockStyle.None;
        _txtUrl.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        panel.Controls.Add(_txtUrl, 0, 0);
        panel.Controls.Add(Grillas.Boton("Archivo...", ElegirArchivo), 1, 0);
        return panel;
    }

    private Task ElegirArchivo()
    {
        using var dialogo = new OpenFileDialog { Title = "Elegir archivo", CheckFileExists = true, DereferenceLinks = true };
        if (dialogo.ShowDialog(this) == DialogResult.OK)
        {
            _txtUrl.Text = dialogo.FileName;
            if (_txtTitulo.Text.Trim().Length == 0)
            {
                _txtTitulo.Text = Path.GetFileNameWithoutExtension(dialogo.FileName);
            }
        }
        return Task.CompletedTask;
    }

    private async Task GuardarAsync()
    {
        if (!_validador.Validar())
        {
            return;
        }

        try
        {
            var m = new MediaItem
            {
                Id = _original?.Id ?? 0,
                Tipo = ((EnumOption<TipoMedia>)_cboTipo.SelectedItem!).Valor,
                Titulo = _txtTitulo.Text,
                Url = _txtUrl.Text.Trim(),
                Descripcion = _txtDescripcion.Text,
                Entidad = EntidadElegida,
                EntidadId = (_cboRegistro.SelectedItem as OpcionEntidad)?.Id
            };
            bool copiar = CambioUrl && ReferenciaExterna.EsImagenLocal(m.Url);
            await AsyncBackground.EjecutarAsync(async () =>
            {
                if (copiar)
                {
                    m.Url = await ImageStorage.CopiarImagenAsync(ReferenciaExterna.Validar(m.Url));
                }
                await _servicios.Media.GuardarAsync(m);
            });
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar la referencia");
        }
    }
}
