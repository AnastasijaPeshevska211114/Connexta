using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Configuration;
using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace Connexta.Data.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _cfg;
        public EmailSender(IConfiguration cfg) => _cfg = cfg;

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var host = _cfg["Smtp:Host"] ?? throw new InvalidOperationException("Smtp:Host missing");
            var portString = _cfg["Smtp:Port"] ?? "587";
            if (!int.TryParse(portString, out var port)) port = 587;

            var username = _cfg["Smtp:Username"] ?? "";
            var password = _cfg["Smtp:Password"] ?? "";
            var fromAddress = _cfg["Smtp:From"] ?? username;

            using var client = new SmtpClient(host)
            {
                Port = port,
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(username, password)
            };

            using var msg = new MailMessage()
            {
                From = new MailAddress(fromAddress, "Connexta Admin"),
                Subject = subject ?? string.Empty,
                Body = htmlMessage ?? string.Empty,
                IsBodyHtml = true
            };

            if (!string.IsNullOrWhiteSpace(username))
            {
                try
                {
                    msg.ReplyToList.Add(new MailAddress(username));
                }
                catch
                {
                    // ignore invalid reply-to
                }
            }

            msg.To.Add(email);

            try
            {
                await client.SendMailAsync(msg);
            }
            catch (SmtpException ex)
            {
                throw new InvalidOperationException("Failed sending email: " + ex.Message, ex);
            }
        }
    }
}
