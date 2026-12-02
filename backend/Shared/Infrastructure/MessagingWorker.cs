using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace BobbyGames.Shared.Infrastructure;

// Each worker owns its connection/channel. A scoped DbContext is used for each transaction.
public sealed class MessagingWorker<TDb>(IServiceScopeFactory scopes, IConfiguration configuration,
    ILogger<MessagingWorker<TDb>> logger) : BackgroundService where TDb : MessagingDbContext
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var service = configuration["ServiceName"] ?? throw new InvalidOperationException("ServiceName is required");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var factory = new ConnectionFactory
                {
                    Uri = new Uri(configuration["RabbitMq:Uri"] ?? throw new InvalidOperationException("RabbitMq:Uri is required")),
                    AutomaticRecoveryEnabled = false,
                    RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
                };
                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(
                    new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), stoppingToken);
                foreach (var name in new[] { "catalog", "basket", "ordering" })
                {
                    await channel.QueueDeclareAsync(name + ".dead", true, false, false, cancellationToken: stoppingToken);
                    await channel.QueueDeclareAsync(name, true, false, false,
                        new Dictionary<string, object?> { ["x-dead-letter-exchange"] = "", ["x-dead-letter-routing-key"] = name + ".dead" },
                        cancellationToken: stoppingToken);
                }

                while (!stoppingToken.IsCancellationRequested && connection.IsOpen)
                {
                    await PublishOutboxAsync(channel, stoppingToken);
                    var delivery = await channel.BasicGetAsync(service, false, stoppingToken);
                    if (delivery is null) { await Task.Delay(250, stoppingToken); continue; }

                    var handled = false;
                    for (var attempt = 0; attempt < 3 && !handled; attempt++)
                    {
                        try
                        {
                            var envelope = JsonSerializer.Deserialize<BusEnvelope>(delivery.Body.Span)
                                ?? throw new InvalidOperationException("Empty message");
                            await HandleAsync(envelope, stoppingToken);
                            handled = true;
                        }
                        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                        // Closing the channel returns the unacknowledged delivery to its queue.
                        catch (Exception exception) when (DatabaseAvailability.IsTransient(exception)) { throw; }
                        catch (Exception exception)
                        {
                            logger.LogError(exception, "Message failed in {Service}, attempt {Attempt}", service, attempt + 1);
                            await Task.Delay(TimeSpan.FromSeconds(attempt + 1), stoppingToken);
                        }
                    }
                    if (handled) await channel.BasicAckAsync(delivery.DeliveryTag, false, stoppingToken);
                    else await channel.BasicRejectAsync(delivery.DeliveryTag, false, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Messaging unavailable; reconnecting in five seconds");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task HandleAsync(BusEnvelope message, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();
        await db.AtomicAsync("inbox:" + message.MessageId, async () =>
        {
            if (await db.Inbox.AnyAsync(x => x.Id == message.MessageId, cancellationToken)) return false;
            await scope.ServiceProvider.GetRequiredService<IMessageHandler>().HandleAsync(message, cancellationToken);
            db.Inbox.Add(new InboxMessage { Id = message.MessageId });
            return true;
        }, cancellationToken);
    }

    private async Task PublishOutboxAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();
        await db.AtomicAsync("outbox-publisher", async () =>
        {
            var messages = await db.Outbox.Where(x => x.SentAt == null).OrderBy(x => x.CreatedAt).Take(20).ToListAsync(cancellationToken);
            foreach (var message in messages)
            {
                await channel.BasicPublishAsync("", message.Destination, true,
                    new BasicProperties { Persistent = true, ContentType = "application/json", MessageId = message.Id.ToString() },
                    Encoding.UTF8.GetBytes(message.Payload), cancellationToken);
                message.SentAt = DateTimeOffset.UtcNow;
            }
            return messages.Count;
        }, cancellationToken);
    }
}
