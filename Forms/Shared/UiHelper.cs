using MiFutbolC.Domain.Enums;
using MiFutbolC.Infrastructure;
using System.Reflection;

namespace MiFutbolC.Forms.Shared;

public sealed record FiltroOpcion<T>(T? Valor, string Texto) where T : struct
{
    public override string ToString() => Texto;
}

public sealed record OpcionEntidad(long? Id, string Texto)
{
    public override string ToString() => Texto;
}

public static class UiHelper
{
    public static Color ColorFondo => Tema.Fondo;

    public static Color ColorPrimario => Tema.Acento;

    public static Color ColorBorde => Tema.Borde;

    public static DataGridView CrearGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AutoGenerateColumns = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            VirtualMode = true,
            BackgroundColor = Tema.Superficie,
            BorderStyle = BorderStyle.None,
            GridColor = Tema.Borde,
            EnableHeadersVisualStyles = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            Tag = RolTema.Superficie
        };

        typeof(DataGridView)
            .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(grid, true);
        grid.ColumnHeadersDefaultCellStyle.BackColor = Tema.SuperficieAlterna;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Tema.Texto;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9f);
        grid.ColumnHeadersHeight = 32;
        grid.DefaultCellStyle.Font = new Font("Segoe UI", 9f);
        grid.DefaultCellStyle.SelectionBackColor = Tema.Seleccion;
        grid.DefaultCellStyle.SelectionForeColor = Tema.Texto;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Tema.SuperficieAlterna;
        return grid;
    }

    public static void AgregarColumna(
        DataGridView grid, string property, string header, int fillWeight = 100, string? format = null)
    {
        var col = new DataGridViewTextBoxColumn
        {
            DataPropertyName = property,
            HeaderText = header,
            FillWeight = fillWeight,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        if (!string.IsNullOrWhiteSpace(format))
        {
            col.DefaultCellStyle.Format = format;
        }
        grid.Columns.Add(col);
    }

    public const int LadoMiniatura = 48;

    /// <summary>
    /// Adds a fixed-width column that shows a thumbnail of the image whose path is in
    /// <paramref name="property"/>; rows grow to fit it and empty paths show a blank cell.
    /// </summary>
    public static void AgregarColumnaImagen(DataGridView grid, string property, string header = "Imagen")
    {
        var col = new DataGridViewImageColumn
        {
            DataPropertyName = property,
            HeaderText = header,
            ImageLayout = DataGridViewImageCellLayout.Zoom,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            Width = LadoMiniatura + 16,
            Resizable = DataGridViewTriState.False,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        col.DefaultCellStyle.NullValue = null;
        col.DefaultCellStyle.Padding = new Padding(2);
        grid.Columns.Add(col);
        grid.RowTemplate.Height = Math.Max(grid.RowTemplate.Height, LadoMiniatura + 6);
    }

    public static Label Etiqueta(string texto) => new()
    {
        Text = texto,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(3, 7, 8, 7),
        Font = new Font("Segoe UI", 9f),
        Tag = RolTema.Texto
    };

    public static FlowLayoutPanel CampoFiltro(string etiqueta, Control control)
    {
        var panel = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0),
            Padding = new Padding(0),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        panel.Controls.Add(new Label
        {
            Text = etiqueta,
            AutoSize = true,
            Margin = new Padding(3, 8, 3, 4),
            Tag = RolTema.Texto
        });
        control.Dock = DockStyle.None;
        control.Margin = new Padding(3, 4, 12, 4);
        panel.Controls.Add(control);
        return panel;
    }

    public static TextBox Texto(bool multiline = false, int maxLength = 0) => new()
    {
        Dock = DockStyle.Fill,
        Multiline = multiline,
        Height = multiline ? 64 : 24,
        MaxLength = maxLength > 0 ? maxLength : 32767,
        Font = new Font("Segoe UI", 9f),
        Margin = new Padding(3, 4, 3, 4),
        Tag = RolTema.Campo
    };

    public static NumericUpDown Numero(int min, int max, int valor = 0)
    {
        return new NumericUpDown
        {
            Minimum = min,
            Maximum = max,
            Value = Math.Clamp(valor, min, max),
            Dock = DockStyle.Left,
            Width = 96,
            ThousandsSeparator = false,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(3, 4, 3, 4),
            Tag = RolTema.Campo
        };
    }

    public static NumericUpDown Dinero(decimal valor = 0)
    {
        return new NumericUpDown
        {
            Minimum = 0,
            Maximum = 21_000_000,
            DecimalPlaces = 2,
            Increment = 100,
            Value = Math.Clamp(valor, 0, 21_000_000),
            Dock = DockStyle.Left,
            Width = 140,
            ThousandsSeparator = true,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(3, 4, 3, 4),
            Tag = RolTema.Campo
        };
    }

    public static ComboBox Combo(bool dropDownList = true) => new TemaComboBox
    {
        Dock = DockStyle.Fill,
        DropDownStyle = dropDownList ? ComboBoxStyle.DropDownList : ComboBoxStyle.DropDown,
        Font = new Font("Segoe UI", 9f),
        Margin = new Padding(3, 4, 3, 4),
        Tag = RolTema.Campo
    };

    public static CheckBox Check(string texto) => new()
    {
        Text = texto,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Font = new Font("Segoe UI", 9f),
        Margin = new Padding(3, 6, 3, 6),
        Tag = RolTema.Texto
    };

    public static Button Boton(string texto, bool primario = false)
    {
        var b = new Button
        {
            Text = texto,
            AutoSize = true,
            MinimumSize = new Size(92, 32),
            Padding = new Padding(8, 2, 8, 2),
            UseVisualStyleBackColor = false,
            Font = new Font("Segoe UI Semibold", 9f),
            Margin = new Padding(4),
            FlatStyle = FlatStyle.Flat,
            Tag = primario ? RolTema.BotonPrimario : RolTema.BotonSecundario
        };
        b.FlatAppearance.BorderSize = 1;
        if (primario)
        {
            b.BackColor = Tema.Acento;
            b.ForeColor = Tema.TextoSobreAcento;
            b.FlatAppearance.BorderColor = Tema.AcentoHover;
            b.FlatAppearance.MouseOverBackColor = Tema.AcentoHover;
        }
        else
        {
            b.BackColor = Tema.SuperficieAlterna;
            b.ForeColor = Tema.Texto;
            b.FlatAppearance.BorderColor = Tema.Borde;
        }
        return b;
    }

    public static TableLayoutPanel Tabla(int columnas = 2, bool contenidoDesplazable = false)
    {
        var tabla = new TableLayoutPanel
        {
            Dock = contenidoDesplazable ? DockStyle.Top : DockStyle.Fill,
            ColumnCount = columnas,
            AutoScroll = !contenidoDesplazable,
            AutoSize = contenidoDesplazable,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(14, 10, 14, 10),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        for (int i = 0; i < columnas; i++)
        {
            tabla.ColumnStyles.Add(new ColumnStyle(
                i % 2 == 0 ? SizeType.Absolute : SizeType.Percent,
                i % 2 == 0 ? 190 : 100));
        }
        return tabla;
    }

    public static Label AgregarFila(
        TableLayoutPanel tabla,
        string etiqueta,
        Control control,
        string? ayuda = null,
        bool obligatorio = false)
    {
        if (tabla.RowCount == 0)
        {
            tabla.RowCount = 1;
            tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        }

        int fila = tabla.RowCount - 1;
        tabla.RowCount++;
        tabla.RowStyles.Insert(fila, new RowStyle(SizeType.AutoSize));

        string textoEtiqueta = obligatorio && !etiqueta.TrimEnd().EndsWith('*')
            ? $"{etiqueta.TrimEnd()} *"
            : etiqueta;
        var lbl = Etiqueta(textoEtiqueta);
        lbl.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        if (obligatorio)
        {
            lbl.AccessibleDescription = "Campo obligatorio";
        }
        tabla.Controls.Add(lbl, 0, fila);

        if (string.IsNullOrWhiteSpace(ayuda))
        {
            if (control is CheckBox or RadioButton)
            {
                control.Dock = DockStyle.None;
                control.Anchor = AnchorStyles.Left;
            }
            else if (control.Dock == DockStyle.None)
            {
                control.Dock = DockStyle.Fill;
            }

            tabla.Controls.Add(control, 1, fila);
        }
        else
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Tema.Superficie,
                Tag = RolTema.Superficie
            };
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Igual que sin ayuda: un control con ancho propio (p. ej. Numero, Dock.Left) lo conserva.
            if (control.Dock == DockStyle.None)
            {
                control.Dock = DockStyle.Fill;
            }

            var lblAyuda = new Label
            {
                Text = ayuda,
                AutoSize = true,
                ForeColor = Tema.TextoSecundario,
                Font = new Font("Segoe UI", 8f),
                Margin = new Padding(3, 1, 3, 6),
                Tag = RolTema.TextoSecundario
            };
            panel.Controls.Add(control, 0, 0);
            panel.Controls.Add(lblAyuda, 0, 1);
            tabla.Controls.Add(panel, 1, fila);
        }

        return lbl;
    }

    public static TabPage Pagina(string titulo)
    {
        return new TabPage
        {
            Text = titulo,
            Padding = new Padding(0),
            BackColor = Tema.Superficie,
            ForeColor = Tema.Texto,
            AutoScroll = true,
            Tag = RolTema.Superficie
        };
    }

    public static Panel PanelDesplazable(Control contenido)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };

        contenido.Dock = DockStyle.Top;
        if (contenido is TableLayoutPanel tabla)
        {
            tabla.AutoSize = true;
            tabla.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            tabla.AutoScroll = false;
        }

        panel.Controls.Add(contenido);
        return panel;
    }

    public static void MostrarError(IWin32Window owner, Exception ex, string contexto)
    {
        Log.Error(ex, contexto);
        string mensaje = ex is Domain.ValidationException
            ? ex.Message
            : $"Se produjo un error inesperado al {contexto}.\n\n{ex.Message}\n\nSe registró el detalle en el archivo de log.";
        MostrarAviso(owner, mensaje);
    }

    /// <summary>Cómo se muestra un error. Las pruebas de humo lo sustituyen: un MessageBox las bloquearía.</summary>
    public static Action<IWin32Window, string> MostrarAviso { get; set; } =
        (owner, mensaje) => MessageBox.Show(owner, mensaje, AppBrand.Nombre, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static bool Confirmar(IWin32Window owner, string mensaje, string titulo = "Confirmar")
        => MessageBox.Show(owner, mensaje, titulo, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    public static void Informar(IWin32Window owner, string mensaje, string titulo = AppBrand.Nombre)
        => MessageBox.Show(owner, mensaje, titulo, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void CargarOpciones<T>(ComboBox combo, IEnumerable<T> opciones, bool seleccionarPrimero = true)
    {
        var lista = opciones.ToList();
        combo.DataSource = null;
        combo.BeginUpdate();
        combo.Items.Clear();
        foreach (var opcion in lista)
        {
            combo.Items.Add(opcion!);
        }
        combo.EndUpdate();
        if (seleccionarPrimero && combo.Items.Count > 0)
        {
            combo.SelectedIndex = 0;
        }
    }

    public static void CargarComboEnum<T>(ComboBox combo, IEnumerable<EnumOption<T>> opciones) where T : struct, Enum
    {
        CargarOpciones(combo, opciones);
        combo.DisplayMember = "Texto";
        combo.ValueMember = "Valor";
    }

    public static void SeleccionarValor<T>(ComboBox combo, T valor) where T : struct, Enum
    {
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is EnumOption<T> opcion
                && EqualityComparer<T>.Default.Equals(opcion.Valor, valor))
            {
                combo.SelectedIndex = i;
                return;
            }
        }

        if (combo.Items.Count > 0)
        {
            combo.SelectedIndex = 0;
        }
    }

    public static Label Separador(string titulo)
    {
        return new Label
        {
            Text = titulo,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 10f),
            ForeColor = Color.FromArgb(60, 70, 80),
            Margin = new Padding(3, 14, 3, 8),
            Tag = RolTema.Texto
        };
    }

    /// <summary>
    /// Construye el pie de un formulario: una fila para el resumen de
    /// validación y otra para los botones alineados a la derecha.
    /// </summary>
    public static TableLayoutPanel PanelAcciones(Label resumen, params Control[] botones)
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(8, 4, 8, 8),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        resumen.Margin = new Padding(4, 2, 4, 2);
        panel.Controls.Add(resumen, 0, 0);

        var flujo = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        flujo.Controls.AddRange(botones);
        panel.Controls.Add(flujo, 0, 1);
        return panel;
    }
}