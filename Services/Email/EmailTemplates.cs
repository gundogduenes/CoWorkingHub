using System.Net;

namespace CoWorkingHub.Services.Email;

// HTML bodies of the emails (inline styles, because mail apps ignore <style> and classes)
public static class EmailTemplates
{
    public static string ConfirmEmail(string firstName, string link)
    {
        var content = Text($"Hi {Encode(firstName)}, please verify your email address to sign in to CoWorkingHub.")
            + Button("Verify email", link)
            + Expiry("Valid for 24 hours")
            + LinkFallback(link);

        return Layout("Verify your email address", "Verify your email", content,
            "Didn't create an account? You can ignore this email.");
    }

    public static string ResetPassword(string firstName, string link)
    {
        var content = Text($"Hi {Encode(firstName)}, we received a request to reset your password.")
            + Button("Reset password", link)
            + Expiry("Valid for 1 hour")
            + LinkFallback(link);

        return Layout("Reset your CoWorkingHub password", "Reset your password", content,
            "Didn't ask for this? Ignore this email and your password stays the same.");
    }

    public static string StaffInvitation(string venueName, string invitedByName, string link, bool hasAccount)
    {
        var text = $"{Encode(invitedByName)} invited you to join the staff of <strong>{Encode(venueName)}</strong>.";
        if (!hasAccount)
        {
            text += " Create an account with this email address, verify it, then accept the invitation on My Invitations.";
        }

        var content = Text(text)
            + Button(hasAccount ? "See invitation" : "Create account", link)
            + Expiry("Valid for 7 days")
            + LinkFallback(link);

        return Layout($"Staff invitation from {Encode(venueName)}", "You're invited", content,
            "Not expecting this? You can ignore this email.");
    }

    public static string CompanyInvitation(string companyName, string invitedByName, string link)
    {
        var content = Text($"{Encode(invitedByName)} invited you to join <strong>{Encode(companyName)}</strong> on CoWorkingHub.")
            + Button("See invitation", link)
            + Expiry("Valid for 7 days")
            + LinkFallback(link);

        return Layout($"Invitation from {Encode(companyName)}", "You're invited", content,
            "Not expecting this? You can ignore this email.");
    }

    public static string ContactMessage(string fullName, string email, string? phone, string subject, string message, string link)
    {
        var details = $"<strong>{Encode(fullName)}</strong> ({Encode(email)}";
        if (phone is not null)
        {
            details += $", {Encode(phone)}";
        }
        details += $") sent a message about <strong>{Encode(subject)}</strong>.";

        var content = Text(details)
            + Text(Encode(message).Replace("\n", "<br>"))
            + Button("Open in admin panel", link)
            + LinkFallback(link);

        return Layout($"New message from {Encode(fullName)}", "New contact message", content,
            "Reply to the sender from the admin panel or straight to their email address.");
    }

    // action: "delete your account" or "close your company"
    public static string ActionCode(string firstName, string code, string action)
    {
        var digits = "";
        foreach (var digit in code)
        {
            digits += $"""<td style="padding:0 4px;"><span style="display:inline-block;width:44px;height:54px;line-height:54px;border-radius:10px;background-color:#f8f9ff;border:1px solid #dbe2ef;font-size:28px;font-weight:bold;color:#131b2e;text-align:center;">{Encode(digit.ToString())}</span></td>""";
        }

        var content = Text($"Hi {Encode(firstName)}, enter this code to {Encode(action)}.")
            + $"""<table role="presentation" cellpadding="0" cellspacing="0" align="center" style="margin:26px auto 14px;"><tr>{digits}</tr></table>"""
            + Expiry("Expires in 3 minutes");

        // The preview line also carries the code, so mail apps can offer "Copy code"
        return Layout($"Your verification code is {Encode(code)}", "Your verification code", content,
            "Didn't ask for this? Ignore this email and nothing will change. Never share this code.");
    }


    // Hours of one day, or the days of a private office rental (it ends at midnight)
    private static string TimeRow(DateTime start, DateTime end)
    {
        if (start.TimeOfDay == TimeSpan.Zero && end.TimeOfDay == TimeSpan.Zero && end > start.AddDays(1))
        {
            return Row("Until", end.AddDays(-1).ToString("ddd, d MMM yyyy"));
        }

        return Row("Time", $"{start:HH:mm} - {end:HH:mm}");
    }

