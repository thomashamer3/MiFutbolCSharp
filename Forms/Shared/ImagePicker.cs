using MiFutbolC.Infrastructure;
using System.ComponentModel;
using System.Diagnostics;

namespace MiFutbolC.Forms.Shared;

public sealed class ImagePicker : UserControl
{
    /// <summary>
    /// Formats GDI+ can decode, so every image picked here also gets a thumbnail in the lists.
    /// WebP and HEIC are left out on purpose: System.Drawing cannot read them.
    /// </summary>
    public const string FiltroImagenes = "Imágenes|*.jpg;*.jpeg;*.png;*.bmp;*.gif|Todos los archivos|*.*";

    private readonly TextBox _txtRuta;

    private readonly Button _btnSeleccionar;

    private readonly Button _btnVer;

    private readonly Button _btnQuitar;

    public ImagePicker()
    {
        Height = 38;
        MinimumSize = new Size(0, 38);

        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            AutoSize = true,
            Margin = new Padding(0)
        };
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tabla.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _txtRuta = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(3, 4, 6, 4)
        };

        _btnSeleccionar = UiHelper.Boton("Seleccionar...");
        _btnVer = UiHelper.Boton("Ver");
        _btnQuitar = UiHelper.Boton("Quitar");

        var acciones = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0)
        };
        acciones.Controls.Add(_btnSeleccionar);
        acciones.Controls.Add(_btnVer);
        acciones.Controls.Add(_btnQuitar);

        tabla.Controls.Add(_txtRuta, 0, 0);
        tabla.Controls.Add(acciones, 1, 0);
        Controls.Add(tabla);

        _btnSeleccionar.Click += async (_, _) =>
        {
            using var dialogo = new OpenFileDialog
            {
                Title = "Seleccionar imagen",
                Filter = FiltroImagenes
            };
            if (dialogo.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                UseWaitCursor = true;
                Ruta = await ImageStorage.CopiarImagenAsync(dialogo.FileName);
            }
            catch (Exception ex)
            {
                UiHelper.MostrarError(this, ex, "copiar la imagen");
            }
            finally
            {
                UseWaitCursor = false;
            }
        };

        _btnVer.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(Ruta) || !File.Exists(Ruta))
            {
                UiHelper.Informar(this, "No hay una imagen válida seleccionada.");
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(Ruta) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                UiHelper.MostrarError(this, ex, "abrir la imagen");
            }
        };

        _btnQuitar.Click += (_, _) => Ruta = "";
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Ruta
    {
        get => _txtRuta.Text;
        set => _txtRuta.Text = value ?? "";
    }
}