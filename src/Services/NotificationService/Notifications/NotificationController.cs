using DeliveryPlatform.NotificationService.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.NotificationService.Notifications;

[ApiController]
[Route("api/notifications")]
public sealed class NotificationController(NotificationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<Notification>>> GetAll(CancellationToken ct) =>
        Ok(await db.Notifications.AsNoTracking().OrderByDescending(x => x.SentAt).ToArrayAsync(ct));
}
