using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;
using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace MiFutbolC.Forms.Tutorial;

/// <summary>
/// Tutorial de 7 pasos (tutorial.c de MiFutbolC, opción 21). Al terminar guarda
/// settings.tutorial_completed; los puntos de arriba permiten saltar a un paso.
/// </summary>
public sealed class TutorialForm : ThemedForm
{
    public sealed record Paso(string Titulo, string Texto);

    public static readonly IReadOnlyList<Paso> Pasos =
    [
        new("Bienvenida",
            "MiFutbolC# registra su vida futbolera: camisetas, canchas, botines, partidos y lesiones, " +
            "con estadísticas, logros y finanzas. Funciona como MiFutbolC y MiFutbolR, pero con ventanas y gráficos.\n\n" +
            "Los datos se guardan en su equipo, en una base SQLite propia."),
        new("Panel y menú numerado",
            "El panel principal resume el mes, los resultados y su rendimiento.\n\n" +
            "El menú lateral usa los mismos números que MiFutbolC: escriba el número para abrir el módulo " +
            "(por ejemplo 6 para Partidos o 18 para Récords). F5 actualiza el panel y Esc cierra cualquier ventana."),
        new("Catálogos: camisetas, canchas y botines",
            "Antes del primer partido cree al menos una cancha (3) y una camiseta (2). Los botines (4) son opcionales.\n\n" +
            "Lo que ya no use se puede desactivar sin perder el historial."),
        new("Partidos",
            "En Partidos (6) registre cada encuentro: amistoso, torneo o entrenamiento, con goles, asistencias, " +
            "resultado, rendimiento de 1 a 10, clima y precio.\n\n" +
            "La franja horaria y la diferencia de gol se calculan solas."),
        new("Lesiones y calendario",
            "En Lesiones (7) anote cada lesión y avance su estado hasta la recuperación.\n\n" +
            "El Calendario (1) muestra partidos y lesiones día por día; doble clic abre el partido."),
        new("Estadísticas, logros y récords",
            "Estadísticas (8) muestra gráficos por mes, cancha, camiseta y clima, y compara sus últimos partidos con su promedio.\n\n" +
            "Logros (9) y Récords y Rankings (18) celebran sus mejores marcas."),
        new("Sus datos",
            "Cada inicio guarda una copia de seguridad del día. Desde Archivo > Copias de seguridad puede crear o restaurar copias.\n\n" +
            "En Ajustes (24) elija el tema y exporte todo a JSON; Sincronización conecta con MiFutbolServidor.")
    ];

    private readonly AppServices _servicios;