    public static string BookingConfirmed(string firstName, string venueName, string spaceName, string address,
        DateTime start, DateTime end, string payment, string link)
    {
        var content = Status("&#10003; Confirmed", "#e6f4ea", "#1e7b3a")
            + Text($"Hi {Encode(firstName)}, your booking at <strong>{Encode(venueName)}</strong> is confirmed.")
            + Details(
                Row("Space", Encode(spaceName)),
                Row("Date", start.ToString("ddd, d MMM yyyy")),
                TimeRow(start, end),
                Row("Address", Encode(address)),
                Row("Paid", Encode(payment)))
            + Button("View booking", link)
            + Hint("Check in at the venue by scanning the QR code on the kiosk.");

        return Layout($"Booking confirmed: {Encode(venueName)}, {start:d MMM HH:mm}", "Your booking is confirmed", content,
            "You can cancel from My bookings until the booking starts.");
    }

    public static string BookingReminder(string firstName, string venueName, string spaceName, string address,
        DateTime start, DateTime end, string link)
    {
        var content = Status("&#9201; Starts soon", "#fff1e6", "#b84f00")
            + Text($"Hi {Encode(firstName)}, your booking at <strong>{Encode(venueName)}</strong> starts at <strong>{start:HH:mm}</strong>.")
            + Details(
                Row("Space", Encode(spaceName)),
                Row("Date", start.ToString("ddd, d MMM yyyy")),
                TimeRow(start, end),
                Row("Address", Encode(address)))
            + Button("View booking", link)
            + Hint("Scan the QR code on the kiosk when you arrive.");

        return Layout($"Reminder: {Encode(venueName)} at {start:HH:mm}", "See you soon", content,
            "Can't make it? Cancel from My bookings before it starts.");
    }

    // refund: null when nothing is returned; reason: null when the customer cancelled
    public static string BookingCancelled(string firstName, string venueName, string spaceName,
        DateTime start, DateTime end, string? refund, string? reason, string link)
    {
        var rows = new List<string>
        {
            Row("Space", Encode(spaceName)),
            Row("Date", start.ToString("ddd, d MMM yyyy")),
            TimeRow(start, end)
        };
        if (reason is not null)
        {
            rows.Add(Row("Reason", Encode(reason)));
        }
        if (refund is not null)
        {
            rows.Add(Row("Refund", $"""<span style="color:#1e7b3a;">{Encode(refund)}</span>"""));
        }

        var content = Status("&#10005; Cancelled", "#fdecec", "#b42318")
            + Text($"Hi {Encode(firstName)}, your booking at <strong>{Encode(venueName)}</strong> has been cancelled.")
            + Details(rows.ToArray())
            + (refund is not null ? Hint("Card refunds can take 3-5 business days to appear.") : "")
            + Button("Find another space", link);

        return Layout($"Booking cancelled: {Encode(venueName)}, {start:d MMM}", "Booking cancelled", content,
            "Didn't cancel this? Contact us from the Contact page.");
    }

    public static string ApplicationApproved(string firstName, string venueName, string link)
    {
        var content = Status("&#10003; Approved", "#e6f4ea", "#1e7b3a")
            + Text($"Hi {Encode(firstName)}, your application for <strong>{Encode(venueName)}</strong> has been approved.")
            + Text("Your venue is created but not on the site yet. Finish these steps in the venue panel:")
            + Steps(
                "Add photos of your venue",
                "Set your opening hours",
                "Create at least one zone",
                "Add spaces with their prices",
                "Choose a cancellation policy",
                "Press <strong>Go live</strong>")
            + Button("Open venue panel", link);

        return Layout($"Your venue {Encode(venueName)} is approved", "Application approved", content,
            "You are now the manager of this venue.");
    }

    public static string ApplicationRevision(string firstName, string venueName, string note, string link)
    {
        var content = Status("&#9998; Changes requested", "#fff1e6", "#b84f00")
            + Text($"Hi {Encode(firstName)}, we need a few changes to your application for <strong>{Encode(venueName)}</strong>.")
            + Details(Row("Note", Encode(note)))
            + Button("Edit application", link);

        return Layout($"Changes requested: {Encode(venueName)}", "Changes requested", content,
            "Send the application again after the changes.");
    }

    public static string ApplicationRejected(string firstName, string venueName, string note, string link)
    {
        var content = Status("&#10005; Rejected", "#fdecec", "#b42318")
            + Text($"Hi {Encode(firstName)}, your application for <strong>{Encode(venueName)}</strong> was not approved.")
            + Details(Row("Reason", Encode(note)))
            + Button("My applications", link);

        return Layout($"Application not approved: {Encode(venueName)}", "Application not approved", content,
            "Questions? Contact us from the Contact page.");
    }

    // Small coloured pill under the title
    private static string Status(string text, string background, string color)
    {
        return $"""<p style="margin:0 0 14px;"><span style="display:inline-block;padding:5px 12px;border-radius:999px;background-color:{background};color:{color};font-size:12px;font-weight:bold;">{text}</span></p>""";
    }

