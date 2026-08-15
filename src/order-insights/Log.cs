// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Logging;

namespace OrderInsights;

internal static partial class Log
{
    [LoggerMessage(Level = LogLevel.Information, EventName = "order-insights.kafka.connecting", Message = "Connecting to Kafka at {servers}.")]
    internal static partial void KafkaConnecting(ILogger logger, string servers);

    [LoggerMessage(Level = LogLevel.Information, EventName = "order-insights.projection.stored", Message = "Stored order insights projection {orderId} with {itemCount} items.")]
    internal static partial void ProjectionStored(ILogger logger, string orderId, int itemCount);

    [LoggerMessage(Level = LogLevel.Warning, EventName = "order-insights.kafka.consume_failed", Message = "Kafka consume failed.")]
    internal static partial void ConsumeFailed(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, EventName = "order-insights.order.invalid", Message = "Skipped an invalid order event.")]
    internal static partial void InvalidOrderSkipped(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, EventName = "order-insights.projection.failed", Message = "Order insights projection failed and will be retried.")]
    internal static partial void ProjectionFailed(ILogger logger);
}
