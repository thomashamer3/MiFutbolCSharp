namespace MiFutbolC.Infrastructure;

/// <summary>
/// Pequeño punto único para ejecutar trabajo de base de datos, archivos o
/// CPU fuera del hilo de interfaz y mantener la ventana respondiendo.
/// </summary>
public static class AsyncBackground
{
    public static Task<T> EjecutarAsync<T>(
        Func<Task<T>> trabajo, CancellationToken ct = default)
        => Task.Run(trabajo, ct);

    public static Task EjecutarAsync(
        Func<Task> trabajo, CancellationToken ct = default)
        => Task.Run(trabajo, ct);
}
