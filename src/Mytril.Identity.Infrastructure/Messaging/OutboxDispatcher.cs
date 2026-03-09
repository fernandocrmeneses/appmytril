using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Mytril.Identity.Domain.Enums;
using Mytril.Identity.Infrastructure.Persistence;

namespace Mytril.Identity.Infrastructure.Messaging;

public sealed class OutboxDispatcher(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await DispatchBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox dispatcher failed.");
            }
        }
    }

    private async Task DispatchBatchAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var messages = await dbContext.OutboxMessages
            .Where(x => (x.Status == OutboxStatusEnum.Pending || x.Status == OutboxStatusEnum.Failed)
                        && x.RetryCount < x.MaxRetries)
            .OrderBy(x => x.CreatedAt)
            .Take(50)
            .ToListAsync(ct);

        if (messages.Count == 0)
            return;

        foreach (var message in messages)
        {
            try
            {
                message.Status = OutboxStatusEnum.Processing;
                message.RetryCount++;

                logger.LogInformation(
                    "Dispatching outbox event {EventType} ({EventId})",
                    message.EventType,
                    message.EventId);

                message.Status = OutboxStatusEnum.Processed;
                message.ProcessedAt = DateTime.UtcNow;
                message.ErrorMessage = null;
            }
            catch (Exception ex)
            {
                message.Status = OutboxStatusEnum.Failed;
                message.ErrorMessage = ex.Message;
            }
        }

        await dbContext.SaveChangesAsync(ct);
    }
}

