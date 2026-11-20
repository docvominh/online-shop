using Azure;
using Azure.Communication.Email;

using Microsoft.Extensions.Options;

namespace Identity.Api.Email;

// Azure Communication Services, as in custom-electrical. A failed send is logged, not thrown: the account is already
// saved, and the user can ask for the email again (forgot password).
public sealed class AzureEmailSender(EmailClient client, IOptions<EmailOptions> options, ILogger<AzureEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(string to, string subject, string html, CancellationToken cancellationToken)
    {
        try
        {
            var operation = await client.SendAsync(
                WaitUntil.Started,
                new EmailMessage(options.Value.SenderAddress, to, new EmailContent(subject) { Html = html }),
                cancellationToken
            );
            logger.LogInformation("Email '{Subject}' queued, operation {OperationId}", subject, operation.Id);
        }
        catch (RequestFailedException exception)
        {
            logger.LogError(exception, "Email '{Subject}' failed: {ErrorCode}", subject, exception.ErrorCode);
        }
    }
}
