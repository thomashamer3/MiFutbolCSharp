namespace MiFutbolC.Forms.Shared;

/// <summary>Grillas enlazadas a una lista, para formularios con varias grillas.</summary>
public static class Grillas
{
    /// <summary>Doble clic y Enter editan; Supr elimina.</summary>
    public static DataGridView Crear(Func<Task> editar, Func<Task> eliminar)
    {
        DataGridView grid = UiHelper.CrearGrid();
        grid.VirtualMode = false;
        grid.Margin = new Padding(8);
        grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                await editar();
            }
        };
        grid.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = e.SuppressKeyPress = true;
                await editar();
            }
            else if (e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                await eliminar();
            }
        };
        return grid;
    }

    public static void ColumnaDinero(DataGridView grid, string propiedad, string titulo, int peso)
    {
        UiHelper.AgregarColumna(grid, propiedad, titulo, peso, "N2");
        grid.Columns[^1].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        grid.Columns[^1].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
    }

    public static T? Seleccionado<T>(DataGridView grid) where T : class => grid.CurrentRow?.DataBoundItem as T;

    /// <summary>Cambia las filas y vuelve a la que estaba seleccionada.</summary>
    public static void Mostrar<T>(DataGridView grid, IEnumerable<T> filas, Func<T, long> id) where T : class
    {
        long? anterior = Seleccionado<T>(grid) is { } actual ? id(actual) : null;
        var lista = filas.ToList();
        grid.DataSource = lista;
        int indice = anterior is null ? -1 : lista.FindIndex(f => id(f) == anterior);
        if (indice > 0)
        {
            grid.CurrentCell = grid.Rows[indice].Cells[0];
        }
    }

    public static Button Boton(string texto, Func<Task> accion, bool primario = false)
    {
        Button boton = UiHelper.Boton(texto, primario);
        boton.Click += async (_, _) => await accion();
        return boton;
    }
}
