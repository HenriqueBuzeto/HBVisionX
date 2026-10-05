using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Communication;

public record CommunicationRequest(
    string Recipient,
    string? Subject,
    string Body,
    string EventType
);

public record CommunicationResponse(
    bool Success,
    string? ProviderMessageId,
    string? ErrorMessage,
    string? ProviderResponseJson
);

public interface ICommunicationProvider
{
    string Channel { get; }
    Task<CommunicationResponse> SendAsync(CommunicationRequest request, CancellationToken cancellationToken);
}
