using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Services.Email;
using CoWorkingHub.ViewModels.Contact;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CoWorkingHub.Services.Contact;

public class ContactService(AppDbContext db, IEmailSender emailSender, ILinkService linkService, IOptions<EmailOptions> emailOptions) : IContactService
{
    private const int PageSize = 20;

    public async Task SendAsync(ContactViewModel model, Guid? userId)
    {
        var message = new ContactMessage
        {
            UserId = userId,
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim(),
            Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
            Subject = model.Subject!,
            UserType = model.UserType,
            Message = model.Message.Trim()
        };
        db.ContactMessages.Add(message);
        await db.SaveChangesAsync();

        var link = linkService.Action("Details", "Messages", new { area = "Admin", id = message.Id });
        await emailSender.SendAsync(emailOptions.Value.ContactToEmail, $"New message: {message.Subject}",
            EmailTemplates.ContactMessage(message.FullName, message.Email, message.Phone, message.Subject, message.Message, link));
    }

    public async Task<AdminContactIndexViewModel> GetAdminListAsync(bool unreadOnly, string? query, int page)
    {
        var messages = db.ContactMessages.AsQueryable();
        if (unreadOnly)
        {
            messages = messages.Where(m => m.ReadAt == null);
        }

        query = string.IsNullOrWhiteSpace(query) ? null : query.Trim();
        if (query is not null)
        {
            var text = $"%{query}%";
            messages = messages.Where(m => EF.Functions.ILike(m.FullName, text)
                || EF.Functions.ILike(m.Email, text)
                || EF.Functions.ILike(m.Subject, text)
                || EF.Functions.ILike(m.Message, text));
        }

        var totalCount = await messages.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await messages
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(m => new ContactMessageItemViewModel
            {
                Id = m.Id,
                FullName = m.FullName,
                Email = m.Email,
                Subject = m.Subject,
                Preview = m.Message.Length > 120 ? m.Message.Substring(0, 120) + "..." : m.Message,
                CreatedAt = m.CreatedAt,
                IsRead = m.ReadAt != null
            })
            .ToListAsync();

        return new AdminContactIndexViewModel
        {
            UnreadOnly = unreadOnly,
            Query = query,
            UnreadCount = await GetUnreadCountAsync(),
            TotalCount = totalCount,
            Items = items,
            Page = page,
            TotalPages = totalPages
        };
    }

    public Task<int> GetUnreadCountAsync()
    {
        return db.ContactMessages.CountAsync(m => m.ReadAt == null);
    }

    public async Task<ContactMessageDetailsViewModel?> OpenAsync(Guid id)
    {
        var message = await db.ContactMessages.FirstOrDefaultAsync(m => m.Id == id);
        if (message is null)
        {
            return null;
        }

        if (message.ReadAt is null)
        {
            message.ReadAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        return new ContactMessageDetailsViewModel
        {
            Id = message.Id,
            FullName = message.FullName,
            Email = message.Email,
            Phone = message.Phone,
            Subject = message.Subject,
            UserType = message.UserType,
            Message = message.Message,
            HasAccount = message.UserId != null,
            CreatedAt = message.CreatedAt,
            ReadAt = message.ReadAt
        };
    }

    public async Task<ServiceResult> MarkUnreadAsync(Guid id)
    {
        var updated = await db.ContactMessages
            .Where(m => m.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.ReadAt, (DateTime?)null));
        if (updated == 0)
        {
            return ServiceResult.Fail("Message not found.");
        }

        return ServiceResult.Success();
    }
}
