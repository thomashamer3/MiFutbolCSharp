using System.Drawing.Drawing2D;
using MiFutbolC.Domain.Enums;
using MiFutbolC.Domain.ViewModels;
using MiFutbolC.Forms.Shared;

namespace MiFutbolC.Forms.Calendario;

/// <summary>
/// Cuadrícula mensual (lunes a domingo × 6 semanas) dibujada con GDI+ que
/// marca partidos por resultado, goles y lesiones de cada día.
/// </summary>
public sealed class CalendarioMes : Control
{
    private static readonly string[] Cabecera = ["Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom"];

    private Dictionary<DateTime, List<PartidoListItem>> _partidos = [];

    private Dictionary<DateTime, List<LesionListItem>> _lesiones = [];

    private Font? _fuenteNumero;

    private Font? _fuenteChip;

    private float _tamanoFuentes;

    public CalendarioMes()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        DoubleBuffered = true;
        ResizeRedraw = true;
        TabStop = true;
        AccessibleRole = AccessibleRole.Table;
        Seleccionado = DateTime.Today;
        Mes = new DateTime(Seleccionado.Year, Seleccionado.Month, 1);
        ActualizarAccesibilidad();
        Tema.Cambio += AlCambiarTema;
    }

    /// <summary>Se cambió el día seleccionado (clic, teclado o código).</summary>
    public event EventHandler? DiaSeleccionado;

    /// <summary>Doble clic o Enter sobre el día seleccionado.</summary>
    public event EventHandler? DiaActivado;

    /// <summary>La selección pasó a otro mes: hay que recargar los datos.</summary>
    public event EventHandler? MesCambiado;

    /// <summary>Primer día del mes visible.</summary>
    public DateTime Mes { get; private set; }

    public DateTime Seleccionado { get; private set; }

    public IReadOnlyList<PartidoListItem> PartidosDe(DateTime dia)
        => _partidos.TryGetValue(dia.Date, out var lista) ? lista : [];

    public IReadOnlyList<LesionListItem> LesionesDe(DateTime dia)
        => _lesiones.TryGetValue(dia.Date, out var lista) ? lista : [];

    public void EstablecerDatos(IEnumerable<PartidoListItem> partidos, IEnumerable<LesionListItem> lesiones)
    {
        _partidos = CalendarioModelo.AgruparPorDia(partidos, p => p.FechaHora);
        _lesiones = CalendarioModelo.AgruparPorDia(lesiones, l => l.Fecha);
        ActualizarAccesibilidad();
        Invalidate();
    }

    /// <summary>Selecciona un día; si es de otro mes, cambia el mes visible.</summary>
    public void Seleccionar(DateTime dia)
    {
        dia = dia.Date;
        bool otroMes = dia.Year != Mes.Year || dia.Month != Mes.Month;
        bool cambio = dia != Seleccionado;
        Seleccionado = dia;
        if (otroMes)
        {
            Mes = new DateTime(dia.Year, dia.Month, 1);
            MesCambiado?.Invoke(this, EventArgs.Empty);
        }
        if (cambio || otroMes)
        {
            ActualizarAccesibilidad();
            Invalidate();
            DiaSeleccionado?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) switch
    {
        Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Enter => true,
        _ => base.IsInputKey(keyData)
    };

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        DateTime? destino = e.KeyCode switch
        {
            Keys.Left => Seleccionado.AddDays(-1),
            Keys.Right => Seleccionado.AddDays(1),
            Keys.Up => Seleccionado.AddDays(-7),
            Keys.Down => Seleccionado.AddDays(7),
            Keys.PageUp => Seleccionado.AddMonths(-1),
            Keys.PageDown => Seleccionado.AddMonths(1),
            _ => null
        };
        if (destino is DateTime dia)
        {
            Seleccionar(dia);
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Enter)
        {
            DiaActivado?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button == MouseButtons.Left && DiaEn(e.Location) is DateTime dia)
        {
            Seleccionar(dia);
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button == MouseButtons.Left && DiaEn(e.Location) == Seleccionado)
        {
            DiaActivado?.Invoke(this, EventArgs.Empty);
        }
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

    private float AltoCabecera => Math.Max(24f, Font.Height + 10f);

    private RectangleF Celda(int indice)
    {
        float ancho = ClientSize.Width / 7f;
        float alto = Math.Max(1f, (ClientSize.Height - AltoCabecera) / CalendarioModelo.Semanas);
        return new RectangleF(indice % 7 * ancho, AltoCabecera + indice / 7 * alto, ancho, alto);
    }

    private DateTime? DiaEn(Point punto)
    {
        if (punto.Y < AltoCabecera || ClientSize.Width <= 0)
        {
            return null;
        }
        for (int i = 0; i < CalendarioModelo.DiasVisibles; i++)
        {
            if (Celda(i).Contains(punto))
            {
                return CalendarioModelo.PrimerDiaVisible(Mes).AddDays(i);
            }
        }
        return null;
    }

    private void AsegurarFuentes(float altoCelda)
    {
        // Fuentes proporcionales a la celda; solo se recrean si cambia el tamaño.
        float tamano = Math.Clamp(altoCelda / 6.5f, 7.5f, 15f);
        if (_fuenteNumero is not null && Math.Abs(tamano - _tamanoFuentes) < 0.25f)
        {
            return;
        }
        _fuenteNumero?.Dispose();
        _fuenteChip?.Dispose();
        _tamanoFuentes = tamano;
        _fuenteNumero = new Font("Segoe UI Semibold", tamano, GraphicsUnit.Point);
        _fuenteChip = new Font("Segoe UI", Math.Max(7f, tamano * 0.78f), GraphicsUnit.Point);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Tema.Superficie);
        if (ClientSize.Width < 7 || ClientSize.Height <= AltoCabecera)
        {
            return;
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        var cabecera = new RectangleF(0, 0, ClientSize.Width, AltoCabecera);
        g.FillRectangle(Tema.Pincel(Tema.SuperficieAlterna), cabecera);
        using (var centrado = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            for (int c = 0; c < 7; c++)
            {
                RectangleF celda = Celda(c);
                g.DrawString(Cabecera[c], Font, Tema.Pincel(Tema.TextoSecundario),
                    new RectangleF(celda.X, 0, celda.Width, AltoCabecera), centrado);
            }
        }

        AsegurarFuentes(Celda(0).Height);
        DateTime inicio = CalendarioModelo.PrimerDiaVisible(Mes);
        for (int i = 0; i < CalendarioModelo.DiasVisibles; i++)
        {
            DibujarDia(g, Celda(i), inicio.AddDays(i));
        }
    }

    private void DibujarDia(Graphics g, RectangleF r, DateTime dia)
    {
        bool delMes = dia.Month == Mes.Month && dia.Year == Mes.Year;
        bool seleccionado = dia == Seleccionado;
        Color fondo = seleccionado ? Tema.Seleccion
            : delMes ? Tema.Superficie
            : Tema.Mezclar(Tema.Superficie, Tema.Fondo, 0.6);
        g.FillRectangle(Tema.Pincel(fondo), r);
        g.DrawRectangle(Tema.Lapiz(Tema.Borde), r.X, r.Y, r.Width, r.Height);

        Color texto = delMes ? Tema.Texto : Tema.Mezclar(Tema.TextoSecundario, fondo, 0.35);
        float margen = Math.Max(3f, r.Width * 0.05f);
        g.DrawString(dia.Day.ToString(), _fuenteNumero!, Tema.Pincel(texto), r.X + margen, r.Y + margen * 0.6f);

        if (dia == DateTime.Today)
        {
            g.DrawRectangle(Tema.Lapiz(Tema.Acento, 2.5f), r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4);
        }

        IReadOnlyList<LesionListItem> lesiones = LesionesDe(dia);
        if (lesiones.Count > 0)
        {
            // Marca de esquina en Peligro; con varias lesiones se indica el número.
            float lado = Math.Clamp(r.Height * 0.22f, 8f, 18f);
            PointF[] esquina = [new(r.Right - lado - 1, r.Y + 1), new(r.Right - 1, r.Y + 1), new(r.Right - 1, r.Y + lado + 1)];
            g.FillPolygon(Tema.Pincel(Tema.Peligro), esquina);
            if (lesiones.Count > 1)
            {
                string n = lesiones.Count.ToString();
                SizeF tam = g.MeasureString(n, _fuenteChip!);
                g.DrawString(n, _fuenteChip!, Tema.Pincel(Tema.Peligro), r.Right - lado - tam.Width - 1, r.Y + 1);
            }
        }

        IReadOnlyList<PartidoListItem> partidos = PartidosDe(dia);
        if (partidos.Count > 0)
        {
            DibujarPartidos(g, r, margen, partidos, delMes ? Tema.Texto : texto);
        }

        if (seleccionado && Focused && ShowFocusCues)
        {
            ControlPaint.DrawFocusRectangle(g, Rectangle.Round(RectangleF.Inflate(r, -4, -4)), texto, fondo);
        }
    }

    private void DibujarPartidos(Graphics g, RectangleF r, float margen, IReadOnlyList<PartidoListItem> partidos, Color texto)
    {
        float altoLinea = _fuenteChip!.GetHeight(g) + 1f;
        float y = r.Y + margen * 0.6f + _fuenteNumero!.GetHeight(g) + 2f;
        int lineas = Math.Max(1, (int)((r.Bottom - 2f - y) / altoLinea));
        float punto = Math.Max(5f, altoLinea * 0.55f);

        for (int i = 0; i < partidos.Count; i++)
        {
            float x = r.X + margen;
            if (i == lineas - 1 && partidos.Count > lineas)
            {
                g.DrawString($"+{partidos.Count - i}", _fuenteChip, Tema.Pincel(texto), x, y);
                return;
            }

            PartidoListItem p = partidos[i];
            g.FillEllipse(Tema.Pincel(ColorResultado(p.Resultado)), x, y + (altoLinea - punto) / 2f, punto, punto);
            if (p.Goles > 0 && r.Width > punto + margen * 3)
            {
                g.DrawString($"⚽{p.Goles}", _fuenteChip, Tema.Pincel(texto), x + punto + 2f, y);
            }
            y += altoLinea;
        }
    }

    public static Color ColorResultado(ResultadoPartido resultado) => resultado switch
    {
        ResultadoPartido.Victoria => Tema.Exito,
        ResultadoPartido.Derrota => Tema.Peligro,
        ResultadoPartido.Empate => Tema.TextoSecundario,
        _ => Tema.Acento
    };

    private void ActualizarAccesibilidad()
    {
        AccessibleName = $"Calendario de {CalendarioModelo.TituloMes(Mes)}, {CalendarioModelo.TituloDia(Seleccionado)}";
        AccessibleDescription = CalendarioModelo.DescribirDia(
            Seleccionado, PartidosDe(Seleccionado).ToList(), LesionesDe(Seleccionado).ToList());
        if (IsHandleCreated)
        {
            AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
            AccessibilityNotifyClients(AccessibleEvents.DescriptionChange, -1);
        }
    }

    private void AlCambiarTema()
    {
        if (IsHandleCreated && !IsDisposed)
        {
            BeginInvoke(new Action(Invalidate));
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Tema.Cambio -= AlCambiarTema;
            _fuenteNumero?.Dispose();
            _fuenteChip?.Dispose();
        }
        base.Dispose(disposing);
    }
}
