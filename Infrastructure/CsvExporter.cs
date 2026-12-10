using System.Text;

namespace MiFutbolC.Infrastructure;

public static class CsvExporter
{
    public static async Task ExportarDataGridViewAsync(
        DataGridView grid,
        string nombreSugerido,
        IWin32Window owner,
        CancellationToken ct = default)
    {
        using var dialogo = new SaveFileDialog
        {
            Title = "Exportar a CSV",
            Filter = "Archivo CSV (*.csv)|*.csv|Todos los archivos (*.*)|*.*",
            FileName = $"{nombreSugerido}_{DateTime.Now:yyyyMMdd_HHmm}.csv",
            AddExtension = true,
            DefaultExt = "csv"
        };

        if (dialogo.ShowDialog(owner) != DialogResult.OK)
        {
            return;
        }

        string contenido = GenerarCsv(grid);
        string ruta = dialogo.FileName;
        await Task.Run(
            () => File.WriteAllText(
                ruta,
                contenido,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)),
            ct);
    }

    /// <summary>Builds the CSV text of the visible grid columns; image columns are left out.</summary>
    public static string GenerarCsv(DataGridView grid)
    {
        var sb = new StringBuilder();
        var columnas = grid.Columns.Cast<DataGridViewColumn>()
            .Where(c => c.Visible && c is not DataGridViewImageColumn)
            .ToList();
        sb.AppendLine(string.Join(";", columnas.Select(c => Escapar(c.HeaderText))));

        foreach (DataGridViewRow fila in grid.Rows)
        {
            if (fila.IsNewRow)
            {
                continue;
            }

            var valores = columnas.Select(c => Escapar(Convert.ToString(fila.Cells[c.Index].FormattedValue) ?? ""));
            sb.AppendLine(string.Join(";", valores));
        }

        return sb.ToString();
    }

    private static string Escapar(string valor)
    {
        if (valor.Contains('"') || valor.Contains(';') || valor.Contains('\n') || valor.Contains('\r'))
        {
            return '"' + valor.Replace("\"", "\"\"") + '"';
        }

        return valor;
    }
}