// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

using Oteldemo;

namespace OrderInsights;

internal sealed record SanitizedOrder(string OrderId, IReadOnlyList<SanitizedOrderItem> Items);

internal sealed record SanitizedOrderItem(
    string ProductId,
    int Quantity,
    string CurrencyCode,
    long CostUnits,
    int CostNanos);

internal sealed record CatalogProduct(string Name, IReadOnlyList<string> Categories);

internal sealed record OrderInsightsResponse(string Status, int ItemCount, IReadOnlyList<string> Categories);

internal static class InsightStatus
{
    internal const string Pending = "pending";
    internal const string Ready = "ready";
    internal const string Unavailable = "unavailable";
}

internal static class SanitizedOrderFactory
{
    internal static SanitizedOrder Create(OrderResult order)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (string.IsNullOrWhiteSpace(order.OrderId))
        {
            throw new InvalidDataException("The order is missing an order ID.");
        }

        var items = order.Items.Select(item =>
        {
            if (item.Item is null || item.Cost is null || string.IsNullOrWhiteSpace(item.Item.ProductId))
            {
                throw new InvalidDataException("The order contains an invalid item.");
            }

            return new SanitizedOrderItem(
                item.Item.ProductId,
                checked((int)item.Item.Quantity),
                item.Cost.CurrencyCode,
                item.Cost.Units,
                item.Cost.Nanos);
        }).ToArray();

        return new SanitizedOrder(order.OrderId, items);
    }
}
