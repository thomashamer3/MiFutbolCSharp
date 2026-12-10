using MiFutbolC.Domain.Bienestar;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Bienestar;

/// <summary>Editor único de Bienestar: arma los controles según los campos de la sección.</summary>
public sealed class RegistroBienestarEditForm : ThemedForm
{
    private sealed record OpcionCampo(string Valor)
    {
        public override string ToString() => SeccionesBienestar.Mostrar(Valor);
    }

    private readonly AppServices _servicios;

    private readonly SeccionBienestar _seccion;

    private readonly RegistroBienestar? _registro;

    private readonly ValidadorForm _validador;

    private readonly Dictionary<string, Control> _controles = [];

    public RegistroBienestarEditForm(AppServices servicios, SeccionBienestar seccion, RegistroBienestar? registro)
    {
        _servicios = servicios;
        _seccion = seccion;
        _registro = registro;
        _validador = new ValidadorForm(this);

        Text = $"{(registro is null ? "Agregar" : "Editar")} {seccion.Singular}";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(520, 360);
        ClientSize = new Size(600, 190 + seccion.Campos.Count * 38);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        foreach (CampoBienestar campo in seccion.Campos)
        {
            Control control = CrearControl(campo, registro?.Valores.GetValueOrDefault(campo.Clave));
            _controles[campo.Clave] = control;
            Label etiqueta = UiHelper.AgregarFila(tabla, campo.Etiqueta, control, obligatorio: campo.Obligatorio,
                ayuda: campo.Tipo == TipoCampoBienestar.Decimal ? "Opcional. Deje 0 si no lo midió." : null);
            if (control is NumericUpDown)
            {
                control.Dock = DockStyle.Left;
            }
            if (control is TextBox texto)
            {
                _validador.Texto(texto, campo.Etiqueta, 1, campo.Max, etiqueta, campo.Obligatorio);
            }
        }

        var btnGuardar = UiHelper.Boton("Guardar", primario: true);
        btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;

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
        raiz.Controls.Add(AppBrand.CrearEncabezado($"Bienestar: {seccion.Titulo.ToLowerInvariant()}", 64, 36, 14f), 0, 0);
        raiz.Controls.Add(UiHelper.PanelDesplazable(tabla), 0, 1);
        raiz.Controls.Add(UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, btnGuardar), 0, 2);
        Controls.Add(raiz);

        AcceptButton = btnGuardar;
        CancelButton = btnCancelar;
    }

    private static Control CrearControl(CampoBienestar campo, object? valor)
    {
        switch (campo.Tipo)
        {
            case TipoCampoBienestar.Fecha:
                var fecha = new TemaDateTimePicker
                {
                    Format = DateTimePickerFormat.Custom,
                    CustomFormat = "dd/MM/yyyy",
                    Dock = DockStyle.Left,
                    Width = 150,
                    Font = new Font("Segoe UI", 9f)
                };
                fecha.Value = valor is DateTime f && f >= fecha.MinDate ? f : DateTime.Today;
                return fecha;

            case TipoCampoBienestar.Entero:
                return UiHelper.Numero(campo.Min, campo.Max, valor as int? ?? Math.Min(60, (campo.Min + campo.Max) / 2));

            case TipoCampoBienestar.Decimal:
                var numero = UiHelper.Numero(0, campo.Max);
                numero.DecimalPlaces = 1;
                numero.Value = Math.Clamp((decimal)(valor as double? ?? 0), numero.Minimum, numero.Maximum);
                return numero;

            case TipoCampoBienestar.Booleano:
                var check = UiHelper.Check("Sí");
                check.Checked = valor is true;
                return check;

            case TipoCampoBienestar.Opcion:
                var combo = UiHelper.Combo();
                UiHelper.CargarOpciones(combo, campo.Opciones!.Select(o => new OpcionCampo(o)));
                combo.SelectedIndex = Math.Max(0, campo.Opciones!.ToList().IndexOf(valor as string ?? ""));
                return combo;

            default:
                var texto = UiHelper.Texto(maxLength: campo.Max);
                texto.Text = valor as string ?? "";
                return texto;
        }
    }

    private static object? LeerControl(CampoBienestar campo, Control control)
    {
        switch (control)
        {
            case DateTimePicker d:
                return d.Value.Date;

            case NumericUpDown n when campo.Tipo == TipoCampoBienestar.Decimal:
                return n.Value == 0 ? null : (double)n.Value;

            case NumericUpDown n:
                return (int)n.Value;

            case CheckBox c:
                return c.Checked;

            case ComboBox c:
                return (c.SelectedItem as OpcionCampo)?.Valor;

            default:
                return control.Text;
        }
    }

    private async Task GuardarAsync()
    {
        if (!_validador.Validar())
        {
            return;
        }

        try
        {
            var r = new RegistroBienestar { Id = _registro?.Id ?? 0 };
            foreach (CampoBienestar campo in _seccion.Campos)
            {
                r.Valores[campo.Clave] = LeerControl(campo, _controles[campo.Clave]);
            }

            await AsyncBackground.EjecutarAsync(
                () => _servicios.Bienestar.GuardarAsync(_seccion, r, esNuevo: _registro is null));
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar el registro");
        }
    }
}