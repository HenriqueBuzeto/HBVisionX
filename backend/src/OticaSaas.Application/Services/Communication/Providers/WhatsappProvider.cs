using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Communication.Providers;

public sealed class WhatsappProvider : ICommunicationProvider
{
    public string Channel => "whatsapp";

    public async Task<CommunicationResponse> SendAsync(CommunicationRequest request, CancellationToken cancellationToken)
    {
        await Task.Delay(10, cancellationToken);

        if (request.Recipient.Contains("fail") || request.Recipient.Contains("error"))
        {
            return new CommunicationResponse(false, null, "Evolution API returned status 500", "{\"error\": \"Internal Server Error\"}");
        }

        return new CommunicationResponse(
            Success: true,
            ProviderMessageId: "evolution_msg_" + Guid.NewGuid().ToString("N"),
            ErrorMessage: null,
            ProviderResponseJson: "{\"status\": \"QUEUE\", \"messageId\": \"simulated_id\"}"
        );
    }
}
