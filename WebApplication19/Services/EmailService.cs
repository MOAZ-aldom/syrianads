using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace SyrianAds.Services
{
    public class EmailService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration config, ILogger<EmailService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task SendVerificationEmailAsync(string toEmail, string toName, string code)
        {
            var settings = _config.GetSection("EmailSettings");

            var smtpHost = settings["SmtpHost"];
            var smtpPort = settings["SmtpPort"];
            var senderEmail = settings["SenderEmail"];
            var senderName = settings["SenderName"];
            var password = settings["Password"];

            if (string.IsNullOrEmpty(smtpHost) || string.IsNullOrEmpty(senderEmail) || string.IsNullOrEmpty(password))
            {
                _logger.LogWarning("EmailSettings غير مكتملة في appsettings.json");
                throw new InvalidOperationException("إعدادات البريد الإلكتروني غير مكتملة");
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(senderName ?? "المنصة السورية", senderEmail));
            message.To.Add(new MailboxAddress(toName, toEmail));
            message.Subject = "رمز تفعيل حسابك — المنصة السورية للإعلانات";

            message.Body = new TextPart("html")
            {
                Text = $@"
<!DOCTYPE html>
<html dir='rtl' lang='ar'>
<head><meta charset='UTF-8'></head>
<body style='margin:0;padding:0;background:#f0f2f5;font-family:Arial,sans-serif;'>
  <table width='100%' cellpadding='0' cellspacing='0'>
    <tr><td align='center' style='padding:40px 20px;'>
      <table width='520' cellpadding='0' cellspacing='0' style='background:white;border-radius:16px;overflow:hidden;box-shadow:0 4px 24px rgba(0,0,0,0.08);'>
        <!-- Header -->
        <tr>
          <td style='background:linear-gradient(135deg,#7c3aed,#4f46e5);padding:30px;text-align:center;'>
            <h1 style='color:white;margin:0;font-size:1.6rem;font-weight:900;'>المنصة السورية للإعلانات</h1>
            <p style='color:rgba(255,255,255,0.7);margin:6px 0 0;font-size:0.9rem;'>بيع واشترِ بكل ثقة وأمان</p>
          </td>
        </tr>
        <!-- Body -->
        <tr>
          <td style='padding:36px 32px;'>
            <h2 style='color:#1e293b;margin:0 0 10px;font-size:1.2rem;'>مرحباً {toName} 👋</h2>
            <p style='color:#64748b;line-height:1.8;margin:0 0 24px;'>
              شكراً لتسجيلك في المنصة السورية للإعلانات.<br>
              أدخل رمز التحقق التالي لإتمام تفعيل حسابك:
            </p>
            <!-- Code Box -->
            <div style='background:#f8f5ff;border:2px dashed #7c3aed;border-radius:12px;padding:24px;text-align:center;margin:0 0 24px;'>
              <p style='font-size:2.8rem;font-weight:900;color:#7c3aed;letter-spacing:14px;margin:0;font-family:monospace;'>{code}</p>
              <p style='color:#94a3b8;font-size:0.82rem;margin:10px 0 0;'>
                ⏱ صالح لمدة <strong>15 دقيقة</strong> فقط
              </p>
            </div>
            <p style='color:#94a3b8;font-size:0.82rem;margin:0;border-top:1px solid #f1f5f9;padding-top:16px;'>
              إذا لم تقم بإنشاء هذا الحساب، تجاهل هذا البريد بأمان.
            </p>
          </td>
        </tr>
        <!-- Footer -->
        <tr>
          <td style='background:#f8fafc;padding:16px 32px;text-align:center;border-top:1px solid #e2e8f0;'>
            <p style='color:#94a3b8;font-size:0.78rem;margin:0;'>© {DateTime.UtcNow.Year} المنصة السورية للإعلانات — جميع الحقوق محفوظة</p>
          </td>
        </tr>
      </table>
    </td></tr>
  </table>
</body>
</html>"
            };

            try
            {
                using var smtp = new SmtpClient();
                // Auto يختار TLS/SSL تلقائياً بناءً على المنفذ
                await smtp.ConnectAsync(smtpHost, int.Parse(smtpPort!), SecureSocketOptions.Auto);
                await smtp.AuthenticateAsync(senderEmail, password);
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);
                _logger.LogInformation("تم إرسال كود التحقق إلى {Email}", toEmail);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "فشل إرسال الإيميل إلى {Email}. الخطأ: {Error}", toEmail, ex.Message);
                throw;
            }
        }
    }
}