    private readonly Label _lblTitulo = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI Semibold", 17f),
        Padding = new Padding(24, 8, 24, 0),
        Tag = RolTema.Texto
    };

    private readonly Label _lblTexto = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 11f),
        Padding = new Padding(24, 6, 24, 6),
        Tag = RolTema.Texto
    };

    private readonly IndicadorPasos _indicador;

    private readonly Button _btnAnterior = UiHelper.Boton("◀ Anterior");

    private readonly Button _btnSiguiente = UiHelper.Boton("Siguiente ▶", primario: true);

    private int _paso;

    public TutorialForm(AppServices servicios, int pasoInicial = 0)
    {
        _servicios = servicios;
        Text = "Tutorial";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(620, 420);
        ClientSize = new Size(760, 480);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);
        KeyPreview = true;

        _indicador = new IndicadorPasos(Pasos.Count, IrA) { Dock = DockStyle.Fill, Height = 56 };
        _btnAnterior.Click += (_, _) => IrA(_paso - 1);
        _btnSiguiente.Click += async (_, _) =>
        {
            if (_paso < Pasos.Count - 1)
            {
                IrA(_paso + 1);
            }
            else
            {
                await FinalizarAsync();
            }
        };
        var btnCerrar = UiHelper.Boton("Cerrar");
        btnCerrar.DialogResult = DialogResult.Cancel;
        CancelButton = btnCerrar;

        var tarjeta = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(18, 4, 18, 8),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        tarjeta.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        tarjeta.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tarjeta.Controls.Add(_lblTitulo, 0, 0);
        tarjeta.Controls.Add(_lblTexto, 0, 1);

        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(AppBrand.CrearEncabezado("Tutorial: primeros pasos", 62, 34, 14f), 0, 0);
        raiz.Controls.Add(_indicador, 0, 1);
        raiz.Controls.Add(tarjeta, 0, 2);
        raiz.Controls.Add(UiHelper.PanelAcciones(new Label(), _btnSiguiente, _btnAnterior, btnCerrar), 0, 3);
        Controls.Add(raiz);

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Right) { IrA(_paso + 1); e.Handled = true; }
            else if (e.KeyCode == Keys.Left) { IrA(_paso - 1); e.Handled = true; }
        };
        IrA(pasoInicial);
    }

    public int PasoActual => _paso;

    private void IrA(int paso)
    {
        _paso = Math.Clamp(paso, 0, Pasos.Count - 1);
        Paso p = Pasos[_paso];
        _lblTitulo.Text = $"{_paso + 1}. {p.Titulo}";
        _lblTexto.Text = p.Texto;
        _btnAnterior.Enabled = _paso > 0;
        _btnSiguiente.Text = _paso == Pasos.Count - 1 ? "Finalizar ✓" : "Siguiente ▶";
        _indicador.Actual = _paso;
        AccessibleDescription = $"Paso {_paso + 1} de {Pasos.Count}: {p.Titulo}";
    }

    private async Task FinalizarAsync()
    {
        try
        {
            await AsyncBackground.EjecutarAsync(() => _servicios.Settings.MarcarTutorialAsync(true));
        }
        catch (Exception ex)
        {
            Log.Error(ex, "guardar la marca del tutorial");
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    /// <summary>Puntos numerados unidos por una línea; el actual y los vistos van en acento.</summary>
    private sealed class IndicadorPasos : Control
    {
        private readonly int _total;

        private readonly Action<int> _ir;

        private int _actual;

        public IndicadorPasos(int total, Action<int> ir)
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            _total = total;
            _ir = ir;
            Font = new Font("Segoe UI Semibold", 9f);
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.ProgressBar;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Actual
        {
            get => _actual;
            set
            {
                _actual = value;
                AccessibleName = $"Paso {value + 1} de {_total}";
                Invalidate();
            }
        }

        private PointF Centro(int i)
        {
            float margen = 40;
            float paso = (Width - 2 * margen) / Math.Max(1, _total - 1);
            return new PointF(margen + i * paso, Height / 2f);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Tema.Fondo);
            g.DrawLine(Tema.Lapiz(Tema.Borde, 2f), Centro(0), Centro(_total - 1));
            g.DrawLine(Tema.Lapiz(Tema.Acento, 3f), Centro(0), Centro(_actual));
            using var centrado = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            for (int i = 0; i < _total; i++)
            {
                PointF c = Centro(i);
                float r = i == _actual ? 15 : 12;
                var circulo = new RectangleF(c.X - r, c.Y - r, 2 * r, 2 * r);
                bool visto = i <= _actual;
                g.FillEllipse(Tema.Pincel(visto ? Tema.Acento : Tema.Superficie), circulo);
                g.DrawEllipse(Tema.Lapiz(visto ? Tema.Acento : Tema.Borde, 2f), circulo);
                g.DrawString((i + 1).ToString(), Font, Tema.Pincel(visto ? Tema.TextoSobreAcento : Tema.TextoSecundario), circulo, centrado);
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            for (int i = 0; i < _total; i++)
            {
                PointF c = Centro(i);
                if (Math.Abs(e.X - c.X) <= 18 && Math.Abs(e.Y - c.Y) <= 18)
                {
                    _ir(i);
                    return;
                }
            }
        }
    }
}
