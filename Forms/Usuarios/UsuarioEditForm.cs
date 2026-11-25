using MiFutbolC.Domain.Entities;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms.Usuarios;

public sealed class UsuarioEditForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly long? _id;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtUsuario = UiHelper.Texto(maxLength: 40);

    private readonly TextBox _txtNombreVisible = UiHelper.Texto(maxLength: 80);

    private readonly TextBox _txtPassword = UiHelper.Texto(maxLength: 100);

    private readonly TextBox _txtConfirmar = UiHelper.Texto(maxLength: 100);

    private readonly CheckBox _chkSinPassword = UiHelper.Check("Sin contraseña");

    private readonly CheckBox _chkCambiarPassword = UiHelper.Check("Cambiar contraseña");

    private readonly CheckBox _chkActivo = UiHelper.Check("Cuenta activa");

    private readonly Label _lblPassword;

    private readonly Label _lblConfirmar;

    private readonly Button _btnGuardar;

    private bool _cuentaConPassword;

    public long? UsuarioGuardadoId { get; private set; }

    public string? UsuarioGuardadoNombre { get; private set; }

    public bool CuentaSinPassword { get; private set; }

    public UsuarioEditForm(AppServices servicios, long? id)
    {        _servicios = servicios;
        _id = id;
        _validador = new ValidadorForm(this);

        Text = id.HasValue ? "Editar cuenta" : "Nueva cuenta";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(520, 480);
        ClientSize = new Size(620, 590);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        _txtPassword.UseSystemPasswordChar = true;
        _txtConfirmar.UseSystemPasswordChar = true;

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        var lblUsuario = UiHelper.AgregarFila(tabla, "Usuario", _txtUsuario, obligatorio: true,
            ayuda: "Entre 3 y 40 caracteres. Letras, números, punto, guion y guion bajo.");
        UiHelper.AgregarFila(tabla, "Nombre visible", _txtNombreVisible,
            ayuda: "Es el nombre que se mostrará en la barra de estado.");
        UiHelper.AgregarFila(tabla, "Seguridad", _chkSinPassword);
        _lblPassword = UiHelper.AgregarFila(tabla, "Contraseña", _txtPassword,
            ayuda: "Mínimo 6 caracteres.");
        _lblConfirmar = UiHelper.AgregarFila(tabla, "Confirmar contraseña", _txtConfirmar);
        UiHelper.AgregarFila(tabla, "Cambiar contraseña", _chkCambiarPassword);
        UiHelper.AgregarFila(tabla, "Estado", _chkActivo);

        _validador.Texto(_txtUsuario, "El usuario", 3, 40, lblUsuario,
            patron: @"^[\p{L}\p{N}._-]+$",
            mensajePatron: "El usuario solo puede contener letras, números, punto, guion y guion bajo.");
        _validador.Texto(_txtNombreVisible, "El nombre visible", 0, 80, obligatorio: false);
        _validador.Regla(_txtPassword, "La contraseña", ValidarPassword, _lblPassword);
        _validador.Regla(_txtConfirmar, "La confirmación", ValidarConfirmacion, _lblConfirmar);
        _validador.Regla(_chkActivo, "Estado de la cuenta", () =>
        {
            if (!_chkActivo.Checked && _id.HasValue && _servicios.Sesion.Usuario?.Id == _id.Value)
            {
                return "No puede desactivar su propia cuenta mientras tiene la sesión iniciada.";
            }
            return null;
        });

        _btnGuardar = UiHelper.Boton("Guardar", primario: true);
        _btnGuardar.Click += async (_, _) => await GuardarAsync();
        var btnCancelar = UiHelper.Boton("Cancelar");
        btnCancelar.DialogResult = DialogResult.Cancel;

        var panelBotones = UiHelper.PanelAcciones(_validador.Resumen, btnCancelar, _btnGuardar);

        var encabezado = AppBrand.CrearEncabezado("Cuenta local", 66, 38, 14f);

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
        raiz.Controls.Add(UiHelper.PanelDesplazable(tabla), 0, 1);
        raiz.Controls.Add(panelBotones, 0, 2);
        Controls.Add(raiz);

        AcceptButton = _btnGuardar;
        CancelButton = btnCancelar;

        _chkSinPassword.CheckedChanged += (_, _) => ActualizarCamposPassword();
        _chkCambiarPassword.CheckedChanged += (_, _) => ActualizarCamposPassword();

        _chkActivo.Checked = true;
        _chkCambiarPassword.Visible = _id.HasValue;
        _chkCambiarPassword.Checked = !_id.HasValue;
        ActualizarCamposPassword();

        Shown += async (_, _) => await CargarAsync();
    }

    private bool PasswordRequerida()
    {
        if (_chkSinPassword.Checked)
        {
            return false;
        }

        return !_id.HasValue || _chkCambiarPassword.Checked;
    }

    private string? ValidarPassword()
    {
        if (!PasswordRequerida())
        {
            return null;
        }

        string password = _txtPassword.Text;
        if (string.IsNullOrWhiteSpace(password))
        {
            return "Escriba una contraseña o marque la opción Sin contraseña.";
        }

        if (password.Length < 6)
        {
            return "La contraseña debe tener al menos 6 caracteres.";
        }

        if (password.Length > 100)
        {
            return "La contraseña no puede superar los 100 caracteres.";
        }

        return null;
    }

    private string? ValidarConfirmacion()
    {
        if (!PasswordRequerida())
        {
            return null;
        }

        if (string.IsNullOrEmpty(_txtConfirmar.Text))
        {
            return "Confirme la contraseña.";
        }

        return string.Equals(_txtPassword.Text, _txtConfirmar.Text, StringComparison.Ordinal)
            ? null
            : "Las contraseñas no coinciden.";
    }

    private void ActualizarCamposPassword()
    {
        if (_id.HasValue && !_chkSinPassword.Checked && !_cuentaConPassword)
        {
            _chkCambiarPassword.Checked = true;
        }

        bool requerida = PasswordRequerida();
        _txtPassword.Enabled = requerida;
        _txtConfirmar.Enabled = requerida;
        _chkCambiarPassword.Enabled = _id.HasValue && !_chkSinPassword.Checked;

        if (!requerida)
        {
            _txtPassword.Clear();
            _txtConfirmar.Clear();
        }

        _lblPassword.Text = requerida ? "Contraseña *" : "Contraseña";
        _lblConfirmar.Text = requerida ? "Confirmar contraseña *" : "Confirmar contraseña";
        Tema.AplicarControl(_lblPassword);
        Tema.AplicarControl(_lblConfirmar);
        _validador.Limpiar();
    }

    private async Task CargarAsync()
    {
        if (!_id.HasValue)
        {
            _txtUsuario.Text = Environment.UserName;
            _txtNombreVisible.Text = Environment.UserName;
            return;
        }

        try
        {
            Usuario? usuario = await AsyncBackground.EjecutarAsync(
                () => _servicios.Usuarios.ObtenerAsync(_id.Value));
            if (IsDisposed)
            {
                return;
            }

            if (usuario is null)
            {
                UiHelper.Informar(this, "La cuenta ya no existe.");
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            _txtUsuario.Text = usuario.NombreUsuario;
            _txtNombreVisible.Text = usuario.NombreVisible;
            _cuentaConPassword = usuario.TienePassword;
            _chkSinPassword.Checked = usuario.SinPassword || !usuario.TienePassword;
            _chkCambiarPassword.Checked = false;
            _chkActivo.Checked = usuario.Activo;
            ActualizarCamposPassword();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "cargar la cuenta");
            DialogResult = DialogResult.Cancel;
            Close();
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
            var usuario = new Usuario
            {
                Id = _id ?? 0,
                NombreUsuario = _txtUsuario.Text,
                NombreVisible = _txtNombreVisible.Text,
                SinPassword = _chkSinPassword.Checked,
                Activo = _chkActivo.Checked
            };

            string? password = PasswordRequerida() ? _txtPassword.Text : null;
            bool quitarPassword = _chkSinPassword.Checked;
            long id = await AsyncBackground.EjecutarAsync(
                () => _servicios.Usuarios.GuardarAsync(
                    usuario,
                    password,
                    esNuevo: !_id.HasValue,
                    quitarPassword: quitarPassword));
            if (IsDisposed)
            {
                return;
            }

            Usuario? guardado = await AsyncBackground.EjecutarAsync(
                () => _servicios.Usuarios.ObtenerAsync(id));
            if (IsDisposed)
            {
                return;
            }
            if (guardado is not null)
            {
                _servicios.Sesion.Actualizar(guardado);
            }

            UsuarioGuardadoId = id;
            UsuarioGuardadoNombre = usuario.NombreUsuario;
            CuentaSinPassword = usuario.SinPassword;

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            UiHelper.MostrarError(this, ex, "guardar la cuenta");
        }
    }
}
