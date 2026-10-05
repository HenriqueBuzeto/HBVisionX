using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Communication.Providers;

public sealed class SmsProvider : ICommunicationProvider
{
    public string Channel => "sms";

    public async Task<CommunicationResponse> SendAsync(CommunicationRequest request, CancellationToken cancellationToken)
    {
        await Task.Delay(10, cancellationToken);

        if (request.Recipient.Contains("sms_fail") || request.Recipient.Contains("twilio_error"))
        {
            return new CommunicationResponse(false, null, "Twilio SMS provider returned status 400", "{\"code\": 21211}");
        }

        return new CommunicationResponse(
            Success: true,
            ProviderMessageId: "twilio_msg_" + Guid.NewGuid().ToString("N"),
            ErrorMessage: null,
            ProviderResponseJson: "{\"status\": \"QUEUED\", \"sid\": \"simulated_sms_sid\"}"
        );
    }
}
