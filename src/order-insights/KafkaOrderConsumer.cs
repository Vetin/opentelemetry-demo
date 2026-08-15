// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

using Confluent.Kafka;
using Google.Protobuf;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Oteldemo;

namespace OrderInsights;

internal sealed class KafkaOrderConsumer : BackgroundService
{
    private readonly ILogger<KafkaOrderConsumer> logger;
    private readonly OrderInsightProjectionStore projectionStore;
    private readonly EnrichmentService enrichmentService;
    private readonly IConsumer<Ignore, byte[]> consumer;

    internal KafkaOrderConsumer(
        IConfiguration configuration,
        ILogger<KafkaOrderConsumer> logger,
        OrderInsightProjectionStore projectionStore,
        EnrichmentService enrichmentService)
    {
        this.logger = logger;
        this.projectionStore = projectionStore;
        this.enrichmentService = enrichmentService;

        var brokers = configuration["KAFKA_ADDR"]
            ?? throw new InvalidOperationException("KAFKA_ADDR is required.");
        var topic = configuration["KAFKA_TOPIC"] ?? "orders";

        consumer = new ConsumerBuilder<Ignore, byte[]>(new ConsumerConfig
        {
            GroupId = "order-insights",
            BootstrapServers = brokers,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            EnableAutoOffsetStore = false,
        }).Build();
        consumer.Subscribe(topic);
        Log.KafkaConnecting(logger, brokers);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<Ignore, byte[]> result;
                try
                {
                    result = consumer.Consume(stoppingToken);
                }
                catch (ConsumeException)
                {
                    Log.ConsumeFailed(logger);
                    continue;
                }

                SanitizedOrder order;
                try
                {
                    var parsedOrder = OrderResult.Parser.ParseFrom(result.Message.Value);
                    order = SanitizedOrderFactory.Create(parsedOrder);
                }
                catch (Exception exception) when (
                    exception is InvalidProtocolBufferException or InvalidDataException or OverflowException)
                {
                    Log.InvalidOrderSkipped(logger);
                    consumer.Commit(result);
                    continue;
                }

                var settled = false;
                while (!settled && !stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        await projectionStore.StorePendingAsync(order, stoppingToken);
                        await enrichmentService.EnrichAsync(order.OrderId, stoppingToken);
                        consumer.Commit(result);
                        Log.ProjectionStored(logger, order.OrderId, order.Items.Count);
                        settled = true;
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch
                    {
                        Log.ProjectionFailed(logger);
                        // Retry this exact record; consuming another offset before settlement could
                        // let a later commit skip the failed order.
                        await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    }
                }
            }
        }
        finally
        {
            consumer.Close();
            consumer.Dispose();
        }
    }
}
