using MiFutbolC.Domain;
using MiFutbolC.Domain.Entities;
using MiFutbolC.Forms.Shared;
using MiFutbolC.Forms.Usuarios;
using MiFutbolC.Infrastructure;
using MiFutbolC.Services;

namespace MiFutbolC.Forms;

public sealed class LoginForm : ThemedForm
{
    private readonly AppServices _servicios;

    private readonly ValidadorForm _validador;

    private readonly TextBox _txtUsuario = UiHelper.Texto(maxLength: 40);

    private readonly TextBox _txtPassword = UiHelper.Texto(maxLength: 100);

    private readonly CheckBox _chkMostrar = UiHelper.Check("Mostrar contraseña");

    private readonly CheckBox _chkSinPassword = UiHelper.Check("Ingresar sin contraseña");

    private readonly Label _lblAyuda = new()
    {
        AutoSize = true,
        MaximumSize = new Size(430, 0),
        Font = new Font("Segoe UI", 8.5f),
        ForeColor = Color.DimGray,
        Margin = new Padding(3, 8, 3, 8),
        Tag = RolTema.TextoSecundario
    };

    private readonly Button _btnIngresar;

    public LoginForm(AppServices servicios)
    {
        _servicios = servicios;
        _validador = new ValidadorForm(this);

        Text = "Inicio de sesión";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(480, 460);
        MinimizeBox = false;
        MaximizeBox = false;
        ClientSize = new Size(520, 500);
        BackColor = Tema.Fondo;
        Font = new Font("Segoe UI", 9f);

        _txtUsuario.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
        _txtUsuario.AutoCompleteSource = AutoCompleteSource.CustomSource;
        _txtUsuario.Text = Environment.UserName;
        _txtPassword.UseSystemPasswordChar = true;

        var encabezado = AppBrand.CrearEncabezado("Acceso local", 82, 48, 17f);

        var tabla = UiHelper.Tabla(contenidoDesplazable: true);
        var lblUsuario = UiHelper.AgregarFila(tabla, "Usuario", _txtUsuario, obligatorio: true,
            ayuda: "Escriba el nombre de usuario de su cuenta local.");
        var etiquetaPassword = UiHelper.AgregarFila(tabla, "Contraseña", _txtPassword,
            ayuda: "Déjela vacía si su cuenta no usa contraseña.");
        UiHelper.AgregarFila(tabla, "Opciones", _chkMostrar);
        UiHelper.AgregarFila(tabla, "", _chkSinPassword);
        UiHelper.AgregarFila(tabla, "Ayuda", _lblAyuda);

        _validador.Texto(_txtUsuario, "El usuario", 3, 40, lblUsuario,
            patron: @"^[\p{L}\p{N}._-]+$",
            mensajePatron: "El usuario solo puede contener letras, números, punto, guion y guion bajo.");
        _ = etiquetaPassword;

        _btnIngresar = UiHelper.Boton("Ingresar", primario: true);
        _btnIngresar.Click += async (_, _) => await IngresarAsync();
        var btnCrear = UiHelper.Boton("Crear cuenta");
        btnCrear.Click += (_, _) => CrearCuenta();
        var btnSalir = UiHelper.Boton("Salir");
        btnSalir.DialogResult = DialogResult.Cancel;

        var panelBotones = UiHelper.PanelAcciones(_validador.Resumen, btnSalir, btnCrear, _btnIngresar);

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

        AcceptButton = _btnIngresar;
        CancelButton = btnSalir;

        _chkMostrar.CheckedChanged += (_, _) =>
            _txtPassword.UseSystemPasswordChar = !_chkMostrar.Checked;
        _chkSinPassword.CheckedChanged += (_, _) =>
        {
            _txtPassword.Enabled = !_chkSinPassword.Checked;
            if (_chkSinPassword.Checked)
            {
                _txtPassword.Clear();
            }
        };
        _txtUsuario.TextChanged += (_, _) => _validador.Limpiar();

        _lblAyuda.Text = "Si su cuenta no tiene contraseña, active «Ingresar sin contraseña».";
        Shown += async (_, _) => await InicializarAsync();
    }

    public Usuario? UsuarioAutenticado { get; private set; }

    private async Task InicializarAsync()
    {
        try
        {
            var usuarios = await AsyncBackground.EjecutarAsync(
                () => _servicios.Usuarios.ListarAsync());
            if (IsDisposed)
            {
                return;
            }

            var nombres = new AutoCompleteStringCollection();
            foreach (Usuario usuario in usuarios.Where(u => u.Activo))
            {
                nombres.Add(usuario.NombreUsuario);
            }

            _txtUsuario.AutoCompleteCustomSource = nombres;

            if (usuarios.Count == 0)
            {
                _lblAyuda.Text =
                    "Primer uso: cree su cuenta local. Puede elegir «Sin contraseña» para entrar sin clave.";
            }
            else if (usuarios.Count == 1 && string.IsNullOrWhiteSpace(_txtUsuario.Text))
            {
                _txtUsuario.Text = usuarios[0].NombreUsuario;
            }

            _txtUsuario.Focus();
            _txtUsuario.SelectAll();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "cargar las cuentas locales");
        }
    }

    private async Task IngresarAsync()
    {
        if (!_validador.Validar())
        {
            return;
        }

        _btnIngresar.Enabled = false;
        try
        {
            string nombre = _txtUsuario.Text;
            string password = _txtPassword.Text;
            bool sinPassword = _chkSinPassword.Checked;
            Usuario usuario = await AsyncBackground.EjecutarAsync(
                () => _servicios.Usuarios.AutenticarAsync(nombre, password, sinPassword));

            if (IsDisposed)
            {
                return;
            }

            UsuarioAutenticado = usuario;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (ValidationException ex)
        {
            MostrarError(ex.Message);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "iniciar sesión");
            MostrarError($"No se pudo iniciar sesión.\n\n{ex.Message}");
        }
        finally
        {
            if (!IsDisposed)
            {
                _btnIngresar.Enabled = true;
            }
        }
    }

    private void MostrarError(string mensaje)
    {
        _validador.Resumen.Text = $"⚠ {mensaje}";
        _validador.Resumen.Visible = true;
        if (mensaje.Contains("usuario", StringComparison.OrdinalIgnoreCase)
            || mensaje.Contains("cuenta", StringComparison.OrdinalIgnoreCase))
        {
            _txtUsuario.SelectAll();
            _txtUsuario.Focus();
        }
        else
        {
            _txtPassword.SelectAll();
            _txtPassword.Focus();
        }
    }

    private void CrearCuenta()
    {
        using var editor = new UsuarioEditForm(_servicios, null);
        if (editor.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _txtUsuario.Text = editor.UsuarioGuardadoNombre ?? _txtUsuario.Text;
        _chkSinPassword.Checked = editor.CuentaSinPassword;
        _validador.Limpiar();
        _lblAyuda.Text = "Cuenta creada. Ya puede ingresar con su usuario y contraseña.";
        _txtPassword.Focus();
    }
}
