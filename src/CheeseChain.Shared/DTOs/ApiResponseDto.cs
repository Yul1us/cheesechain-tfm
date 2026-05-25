namespace CheeseChain.Shared.DTOs;

/// <summary>
/// Envoltorio estándar para todas las respuestas de la API de CheeseChain.
/// Proporciona consistencia en el formato de respuesta para el frontend y sistemas externos.
/// </summary>
/// <typeparam name="T">Tipo del payload de datos devuelto.</typeparam>
public class ApiResponseDto<T>
{
    /// <summary>Indica si la operación fue exitosa.</summary>
    public bool Success { get; set; }

    /// <summary>Payload de datos (puede ser null en caso de error).</summary>
    public T? Data { get; set; }

    /// <summary>Mensaje descriptivo de la operación o del error.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Lista de errores de validación (opcional).</summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>Marca de tiempo UTC de la respuesta.</summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>Crea una respuesta exitosa con datos.</summary>
    public static ApiResponseDto<T> Ok(T data, string message = "OK") =>
        new() { Success = true, Data = data, Message = message };

    /// <summary>Crea una respuesta de error sin datos.</summary>
    public static ApiResponseDto<T> Fail(string message, List<string>? errors = null) =>
        new() { Success = false, Message = message, Errors = errors ?? new() };
}

/// <summary>
/// Envoltorio de respuesta para operaciones que no devuelven datos (solo éxito/error).
/// </summary>
public class ApiResponseDto : ApiResponseDto<object>
{
    /// <summary>Crea una respuesta exitosa sin datos.</summary>
    public static ApiResponseDto OkNoData(string message = "OK") =>
        new() { Success = true, Message = message };

    /// <summary>Crea una respuesta de error sin datos.</summary>
    public static new ApiResponseDto Fail(string message, List<string>? errors = null) =>
        new() { Success = false, Message = message, Errors = errors ?? new() };
}
