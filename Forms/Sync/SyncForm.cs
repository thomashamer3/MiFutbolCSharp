using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Sync;

/// <summary>Configuración del servidor PocketBase, sincronización manual y resolución de conflictos.</summary>
public sealed class SyncForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly TextBox _txtUrl = UiHelper.Texto(maxLength: 300);

    private readonly TextBox _txtCorreo = UiHelper.Texto(maxLength: 200);

    private readonly TextBox _txtPassword = UiHelper.Texto(maxLength: 200);

    private readonly Label _lblSesion = UiHelper.Etiqueta("—");

    private readonly Label _lblPendientes = UiHelper.Etiqueta("—");

    private readonly Label _lblConflictos = UiHelper.Etiqueta("—");

    private readonly Label _lblUltima = UiHelper.Etiqueta("—");

    private readonly Label _lblResultado = UiHelper.Etiqueta("");

    private readonly DataGridView _grid = UiHelper.CrearGrid();

    private readonly Button _btnSincronizar = UiHelper.Boton("Sincronizar ahora", primario: true);

    private readonly Button _btnLocal = UiHelper.Boton("Quedarme con lo local");

    private readonly Button _btnServidor = UiHelper.Boton("Usar lo del servidor");

    public SyncForm(AppServices servicios)
    {
        _servicios = servicios;

        Text = "Sincronización";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(620, 520);
        MinimizeBox = false;
        ClientSize = new Size(760, 620);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        _txtPassword.UseSystemPasswordChar = true;
        _txtUrl.PlaceholderText = "http://127.0.0.1:8090";

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        UiHelper.AgregarFila(tabla, "URL del servidor", _txtUrl, obligatorio: true);
        UiHelper.AgregarFila(tabla, "Correo", _txtCorreo, "Solo para iniciar sesión o renovarla.");
        UiHelper.AgregarFila(tabla, "Contraseña", _txtPassword, "No se guarda: solo se conserva el token de sesión.");
        UiHelper.AgregarFila(tabla, "Sesión", _lblSesion);
        UiHelper.AgregarFila(tabla, "Pendientes", _lblPendientes);
        UiHelper.AgregarFila(tabla, "Conflictos", _lblConflictos);
        UiHelper.AgregarFila(tabla, "Última sincronización", _lblUltima);
        UiHelper.AgregarFila(tabla, "Resultado", _lblResultado);

        _grid.VirtualMode = false;
        UiHelper.AgregarColumna(_grid, nameof(SyncConflictoItem.Entidad), "Entidad", 60);
        UiHelper.AgregarColumna(_grid, nameof(SyncConflictoItem.Local), "Local", 150);
        UiHelper.AgregarColumna(_grid, nameof(SyncConflictoItem.Servidor), "Servidor", 150);

        _btnSincronizar.Click += async (_, _) => await SincronizarAsync();
        _btnLocal.Click += async (_, _) => await ResolverAsync(ganaLocal: true);
        _btnServidor.Click += async (_, _) => await ResolverAsync(ganaLocal: false);
        var btnCerrar = UiHelper.Boton("Cerrar");
        btnCerrar.DialogResult = DialogResult.Cancel;

        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(AppBrand.CrearEncabezado("Sincronización con el servidor", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(tabla, 0, 1);
        raiz.Controls.Add(UiHelper.Separador("Conflictos: elija qué versión conservar"), 0, 2);
        raiz.Controls.Add(_grid, 0, 3);
        raiz.Controls.Add(UiHelper.PanelAcciones(new Label(), btnCerrar, _btnSincronizar, _btnServidor, _btnLocal), 0, 4);
        Controls.Add(raiz);

        CancelButton = btnCerrar;
        Shown += async (_, _) => await RefrescarAsync(cargarUrl: true);
    }

    private async Task RefrescarAsync(bool cargarUrl = false)
    {
        try
        {
            var estadoTask = AsyncBackground.EjecutarAsync(() => _servicios.Sync.ObtenerEstadoAsync());
            var conflictosTask = AsyncBackground.EjecutarAsync(() => _servicios.Sync.ListarConflictosAsync());
            await Task.WhenAll(estadoTask, conflictosTask);
            if (IsDisposed)
            {
                return;
            }

            SyncEstado estado = await estadoTask;
            if (cargarUrl && string.IsNullOrWhiteSpace(_txtUrl.Text))
            {
                _txtUrl.Text = estado.Url.TrimEnd('/');
            }
            _lblSesion.Text = estado.ConSesion ? "Iniciada (token guardado)" : "Sin sesión";
            _lblPendientes.Text = estado.Errores > 0
                ? $"{estado.Pendientes} (más {estado.Errores} con error; se reintentan al volver a modificarlos)"
                : estado.Pendientes.ToString();
            _lblConflictos.Text = estado.Conflictos.ToString();
            _lblUltima.Text = string.IsNullOrEmpty(estado.UltimaSync) ? "Nunca" : estado.UltimaSync;
            _grid.DataSource = await conflictosTask;
            bool hayConflictos = estado.Conflictos > 0;
            _btnLocal.Enabled = hayConflictos;
            _btnServidor.Enabled = hayConflictos;
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "leer el estado de la sincronización");
        }
    }

    private async Task SincronizarAsync()
    {
        if (string.IsNullOrWhiteSpace(_txtUrl.Text))
        {
            UiHelper.Informar(this, "Indique la URL del servidor.");
            return;
        }

        string url = _txtUrl.Text, correo = _txtCorreo.Text, password = _txtPassword.Text;
        var progreso = new Progress<string>(texto =>
        {
            if (!IsDisposed)
            {
                _lblResultado.Text = texto;
            }
        });

        _btnSincronizar.Enabled = false;
        try
        {
            string resultado = await AsyncBackground.EjecutarAsync(
                () => _servicios.Sync.SincronizarAsync(url, correo, password, progreso));
            if (IsDisposed)
            {
                return;
            }
            _txtPassword.Clear();
            _lblResultado.Text = resultado;
        }
        catch (SyncException ex)
        {
            if (!IsDisposed)
            {
                _lblResultado.Text = ex.Message;
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "sincronizar");
            if (!IsDisposed)
            {
                UiHelper.MostrarError(this, ex, "sincronizar");
            }
        }
        finally
        {
            if (!IsDisposed)
            {
                _btnSincronizar.Enabled = true;
                await RefrescarAsync();
            }
        }
    }

    private async Task ResolverAsync(bool ganaLocal)
    {
        if (_grid.CurrentRow?.DataBoundItem is not SyncConflictoItem conflicto)
        {
            UiHelper.Informar(this, "Seleccione un conflicto.");
            return;
        }

        try
        {
            await AsyncBackground.EjecutarAsync(() => _servicios.Sync.ResolverConflictoAsync(conflicto.Id, ganaLocal));
            await RefrescarAsync();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "resolver el conflicto");
        }
    }
}
