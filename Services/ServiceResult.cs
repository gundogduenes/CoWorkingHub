namespace CoWorkingHub.Services;

// The services' answer to "did it succeed, and if not, why?". The controller shows the error message on screen.
public class ServiceResult
{
    public bool Succeeded { get; }
    public string? Error { get; }

    private ServiceResult(bool succeeded, string? error)
    {
        Succeeded = succeeded;
        Error = error;
    }

    public static ServiceResult Success() => new(true, null);
    public static ServiceResult Fail(string error) => new(false, error);
}
