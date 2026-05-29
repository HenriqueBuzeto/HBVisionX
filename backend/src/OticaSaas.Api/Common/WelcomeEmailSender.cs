namespace OticaSaas.Api.Common;

using Microsoft.Extensions.Logging;

public interface IWelcomeEmailSender
{
    Task SendWelcomeAsync(
        string toSecondaryEmail,
        string companyName,
        string responsibleName,
        string planCode,
        string internalEmail,
        string accessUrl,
        CancellationToken cancellationToken);
}

public sealed class NoopWelcomeEmailSender : IWelcomeEmailSender
{
    private readonly ILogger<NoopWelcomeEmailSender> _logger;

    public NoopWelcomeEmailSender(ILogger<NoopWelcomeEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendWelcomeAsync(
        string toSecondaryEmail,
        string companyName,
        string responsibleName,
        string planCode,
        string internalEmail,
        string accessUrl,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "[welcome-email] (noop) to={To} company={Company} responsible={Responsible} plan={Plan} internalEmail={InternalEmail} accessUrl={AccessUrl}",
            toSecondaryEmail,
            companyName,
            responsibleName,
            planCode,
            internalEmail,
            accessUrl);

        return Task.CompletedTask;
    }
}
