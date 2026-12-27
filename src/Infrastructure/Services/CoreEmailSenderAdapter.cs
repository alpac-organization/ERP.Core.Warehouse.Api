using Microsoft.Extensions.Logging;
using ERP.Core.Application.Commons.Interfaces.Notifications;
using ERP.Core.Notification.Application.Commons.Interfaces;
using ERP.Core.Notification.Domain.Entities;

namespace ERP.Core.Warehouse.Api.Infrastructure.Services
{
    public sealed class CoreEmailSenderAdapter(
        IEmailNotificationService _emailService,
        ILogger<CoreEmailSenderAdapter> _logger) : ICoreEmailSender
    {
        public async Task<bool> SendHtmlEmailAsync(
            string toEmail,
            string subject,
            string htmlBody,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
                return false;

            try
            {
                var message = new EmailMessage
                {
                    Subject = subject,
                    Body = htmlBody,
                    IsHtml = true
                };
                message.AddTo(toEmail.Trim());

                var sent = await _emailService.SendAsync(message, cancellationToken);
                if (!sent)
                {
                    _logger.LogWarning("CoreEmailSenderAdapter: IEmailNotificationService.SendAsync devolvió false para {Email}. Verifica EmailSettings.", toEmail);
                }

                return sent;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CoreEmailSenderAdapter: error enviando correo a {Email}.", toEmail);
                return false;
            }
        }
    }
}
