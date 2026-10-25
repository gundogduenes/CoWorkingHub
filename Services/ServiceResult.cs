namespace CoWorkingHub.Services;

// Result of a service call; Error is shown to the user.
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
