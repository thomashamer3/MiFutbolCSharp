using Microsoft.Data.Sqlite;
using MiFutbolC.Domain.Entities;
using System.Globalization;

namespace MiFutbolC.Data.Repositories;

public sealed class UsuarioRepository
{
    private readonly Database _db;

    public UsuarioRepository(Database db) => _db = db;

    public async Task<List<Usuario>> GetAllAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, nombre_usuario, nombre_visible, password_hash, password_salt,
                   sin_password, activo, creado_en, ultimo_acceso
            FROM usuario
            ORDER BY activo DESC, nombre_usuario COLLATE NOCASE;
            """;

        var lista = new List<Usuario>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            lista.Add(Map(reader));
        }
        return lista;
    }

    public async Task<Usuario?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, nombre_usuario, nombre_visible, password_hash, password_salt,
                   sin_password, activo, creado_en, ultimo_acceso
            FROM usuario WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<Usuario?> GetByNombreAsync(string nombreUsuario, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT id, nombre_usuario, nombre_visible, password_hash, password_salt,
                   sin_password, activo, creado_en, ultimo_acceso
            FROM usuario
            WHERE nombre_usuario = $nombre COLLATE NOCASE;
            """;
        cmd.Parameters.AddWithValue("$nombre", nombreUsuario.Trim());
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? Map(reader) : null;
    }

    public async Task<bool> ExisteNombreAsync(
        string nombreUsuario, long? excluirId = null, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            SELECT COUNT(*) FROM usuario
            WHERE nombre_usuario = $nombre COLLATE NOCASE
              AND ($excluir = 0 OR id <> $excluir);
            """;
        cmd.Parameters.AddWithValue("$nombre", nombreUsuario.Trim());
        cmd.Parameters.AddWithValue("$excluir", excluirId ?? 0);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct)) > 0;
    }

    public async Task<int> CountAsync(CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM usuario;";
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task<long> InsertAsync(Usuario usuario, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO usuario
                (nombre_usuario, nombre_visible, password_hash, password_salt,
                 sin_password, activo, creado_en, ultimo_acceso)
            VALUES
                ($nombre, $visible, $hash, $sal, $sin, $activo, $creado, $acceso);
            SELECT last_insert_rowid();
            """;
        AgregarParametros(cmd, usuario);
        cmd.Parameters.AddWithValue("$creado", Formatear(usuario.CreadoEn == default ? DateTime.Now : usuario.CreadoEn));
        cmd.Parameters.AddWithValue("$acceso", Formatear(usuario.UltimoAcceso));
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task UpdateAsync(Usuario usuario, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = """
            UPDATE usuario SET
                nombre_usuario = $nombre,
                nombre_visible = $visible,
                password_hash  = $hash,
                password_salt  = $sal,
                sin_password   = $sin,
                activo         = $activo
            WHERE id = $id;
            """;
        AgregarParametros(cmd, usuario);
        cmd.Parameters.AddWithValue("$id", usuario.Id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task ActualizarUltimoAccesoAsync(long id, DateTime fecha, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "UPDATE usuario SET ultimo_acceso = $fecha WHERE id = $id;";
        cmd.Parameters.AddWithValue("$fecha", Formatear(fecha));
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cn = await _db.OpenAsync(ct);
        await using var cmd = cn.CreateCommand();
        cmd.CommandText = "DELETE FROM usuario WHERE id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static void AgregarParametros(SqliteCommand cmd, Usuario usuario)
    {
        cmd.Parameters.AddWithValue("$nombre", usuario.NombreUsuario.Trim());
        cmd.Parameters.AddWithValue("$visible", usuario.NombreVisible.Trim());
        cmd.Parameters.AddWithValue("$hash", usuario.PasswordHash);
        cmd.Parameters.AddWithValue("$sal", usuario.PasswordSalt);
        cmd.Parameters.AddWithValue("$sin", usuario.SinPassword ? 1 : 0);
        cmd.Parameters.AddWithValue("$activo", usuario.Activo ? 1 : 0);
    }

    private static Usuario Map(SqliteDataReader r) => new()
    {
        Id = r.GetInt64(0),
        NombreUsuario = Text(r, 1),
        NombreVisible = Text(r, 2),
        PasswordHash = Text(r, 3),
        PasswordSalt = Text(r, 4),
        SinPassword = !r.IsDBNull(5) && r.GetInt32(5) == 1,
        Activo = r.IsDBNull(6) || r.GetInt32(6) == 1,
        CreadoEn = Fecha(r, 7),
        UltimoAcceso = FechaOpcional(r, 8)
    };

    private static string Text(SqliteDataReader r, int i) => r.IsDBNull(i) ? "" : r.GetString(i);

    private const string FormatoFecha = "yyyy-MM-dd HH:mm:ss";

    private static DateTime Fecha(SqliteDataReader r, int i) => FechaOpcional(r, i) ?? default;

    // Rows written before the invariant format may hold the user's culture format; they are still read.
    private static DateTime? FechaOpcional(SqliteDataReader r, int i)
    {
        string texto = Text(r, i);
        if (DateTime.TryParseExact(texto, FormatoFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime valor))
        {
            return valor;
        }
        return DateTime.TryParse(texto, CultureInfo.CurrentCulture, DateTimeStyles.None, out valor) ? valor : null;
    }

    private static string Formatear(DateTime? fecha)
        => fecha?.ToString(FormatoFecha, CultureInfo.InvariantCulture) ?? "";
}