    // Label / value rows in a soft box
    private static string Details(params string[] rows)
    {
        return $"""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:22px 0 0;border-radius:12px;background-color:#f8f9ff;border:1px solid #dbe2ef;text-align:left;">{string.Concat(rows)}</table>""";
    }

    private static string Row(string label, string value)
    {
        return $"""<tr><td style="padding:10px 16px;font-size:13px;color:#6b7280;white-space:nowrap;vertical-align:top;">{label}</td><td style="padding:10px 16px;font-size:14px;color:#131b2e;font-weight:bold;text-align:right;">{value}</td></tr>""";
    }

    // Numbered list in a soft box; the steps are plain text written in this file
    private static string Steps(params string[] steps)
    {
        var rows = new List<string>();
        for (var i = 0; i < steps.Length; i++)
        {
            var border = i < steps.Length - 1 ? "border-bottom:1px solid #e6eaf3;" : "";
            rows.Add($"""<tr><td style="padding:11px 0 11px 16px;width:28px;vertical-align:middle;{border}"><span style="display:inline-block;width:26px;height:26px;line-height:26px;border-radius:50%;background-color:#fff1e6;color:#b84f00;font-size:13px;font-weight:bold;text-align:center;">{i + 1}</span></td><td style="padding:11px 16px 11px 12px;font-size:14px;color:#131b2e;vertical-align:middle;{border}">{steps[i]}</td></tr>""");
        }

        return $"""<table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin:20px 0 0;border-radius:12px;background-color:#f8f9ff;border:1px solid #dbe2ef;text-align:left;">{string.Concat(rows)}</table>""";
    }

    private static string Hint(string text)
    {
        return $"""<p style="margin:18px 0 0;font-size:13px;line-height:1.5;color:#6b7280;">{text}</p>""";
    }

    private static string Layout(string preview, string title, string content, string note)
    {
        return $"""
            <!doctype html>
            <html>
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta name="color-scheme" content="light only"><meta name="supported-color-schemes" content="light only"></head>
            <body style="margin:0;padding:0;background-color:#f1f4fb;color-scheme:light only;">
            <div style="display:none;max-height:0;overflow:hidden;">{preview}</div>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="padding:32px 12px;font-family:Arial,Helvetica,sans-serif;"><tr><td align="center">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:520px;border-radius:16px;overflow:hidden;background-color:#ffffff;border:1px solid #dbe2ef;">
            <tr><td style="background-color:#131b2e;padding:20px 28px;"><span style="display:inline-block;width:28px;height:28px;border-radius:8px;background-color:#d95f00;color:#ffffff;font-weight:bold;font-size:15px;line-height:28px;text-align:center;vertical-align:middle;">C</span><span style="font-size:18px;font-weight:bold;color:#ffffff;vertical-align:middle;margin-left:8px;">CoWorkingHub</span></td></tr>
            <tr><td style="padding:32px 28px;text-align:center;">
            <h1 style="margin:0 0 8px;font-size:22px;color:#131b2e;">{title}</h1>
            {content}
            </td></tr>
            <tr><td style="background-color:#f8f9ff;padding:16px 28px;border-top:1px solid #dbe2ef;"><p style="margin:0;font-size:13px;line-height:1.5;color:#6b7280;">{note}</p></td></tr>
            </table>
            <table role="presentation" width="100%" style="max-width:520px;"><tr><td style="padding:18px 8px 0;text-align:center;font-size:12px;line-height:1.6;color:#8a93a6;">CoWorkingHub · Find and book coworking spaces</td></tr></table>
            </td></tr></table>
            </body>
            </html>
            """;
    }

    private static string Text(string html)
    {
        return $"""<p style="margin:0;font-size:15px;line-height:1.6;color:#45464d;">{html}</p>""";
    }

    private static string Button(string text, string link)
    {
        return $"""<p style="margin:26px 0 0;"><a href="{Encode(link)}" style="display:inline-block;padding:12px 26px;border-radius:10px;background-color:#d95f00;color:#ffffff;font-size:15px;font-weight:bold;text-decoration:none;">{text}</a></p>""";
    }

    private static string Expiry(string text)
    {
        return $"""<p style="margin:18px 0 0;font-size:13px;color:#b84f00;font-weight:bold;">&#9201; {text}</p>""";
    }

    private static string LinkFallback(string link)
    {
        var url = Encode(link);
        return $"""<p style="margin:22px 0 0;font-size:12px;line-height:1.5;color:#8a93a6;word-break:break-all;">If the button doesn't work, open this link:<br><a href="{url}" style="color:#45464d;">{url}</a></p>""";
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
