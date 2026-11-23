namespace Edison.PaymentsClient.Api;

public enum ApiFailure
{
    // No se sabe si el pedido llegó al servidor: se puede repetir con los mismos datos.
    Unreachable,
    SessionExpired,
    Rejected
}

public class ApiException : Exception
{
    public ApiFailure Failure { get; }

    public ApiException(ApiFailure failure, string message) : base(message)
    {
        Failure = failure;
    }
}
