// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Hosting;

namespace OrderInsights;

internal sealed class PendingEnrichmentWorker(
    OrderInsightProjectionStore projectionStore,
    EnrichmentService enrichmentService) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var orderIds = await projectionStore.GetOrdersNeedingEnrichmentAsync(stoppingToken);
                foreach (var orderId in orderIds)
                {
                    try
                    {
                        await enrichmentService.EnrichAsync(orderId, stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        return;
                    }
                    catch
                    {
                        // Keep one transient order failure from terminating the hosted service.
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch
            {
                // Retry a transient projection-store failure on the next bounded poll.
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }
}
