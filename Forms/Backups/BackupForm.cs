using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.Diagnostics;

namespace MiFutbolC.Forms.Backups;

/// <summary>Lista las copias de seguridad, crea una nueva y restaura la base desde una copia.</summary>
public sealed class BackupForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly DataGridView _grid = UiHelper.CrearGrid();

    private readonly Label _lblResumen = UiHelper.Etiqueta("");

    private readonly Button[] _acciones;

    public BackupForm(AppServices servicios)
    {
        _servicios = servicios;

        Text = "Copias de seguridad";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(620, 440);
        MinimizeBox = false;
        ClientSize = new Size(760, 520);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        _grid.VirtualMode = false;
        UiHelper.AgregarColumna(_grid, nameof(FilaBackup.Fecha), "Fecha", 70);
        UiHelper.AgregarColumna(_grid, nameof(FilaBackup.Nombre), "Nombre", 150);
        UiHelper.AgregarColumna(_grid, nameof(FilaBackup.Tamano), "Tamaño", 45);

        var btnCrear = UiHelper.Boton("Crear copia ahora", primario: true);
        var btnRestaurar = UiHelper.Boton("Restaurar seleccionada...");
        var btnArchivo = UiHelper.Boton("Restaurar desde archivo...");
        var btnCarpeta = UiHelper.Boton("Abrir carpeta");
        var btnCerrar = UiHelper.Boton("Cerrar");
        btnCerrar.DialogResult = DialogResult.Cancel;
        _acciones = [btnCrear, btnRestaurar, btnArchivo];

        btnCrear.Click += async (_, _) => await CrearAsync();
        btnRestaurar.Click += async (_, _) => await RestaurarSeleccionadaAsync();
        btnArchivo.Click += async (_, _) => await RestaurarDesdeArchivoAsync();
        btnCarpeta.Click += (_, _) => AbrirCarpeta();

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
        raiz.Controls.Add(AppBrand.CrearEncabezado("Copias de seguridad", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(_grid, 0, 1);
        raiz.Controls.Add(UiHelper.PanelAcciones(_lblResumen, btnCerrar, btnCarpeta, btnArchivo, btnRestaurar, btnCrear), 0, 2);
        Controls.Add(raiz);

        CancelButton = btnCerrar;
        Shown += (_, _) => Refrescar();
    }

    /// <summary>True si se restauró la base: el panel principal debe recargar sus datos.</summary>
    public bool Restaurado { get; private set; }

    private sealed record FilaBackup(string Fecha, string Nombre, string Tamano, string Ruta);

    private void Refrescar()
    {
        try
        {
            // Listar solo lee el directorio: es instantáneo y no necesita segundo plano.
            var filas = _servicios.Backups.Listar()
                .Select(f => new FilaBackup(
                    f.LastWriteTime.ToString("dd/MM/yyyy HH:mm"),
                    f.Name,
                    $"{Math.Max(1, f.Length / 1024):N0} KB",
                    f.FullName))
                .ToList();
            _grid.DataSource = filas;
            _lblResumen.Text = $"{filas.Count} copia(s) en {_servicios.Paths.BackupsPath}";
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "listar las copias de seguridad");
        }
    }

    private async Task CrearAsync()
    {
        HabilitarAcciones(false);
        try
        {
            string ruta = await AsyncBackground.EjecutarAsync(() => _servicios.Backups.CrearAsync("manual"));
            if (IsDisposed)
            {
                return;
            }
            Refrescar();
            UiHelper.Informar(this, $"Copia creada:\n{Path.GetFileName(ruta)}");
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                UiHelper.MostrarError(this, ex, "crear la copia de seguridad");
            }
        }
        finally
        {
            HabilitarAcciones(true);
        }
    }

    private async Task RestaurarSeleccionadaAsync()
    {
        if (_grid.CurrentRow?.DataBoundItem is not FilaBackup fila)
        {
            UiHelper.Informar(this, "Seleccione una copia de seguridad.");
            return;
        }

        await RestaurarAsync(fila.Ruta);
    }

    private async Task RestaurarDesdeArchivoAsync()
    {
        using var dialogo = new OpenFileDialog
        {
            Title = "Elegir copia de seguridad",
            Filter = "Base de datos SQLite (*.db)|*.db|Todos los archivos (*.*)|*.*",
            InitialDirectory = _servicios.Paths.BackupsPath
        };
        if (dialogo.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        await RestaurarAsync(dialogo.FileName);
    }

    private async Task RestaurarAsync(string ruta)
    {
        if (!UiHelper.Confirmar(this,
                $"Se reemplazarán TODOS los datos actuales por los de:\n{Path.GetFileName(ruta)}\n\n" +
                "Antes se guardará una copia 'pre_restaurar' de la base actual.\n\n¿Restaurar la copia?",
                "Restaurar copia de seguridad"))
        {
            return;
        }

        HabilitarAcciones(false);
        try
        {
            await AsyncBackground.EjecutarAsync(() => _servicios.Backups.RestaurarAsync(ruta));
            Restaurado = true;
            if (IsDisposed)
            {
                return;
            }
            UiHelper.Informar(this, "La base de datos se restauró correctamente.");
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                UiHelper.MostrarError(this, ex, "restaurar la copia de seguridad");
                Refrescar();
            }
        }
        finally
        {
            HabilitarAcciones(true);
        }
    }

    private void AbrirCarpeta()
    {
        try
        {
            Directory.CreateDirectory(_servicios.Paths.BackupsPath);
            Process.Start(new ProcessStartInfo(_servicios.Paths.BackupsPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "abrir la carpeta de copias");
        }
    }

    private void HabilitarAcciones(bool habilitar)
    {
        if (IsDisposed)
        {
            return;
        }
        foreach (var boton in _acciones)
        {
            boton.Enabled = habilitar;
        }
        UseWaitCursor = !habilitar;
    }
}
