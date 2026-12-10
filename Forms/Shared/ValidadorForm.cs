using System.Text.RegularExpressions;

namespace MiFutbolC.Forms.Shared;

/// <summary>
/// Validación de formularios con ErrorProvider, mensajes por campo y un
/// resumen visible en la zona de botones. Todas las reglas se ejecutan antes
/// de guardar para que el usuario vea todos los errores de una vez.
/// </summary>
public sealed class ValidadorForm : IDisposable
{
    private sealed record ReglaValidacion(
        Control Control,
        string Campo,
        Func<string?> Validar,
        Label? Etiqueta);

    private readonly ErrorProvider _errores;

    private readonly List<ReglaValidacion> _reglas = [];

    private readonly Dictionary<Control, RolTema> _rolesEtiqueta = [];

    private bool _disposed;

    public ValidadorForm(Form formulario)
    {
        _errores = new ErrorProvider(formulario)
        {
            BlinkStyle = ErrorBlinkStyle.NeverBlink,
            ContainerControl = formulario
        };

        Resumen = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(620, 0),
            Visible = false,
            ForeColor = Tema.Peligro,
            Font = new Font("Segoe UI Semibold", 9f),
            Margin = new Padding(10, 12, 10, 0),
            Tag = RolTema.Peligro
        };

        formulario.FormClosed += (_, _) =>
        {
            if (!_disposed)
            {
                Dispose();
            }
        };
    }

    public Label Resumen { get; }

    public void Texto(
        TextBox control,
        string campo,
        int minimo = 1,
        int maximo = 100,
        Label? etiqueta = null,
        bool obligatorio = true,
        string? patron = null,
        string? mensajePatron = null)
    {
        RegistrarEtiqueta(control, etiqueta);
        _reglas.Add(new ReglaValidacion(control, campo, () =>
        {
            string valor = control.Text.Trim();
            if (valor.Length == 0)
            {
                return obligatorio ? $"{campo} es obligatorio." : null;
            }

            if (valor.Length < minimo)
            {
                return $"{campo} debe tener al menos {minimo} caracteres.";
            }

            if (valor.Length > maximo)
            {
                return $"{campo} no puede superar los {maximo} caracteres.";
            }

            if (!string.IsNullOrWhiteSpace(patron) && !Regex.IsMatch(valor, patron))
            {
                return mensajePatron ?? $"{campo} tiene un formato no válido.";
            }

            return null;
        }, etiqueta));
    }

    public void Combo(ComboBox control, string campo, Label? etiqueta = null)
    {
        RegistrarEtiqueta(control, etiqueta);
        _reglas.Add(new ReglaValidacion(control, campo,
            () => control.SelectedItem is null ? $"Seleccione {campo}." : null,
            etiqueta));
    }

    public void ListaMarcada(
        CheckedListBox control,
        string campo,
        string mensaje,
        Label? etiqueta = null)
    {
        RegistrarEtiqueta(control, etiqueta);
        _reglas.Add(new ReglaValidacion(control, campo,
            () => control.CheckedItems.Count == 0 ? mensaje : null,
            etiqueta));
    }

    public void Regla(Control control, string campo, Func<string?> validar, Label? etiqueta = null)
    {
        RegistrarEtiqueta(control, etiqueta);
        _reglas.Add(new ReglaValidacion(control, campo, validar, etiqueta));
    }

    public bool Validar()
    {
        _errores.SetError(Resumen, "");
        foreach (ReglaValidacion regla in _reglas)
        {
            _errores.SetError(regla.Control, "");
            if (regla.Etiqueta is not null)
            {
                RestaurarEtiqueta(regla.Etiqueta);
            }
        }

        ReglaValidacion? primerError = null;
        string? mensajeResumen = null;

        foreach (ReglaValidacion regla in _reglas)
        {
            string? error;
            try
            {
                error = regla.Validar();
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }

            if (string.IsNullOrWhiteSpace(error))
            {
                continue;
            }

            if (string.IsNullOrEmpty(_errores.GetError(regla.Control)))
            {
                _errores.SetError(regla.Control, error);
            }

            if (regla.Etiqueta is not null)
            {
                regla.Etiqueta.ForeColor = Tema.Peligro;
            }

            primerError ??= regla;
            mensajeResumen ??= error;
        }

        if (primerError is null)
        {
            Resumen.Visible = false;
            Resumen.Text = "";
            return true;
        }

        Resumen.Text = $"⚠ {mensajeResumen}";
        Resumen.Visible = true;
        Enfocar(primerError.Control);
        return false;
    }

    public void Limpiar()
    {
        foreach (ReglaValidacion regla in _reglas)
        {
            _errores.SetError(regla.Control, "");
            if (regla.Etiqueta is not null)
            {
                RestaurarEtiqueta(regla.Etiqueta);
            }
        }

        Resumen.Visible = false;
        Resumen.Text = "";
    }

    private void RegistrarEtiqueta(Control control, Label? etiqueta)
    {
        if (etiqueta is null)
        {
            return;
        }

        if (!_rolesEtiqueta.ContainsKey(etiqueta))
        {
            _rolesEtiqueta[etiqueta] = etiqueta.Tag is RolTema rol ? rol : RolTema.Texto;
        }

        _ = control;
    }

    private void RestaurarEtiqueta(Label etiqueta)
    {
        if (!_rolesEtiqueta.TryGetValue(etiqueta, out RolTema rol))
        {
            rol = etiqueta.Tag is RolTema actual ? actual : RolTema.Texto;
        }

        etiqueta.ForeColor = Tema.ColorDeRol(rol);
    }

    private static void Enfocar(Control control)
    {
        if (control is null || control.IsDisposed || !control.Visible)
        {
            return;
        }

        Control? padre = control.Parent;
        while (padre is not null)
        {
            if (padre is TabPage pagina && pagina.Parent is TabControl tabs)
            {
                tabs.SelectedTab = pagina;
                break;
            }

            padre = padre.Parent;
        }

        control.Focus();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _errores.Dispose();
    }
}