using MiFutbolC.Forms.Shared;

namespace MiFutbolC.Tests;

/// <summary>
/// La validación de lo que el usuario tipea en los formularios, antes de llegar a los servicios.
/// El resumen muestra el primer error en el orden en que se registraron las reglas.
/// </summary>
public sealed class ValidadorFormTests : IDisposable
{
    private readonly Form _form = new();
    private readonly ValidadorForm _validador;

    public ValidadorFormTests() => _validador = new ValidadorForm(_form);

    public void Dispose()
    {
        _validador.Dispose();
        _form.Dispose();
    }

    private string? Resultado() => _validador.Validar() ? null : _validador.Resumen.Text;

    [Theory]
    [InlineData("", "⚠ El nombre es obligatorio.")]
    [InlineData("   ", "⚠ El nombre es obligatorio.")]
    [InlineData("A", "⚠ El nombre debe tener al menos 2 caracteres.")]
    [InlineData("Juan Carlos", "⚠ El nombre no puede superar los 10 caracteres.")]
    [InlineData(" Juan ", null)]
    public void Texto_ObligatorioConLargoMinimoYMaximo(string valor, string? error)
    {
        _validador.Texto(new TextBox { Text = valor }, "El nombre", 2, 10);

        Assert.Equal(error, Resultado());
    }

    [Fact]
    public void Texto_Opcional_VacioEsValidoPeroConTextoRespetaLosLimites()
    {
        var control = new TextBox();
        _validador.Texto(control, "La marca", 2, 80, obligatorio: false);

        Assert.Null(Resultado());
        control.Text = "X";
        Assert.Equal("⚠ La marca debe tener al menos 2 caracteres.", Resultado());
    }

    [Theory]
    [InlineData(null, "⚠ El teléfono tiene un formato no válido.")]
    [InlineData("Solo dígitos.", "⚠ Solo dígitos.")]
    public void Texto_ConPatron_UsaElMensajePropioOElGenerico(string? mensaje, string error)
    {
        var control = new TextBox { Text = "abc" };
        _validador.Texto(control, "El teléfono", patron: @"^\d+$", mensajePatron: mensaje);

        Assert.Equal(error, Resultado());
        control.Text = "4444";
        Assert.Null(Resultado());
    }

    [Fact]
    public void Combo_SinSeleccion_PideElegir()
    {
        var combo = new ComboBox();
        combo.Items.AddRange(["Club Norte", "Club Sur"]);
        _validador.Combo(combo, "la cancha");

        Assert.Equal("⚠ Seleccione la cancha.", Resultado());
        combo.SelectedIndex = 1;
        Assert.Null(Resultado());
    }

    [Fact]
    public void ListaMarcada_SinMarcas_MuestraSuMensaje()
    {
        var lista = new CheckedListBox();
        lista.Items.AddRange(["Césped", "Sintético"]);
        _validador.ListaMarcada(lista, "Superficie", "Seleccione al menos una superficie.");

        Assert.Equal("⚠ Seleccione al menos una superficie.", Resultado());
        lista.SetItemChecked(0, true);
        Assert.Null(Resultado());
    }

    [Fact]
    public void Regla_QueLanza_SeMuestraComoError()
    {
        _validador.Regla(new TextBox(), "La fecha", () => throw new FormatException("Fecha no válida."));

        Assert.Equal("⚠ Fecha no válida.", Resultado());
    }

    [Fact]
    public void VariosErrores_ElResumenMuestraElPrimeroYMarcaCadaEtiqueta()
    {
        var lblNombre = new Label { ForeColor = Tema.Texto, Tag = RolTema.Texto };
        var lblMarca = new Label { ForeColor = Tema.Texto, Tag = RolTema.Texto };
        var nombre = new TextBox();
        var marca = new TextBox { Text = "X" };
        _validador.Texto(nombre, "El nombre", etiqueta: lblNombre);
        _validador.Texto(marca, "La marca", 2, 80, lblMarca);

        Assert.Equal("⚠ El nombre es obligatorio.", Resultado());
        Assert.Equal((Tema.Peligro, Tema.Peligro), (lblNombre.ForeColor, lblMarca.ForeColor));

        // Corregido todo: vuelve a ser válido, el resumen se limpia y las etiquetas recuperan su color.
        nombre.Text = "Azul";
        marca.Text = "Nike";
        Assert.True(_validador.Validar());
        Assert.Equal("", _validador.Resumen.Text);
        Assert.Equal((Tema.Texto, Tema.Texto), (lblNombre.ForeColor, lblMarca.ForeColor));
    }
}
