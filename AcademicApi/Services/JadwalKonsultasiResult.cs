namespace AcademicApi.Services;

public sealed class JadwalKonsultasiResult<T>
{
    private JadwalKonsultasiResult(bool success, int statusCode, T? data, string? message)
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

    public static JadwalKonsultasiResult<T> Ok(T data, int statusCode = StatusCodes.Status200OK)
    {
        return new JadwalKonsultasiResult<T>(true, statusCode, data, null);
    }

    public static JadwalKonsultasiResult<T> Fail(int statusCode, string message)
    {
        return new JadwalKonsultasiResult<T>(false, statusCode, default, message);
    }
}
