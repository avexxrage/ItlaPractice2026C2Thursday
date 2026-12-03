using System.Net;

namespace VehicleRental.API.Services;

/// <summary>Correos transaccionales en HTML sencillo (compatible con la mayoría de clientes de correo).</summary>
public static class EmailTemplates
{
    public static (string Subject, string Html) ConfirmEmail(string appName, string firstName, string code)
        => ($"{code} es tu código de verificación de {appName}",
            Layout(appName, $"Hola, {Encode(firstName)}",
                "Usa este código para confirmar tu correo. Vence en 30 minutos.",
                code,
                "Si no creaste una cuenta, ignora este mensaje."));

    public static (string Subject, string Html) ResetPassword(string appName, string firstName, string code)
        => ($"Código para restablecer tu contraseña de {appName}",
            Layout(appName, $"Hola, {Encode(firstName)}",
                "Recibimos una solicitud para restablecer tu contraseña. Usa este código; vence en 15 minutos.",
                code,
                "Si no fuiste tú, ignora este mensaje: tu contraseña no cambiará."));

    public static (string Subject, string Html) Notice(string appName, string title, string body, string? actionUrl)
        => ($"{title} · {appName}",
            Layout(appName, Encode(title), Encode(body), null,
                actionUrl is null ? "" : $"<a href=\"{Encode(actionUrl)}\" style=\"color:#0f766e\">Abrir en {Encode(appName)}</a>"));

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    private static string Layout(string appName, string heading, string text, string? code, string footer) => $"""
        <div style="font-family:Arial,Helvetica,sans-serif;max-width:480px;margin:0 auto;padding:24px;color:#1f2937">
          <p style="font-size:20px;font-weight:bold;color:#0f766e;margin:0 0 16px">{Encode(appName)}</p>
          <p style="font-size:18px;margin:0 0 8px">{heading}</p>
          <p style="font-size:15px;line-height:1.5;margin:0 0 16px">{text}</p>
          {(code is null ? "" : $"<p style=\"font-size:32px;letter-spacing:8px;font-weight:bold;background:#f1f5f9;padding:16px;text-align:center;border-radius:12px\">{Encode(code)}</p>")}
          <p style="font-size:13px;color:#6b7280;margin-top:24px">{footer}</p>
        </div>
        """;
}
