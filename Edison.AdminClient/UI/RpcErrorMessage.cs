using Grpc.Core;

namespace Edison.AdminClient.UI;

public static class RpcErrorMessage
{
    public static string For(RpcException ex) => ex.StatusCode switch
    {
        StatusCode.Unavailable or StatusCode.DeadlineExceeded =>
            "El servicio de estadísticas no está disponible. Intente de nuevo más tarde.",
        _ => $"Error del servicio de estadísticas: {ex.Status.Detail}"
    };
}
