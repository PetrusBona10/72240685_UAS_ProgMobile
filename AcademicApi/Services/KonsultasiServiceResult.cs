namespace AcademicApi.Services;

public sealed class KonsultasiServiceResult<T>
{
    private KonsultasiServiceResult(bool success, int statusCode, T? data, string? message)
    {
        Success = success;
        StatusCode = statusCode;
        Data = data;
        Message = message;
    }

    public bool Success { get; }
    public int StatusCode { get; }
    public T? Data { get; }
    public string? Message { get; }

    public static KonsultasiServiceResult<T> Ok(T data, int statusCode = StatusCodes.Status200OK)
    {
        return new KonsultasiServiceResult<T>(true, statusCode, data, null);
    }

    public static KonsultasiServiceResult<T> Fail(int statusCode, string message)
    {
        return new KonsultasiServiceResult<T>(false, statusCode, default, message);
    }
}
