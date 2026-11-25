using MiFutbolC.Domain.ViewModels;

namespace MiFutbolC.Forms.Shared;

public enum DeleteConflictChoice
{
    Cancelar,

    Reasignar,

    Cascada,

    Retirar
}

public sealed class DeleteConflictResult
{
    public DeleteConflictChoice Opcion { get; init; }
    public long? DestinoId { get; init; }
}

public sealed class DeleteConflictForm : ThemedForm
{
    private readonly RadioButton _rbReasignar;

    private readonly RadioButton _rbCascada;

    private readonly RadioButton _rbRetirar;

    private readonly ComboBox _cboDestino;

    private readonly TextBox _txtConfirmar;

    private readonly Label _lblError;

    public DeleteConflictForm(
        string descripcionEntidad,
        int cantidadPartidos,
        IReadOnlyList<OpcionDestino> destinos,
        string nombreAccion = "cancha")
    {
        Text = "Resolver eliminación";
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = true;
        MinimizeBox = false;
        MinimumSize = new Size(540, 460);
        ClientSize = new Size(620, 560);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        var encabezado = AppBrand.CrearEncabezado("Resolver eliminación", 62, 34, 14f);

        var lblMensaje = new Label
        {
            Text = $"{descripcionEntidad} está asociada a {cantidadPartidos} partido(s).\n\n¿Qué desea hacer?",
            AutoSize = true,
            MaximumSize = new Size(560, 0),
            Margin = new Padding(4, 6, 4, 10),
            Tag = RolTema.Texto
        };

        _rbReasignar = new RadioButton
        {
            Text = $"Reasignar los partidos a otra {nombreAccion} y eliminar esta.",
            AutoSize = true,
            Enabled = destinos.Count > 0,
            Margin = new Padding(4, 6, 4, 2),
            Tag = RolTema.Texto
        };

        _cboDestino = UiHelper.Combo();
        _cboDestino.Dock = DockStyle.Fill;
        _cboDestino.Enabled = false;
        _cboDestino.Margin = new Padding(24, 2, 4, 10);
        UiHelper.CargarOpciones(_cboDestino, destinos, seleccionarPrimero: destinos.Count > 0);

        _rbCascada = new RadioButton
        {
            Text = $"Eliminar la {nombreAccion} y TODOS los partidos asociados (también sus lesiones vinculadas).",
            AutoSize = true,
            MaximumSize = new Size(560, 0),
            Margin = new Padding(4, 6, 4, 2),
            Tag = RolTema.Texto
        };

        _txtConfirmar = new TextBox
        {
            Width = 220,
            Enabled = false,
            MaxLength = 20,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(24, 2, 4, 2),
            Tag = RolTema.Campo
        };

        var lblConfirmar = new Label
        {
            Text = "Escriba ELIMINAR para confirmar:",
            AutoSize = true,
            ForeColor = Color.DimGray,
            Font = new Font("Segoe UI", 8f),
            Margin = new Padding(24, 4, 4, 8),
            Tag = RolTema.TextoSecundario
        };

        _rbRetirar = new RadioButton
        {
            Text = $"Retirar la {nombreAccion} (inactivar) y conservar el historial.",
            AutoSize = true,
            Margin = new Padding(4, 6, 4, 2),
            Tag = RolTema.Texto
        };

        var lblCancelar = new Label
        {
            Text = "Cancelar (no hacer nada).",
            AutoSize = true,
            ForeColor = Color.DimGray,
            Margin = new Padding(24, 2, 4, 8),
            Tag = RolTema.TextoSecundario
        };

        _lblError = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(560, 0),
            ForeColor = Tema.Peligro,
            Margin = new Padding(4, 6, 4, 6),
            Tag = RolTema.Peligro
        };

        var btnAceptar = UiHelper.Boton("Aceptar", primario: true);
        btnAceptar.Click += (_, _) => Aceptar();

        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.Click += (_, _) =>
        {
            Resultado = new DeleteConflictResult { Opcion = DeleteConflictChoice.Cancelar };
            DialogResult = DialogResult.Cancel;
            Close();
        };

        var panelBotones = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0),
            Padding = new Padding(0, 6, 0, 0),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        panelBotones.Controls.Add(btnCancelar);
        panelBotones.Controls.Add(btnAceptar);

        var contenido = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 9,
            AutoSize = false,
            AutoScroll = true,
            Padding = new Padding(16, 10, 16, 10),
            BackColor = Tema.Superficie,
            Tag = RolTema.Superficie
        };
        contenido.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 9; i++)
        {
            contenido.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }
        contenido.Controls.Add(lblMensaje);
        contenido.Controls.Add(_rbReasignar);
        contenido.Controls.Add(_cboDestino);
        contenido.Controls.Add(_rbCascada);
        contenido.Controls.Add(_txtConfirmar);
        contenido.Controls.Add(lblConfirmar);
        contenido.Controls.Add(_rbRetirar);
        contenido.Controls.Add(lblCancelar);
        contenido.Controls.Add(_lblError);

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
        raiz.Controls.Add(encabezado, 0, 0);
        raiz.Controls.Add(contenido, 0, 1);
        raiz.Controls.Add(panelBotones, 0, 2);
        Controls.Add(raiz);

        _rbReasignar.CheckedChanged += (_, _) =>
        {
            _cboDestino.Enabled = _rbReasignar.Checked;
            if (_rbReasignar.Checked)
            {
                _rbCascada.Checked = false;
                _cboDestino.Focus();
            }
        };

        _rbCascada.CheckedChanged += (_, _) =>
        {
            _txtConfirmar.Enabled = _rbCascada.Checked;
            if (_rbCascada.Checked)
            {
                _rbReasignar.Checked = false;
                _txtConfirmar.Focus();
            }
        };

        _rbRetirar.Checked = true;

        AcceptButton = btnAceptar;
        CancelButton = btnCancelar;
    }

    public DeleteConflictResult Resultado { get; private set; } = new() { Opcion = DeleteConflictChoice.Cancelar };

    private void Aceptar()
    {
        if (_rbReasignar.Checked)
        {
            if (_cboDestino.SelectedItem is not OpcionDestino destino)
            {
                _lblError.Text = "Seleccione el registro de destino.";
                return;
            }

            Resultado = new DeleteConflictResult
            {
                Opcion = DeleteConflictChoice.Reasignar,
                DestinoId = destino.Id
            };
        }
        else if (_rbCascada.Checked)
        {
            if (!string.Equals(_txtConfirmar.Text.Trim(), "ELIMINAR", StringComparison.Ordinal))
            {
                _lblError.Text = "Escriba exactamente ELIMINAR para confirmar la eliminación en cascada.";
                _txtConfirmar.Focus();
                return;
            }

            Resultado = new DeleteConflictResult { Opcion = DeleteConflictChoice.Cascada };
        }
        else
        {
            Resultado = new DeleteConflictResult { Opcion = DeleteConflictChoice.Retirar };
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
