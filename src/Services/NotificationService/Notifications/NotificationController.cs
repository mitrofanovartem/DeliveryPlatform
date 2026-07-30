using System.ComponentModel.DataAnnotations;
using DeliveryPlatform.NotificationService.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeliveryPlatform.NotificationService.Notifications;

[ApiController]
[Route("api/notifications")]
public sealed class NotificationController(NotificationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<Notification>>> GetAll(
        CancellationToken ct,
        [FromQuery, Range(1, 1_000_000)] int page = 1,
        [FromQuery, Range(1, 200)] int pageSize = 50
    ) =>
        Ok(
            await db.Notifications
                .AsNoTracking()
                .OrderByDescending(notification => notification.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToArrayAsync(ct)
        );
}
