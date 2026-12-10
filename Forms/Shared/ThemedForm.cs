using MiFutbolC.Infrastructure;
using System.Runtime.InteropServices;

namespace MiFutbolC.Forms.Shared;

/// <summary>
/// Formulario base que asigna el icono institucional, el nombre de la
/// aplicación en la barra de título y aplica el tema activo.
/// </summary>
public class ThemedForm : Form
{
    private const int DwmUseImmersiveDarkMode = 20;

    private const int DwmUseImmersiveDarkModeAntiguo = 19;

    private const int DwmBorderColor = 34;

    private const int DwmCaptionColor = 35;

    private const int DwmTextColor = 36;

    private bool _temaSuscrito = true;

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd, int atributo, ref int valor, int tamanoValor);

    public ThemedForm()
    {
        AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;
        Icon = AppBrand.Icono;
        Tema.Cambio += AlCambiarTema;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        AplicarTituloTematico();
    }

    protected override void OnLoad(EventArgs e)
    {
        if (!Text.Contains(AppBrand.Nombre, StringComparison.OrdinalIgnoreCase))
        {
            Text = $"{AppBrand.Nombre} — {Text}";
        }

        base.OnLoad(e);
        AjustarAlEspacioDeTrabajo();
        Tema.Aplicar(this);
        AplicarTituloTematico();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        AjustarUbicacionEnPantalla();
        Tema.Aplicar(this);
        AplicarTituloTematico();
    }

    private void AjustarUbicacionEnPantalla()
    {
        try
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int x = Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width));
            int y = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height));
            if (x != Left || y != Top)
            {
                Location = new Point(x, y);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "ajustar la ubicación de la ventana");
        }
    }

    private void AlCambiarTema()
    {
        if (IsDisposed || Disposing)
        {
            return;
        }

        try
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() =>
                {
                    if (!IsDisposed)
                    {
                        Tema.Aplicar(this);
                        AplicarTituloTematico();
                    }
                }));
                return;
            }

            Tema.Aplicar(this);
            AplicarTituloTematico();
        }
        catch (ObjectDisposedException)
        {
            // El formulario se cerró mientras se cambiaba el tema.
        }
        catch (InvalidOperationException)
        {
            // El asa aún no existe; OnLoad aplicará el tema.
        }
    }

    private void AjustarAlEspacioDeTrabajo()
    {
        try
        {
            Control referencia = Owner as Control ?? this;
            Screen pantalla = Screen.FromControl(referencia);
            Rectangle area = pantalla.WorkingArea;

            int maxAncho = Math.Max(420, (int)(area.Width * 0.94));
            int maxAlto = Math.Max(360, (int)(area.Height * 0.94));

            int minAncho = Math.Min(MinimumSize.Width, maxAncho);
            int minAlto = Math.Min(MinimumSize.Height, maxAlto);
            if (MinimumSize.Width != minAncho || MinimumSize.Height != minAlto)
            {
                MinimumSize = new Size(minAncho, minAlto);
            }

            int ancho = Math.Min(Width, maxAncho);
            int alto = Math.Min(Height, maxAlto);
            if (ancho != Width || alto != Height)
            {
                Size = new Size(ancho, alto);
            }

            if (StartPosition == FormStartPosition.Manual)
            {
                int x = Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width));
                int y = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height));
                Location = new Point(x, y);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "ajustar la ventana al tamaño de pantalla");
        }
    }

    private void AplicarTituloTematico()
    {
        if (!IsHandleCreated)
        {
            return;
        }

        try
        {
            int oscuro = Tema.Oscuro ? 1 : 0;
            int resultado = DwmSetWindowAttribute(
                Handle, DwmUseImmersiveDarkMode, ref oscuro, sizeof(int));
            if (resultado != 0)
            {
                _ = DwmSetWindowAttribute(
                    Handle, DwmUseImmersiveDarkModeAntiguo, ref oscuro, sizeof(int));
            }

            int colorFondo = ColorRef(Tema.Superficie);
            int colorTexto = ColorRef(Tema.Texto);
            int colorBorde = ColorRef(Tema.Borde);
            _ = DwmSetWindowAttribute(Handle, DwmCaptionColor, ref colorFondo, sizeof(int));
            _ = DwmSetWindowAttribute(Handle, DwmTextColor, ref colorTexto, sizeof(int));
            _ = DwmSetWindowAttribute(Handle, DwmBorderColor, ref colorBorde, sizeof(int));
        }
        catch (DllNotFoundException)
        {
            // Windows anterior a Vista no admite DWM.
        }
        catch (EntryPointNotFoundException)
        {
            // La versión de Windows no admite esta personalización.
        }
    }

    private static int ColorRef(Color color)
        => color.R | (color.G << 8) | (color.B << 16);

    protected override void Dispose(bool disposing)
    {
        if (disposing && _temaSuscrito)
        {
            _temaSuscrito = false;
            Tema.Cambio -= AlCambiarTema;
        }

        base.Dispose(disposing);
    }
}