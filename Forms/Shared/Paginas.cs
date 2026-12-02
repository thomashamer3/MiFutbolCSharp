namespace MiFutbolC.Forms.Shared;

/// <summary>Piezas de diseño repetidas en los formularios con pestañas, tarjetas y gráficos.</summary>
public static class Paginas
{
    /// <summary>Apila controles en una columna; las filas que no son AutoSize ocupan todo su espacio.</summary>
    public static TableLayoutPanel Columna(params (Control Control, SizeType Tipo, float Alto)[] filas)
    {
        var tabla = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = filas.Length,
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        foreach (var (control, tipo, alto) in filas)
        {
            tabla.RowStyles.Add(new RowStyle(tipo, alto));
            if (tipo != SizeType.AutoSize)
            {
                control.Dock = DockStyle.Fill;
            }
            tabla.Controls.Add(control);
        }
        return tabla;
    }

    public static TabPage Pagina(string titulo, Control contenido)
    {
        TabPage pagina = UiHelper.Pagina(titulo);
        pagina.BackColor = Tema.Fondo;
        pagina.Tag = RolTema.Fondo;
        contenido.Dock = DockStyle.Fill;
        pagina.Controls.Add(contenido);
        return pagina;
    }

    public static FlowLayoutPanel Barra(params Control[] controles)
    {
        var barra = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Padding = new Padding(8, 6, 8, 2),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        barra.Controls.AddRange(controles);
        return barra;
    }

    /// <summary>Fila de tarjetas arriba y cuatro paneles en 2×2 debajo.</summary>
    public static TableLayoutPanel Tablero(TarjetaKpi[] tarjetas, params Control[] paneles)
    {
        var fila = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Padding = new Padding(8, 8, 8, 0),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        fila.Controls.AddRange(tarjetas);
        foreach (TarjetaKpi tarjeta in tarjetas)
        {
            tarjeta.Width = 166;
        }

        var cuadricula = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(8),
            BackColor = Tema.Fondo,
            Tag = RolTema.Fondo
        };
        for (int i = 0; i < 2; i++)
        {
            cuadricula.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            cuadricula.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        }
        foreach (Control panel in paneles)
        {
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(8);
            cuadricula.Controls.Add(panel);
        }

        return Columna((fila, SizeType.AutoSize, 0), (cuadricula, SizeType.Percent, 100));
    }

    public static TextBox TextoLectura() => new()
    {
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Font = new Font("Segoe UI", 9.5f),
        Tag = RolTema.Campo
    };
}
