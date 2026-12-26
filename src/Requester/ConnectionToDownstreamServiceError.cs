using Ocelot.Errors;
using System.Net.Sockets;

namespace Ocelot.Requester;

public class ConnectionToDownstreamServiceError : Error
{
    public ConnectionToDownstreamServiceError(Exception exception)
        : base($"Error connecting to downstream service, exception: {exception}", OcelotErrorCode.ConnectionToDownstreamServiceError, 502)
    {
        IsConnectionRefused = exception is HttpRequestException
        {
            InnerException: SocketException { SocketErrorCode: SocketError.ConnectionRefused },
        };
    }

    internal bool IsConnectionRefused { get; }
}
