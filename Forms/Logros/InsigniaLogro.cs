using MiFutbolC.Domain.Logros;
using MiFutbolC.Forms.Shared;
using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace MiFutbolC.Forms.Logros;

/// <summary>
/// Insignia de un logro dibujada a mano: medalla con el color del estado,
/// nombre, descripción y barra de progreso. Es un control liviano (sin hijos)
/// para que una cuadrícula de ~130 insignias se mantenga fluida.
/// </summary>
internal sealed class InsigniaLogro : Control
{
    private static readonly Font FuenteNombre = new("Segoe UI Semibold", 9.5f);

    private static readonly Font FuenteDescripcion = new("Segoe UI", 8.5f);

    private static readonly Font FuenteMedalla = new("Segoe UI", 18f, FontStyle.Bold);

    private LogroCalculado? _logro;

    public InsigniaLogro()
    {
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable,
            true);
        Size = new Size(262, 100);
        Margin = new Padding(6);
        TabStop = true;
        AccessibleRole = AccessibleRole.StaticText;
        Tema.Cambio += Invalidate;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public LogroCalculado? Logro
    {
        get => _logro;
        set
        {
            _logro = value;
            if (value is not null)
            {
                AccessibleName = $"{value.Definicion.Nombre}: {EstadoTexto(value.Estado)}";
                AccessibleDescription = $"{value.Definicion.Descripcion}. Progreso {value.ProgresoTexto} (valor actual {value.ValorTexto}).";
            }
            Invalidate();
        }
    }

    public static string EstadoTexto(EstadoLogro estado) => estado switch
    {
        EstadoLogro.Completado => "Completado",
        EstadoLogro.EnProgreso => "En progreso",
        _ => "No iniciado"
    };

    public static Color ColorEstado(EstadoLogro estado) => estado switch
    {
        EstadoLogro.Completado => Tema.Exito,
        EstadoLogro.EnProgreso => Tema.Acento,
        _ => Tema.TextoSecundario
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Parent?.BackColor ?? Tema.Fondo);
        if (_logro is null)
        {
            return;
        }

        Color color = ColorEstado(_logro.Estado);
        bool completado = _logro.Estado == EstadoLogro.Completado;
        using (var ruta = TarjetaKpi.Redondeado(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10))
        {
            g.FillPath(Tema.Pincel(completado ? Tema.Mezclar(Tema.Superficie, color, Tema.Oscuro ? 0.12 : 0.06) : Tema.Superficie), ruta);
            g.DrawPath(Tema.Lapiz(Focused ? Tema.Acento : completado ? color : Tema.Borde, Focused ? 2f : 1f), ruta);
        }

        // Medalla: disco relleno si está completado, anillo de progreso si no.
        var medalla = new RectangleF(12, 14, 48, 48);
        string simbolo;
        if (completado)
        {
            g.FillEllipse(Tema.Pincel(color), medalla);
            g.DrawEllipse(Tema.Lapiz(Tema.Mezclar(color, Tema.Superficie, 0.45), 3f), RectangleF.Inflate(medalla, -5, -5));
            simbolo = "✓";
        }
        else
        {
            g.FillEllipse(Tema.Pincel(Tema.SuperficieAlterna), medalla);
            g.DrawEllipse(Tema.Lapiz(Tema.Borde, 4f), RectangleF.Inflate(medalla, -2, -2));
            if (_logro.Fraccion > 0)
            {
                g.DrawArc(Tema.Lapiz(color, 4f), RectangleF.Inflate(medalla, -2, -2), -90, (float)(360 * _logro.Fraccion));
            }
            simbolo = _logro.Fraccion > 0 ? $"{Math.Floor(_logro.Fraccion * 100)}%" : "—";
        }

        using var centrado = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        Font fuenteSimbolo = completado ? FuenteMedalla : FuenteDescripcion;
        g.DrawString(simbolo, fuenteSimbolo, Tema.Pincel(completado ? Tema.TextoSobreAcento : Tema.TextoSecundario), medalla, centrado);

        float x = 72, ancho = Width - x - 10;
        using var recorte = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        g.DrawString(_logro.Definicion.Nombre, FuenteNombre, Tema.Pincel(Tema.Texto), new RectangleF(x, 10, ancho, 20), recorte);
        using var parrafo = new StringFormat { Trimming = StringTrimming.EllipsisWord };
        g.DrawString(_logro.Definicion.Descripcion, FuenteDescripcion, Tema.Pincel(Tema.TextoSecundario),
            new RectangleF(x, 30, ancho, 32), parrafo);

        // Barra de progreso con el texto "12/25" a la derecha.
        string texto = _logro.ProgresoTexto;
        SizeF medida = g.MeasureString(texto, FuenteDescripcion);
        float anchoBarra = Math.Max(20, ancho - medida.Width - 6);
        var barra = new RectangleF(x, Height - 24, anchoBarra, 8);
        using (var fondoBarra = TarjetaKpi.Redondeado(barra, 4))
        {
            g.FillPath(Tema.Pincel(Tema.SuperficieAlterna), fondoBarra);
        }
        if (_logro.Fraccion > 0)
        {
            using var relleno = TarjetaKpi.Redondeado(barra with { Width = Math.Max(8, (float)(barra.Width * _logro.Fraccion)) }, 4);
            g.FillPath(Tema.Pincel(color), relleno);
        }
        g.DrawString(texto, FuenteDescripcion, Tema.Pincel(Tema.TextoSecundario), x + anchoBarra + 4, Height - 29);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Tema.Cambio -= Invalidate;
        }

        base.Dispose(disposing);
    }
}
