using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Communication.Providers;

public sealed class EmailProvider : ICommunicationProvider
{
    public string Channel => "email";

    public async Task<CommunicationResponse> SendAsync(CommunicationRequest request, CancellationToken cancellationToken)
    {
        await Task.Delay(10, cancellationToken);

        if (request.Recipient.Contains("email_fail") || request.Recipient.Contains("smtp_error"))
        {
            return new CommunicationResponse(false, null, "SMTP server connection failed", "{\"smtp_code\": 535}");
        }

        return new CommunicationResponse(
            Success: true,
            ProviderMessageId: "smtp_msg_" + Guid.NewGuid().ToString("N"),
            ErrorMessage: null,
            ProviderResponseJson: "{\"status\": \"OK\", \"code\": 250}"
        );
    }
}
