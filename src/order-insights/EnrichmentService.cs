// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

namespace OrderInsights;

internal sealed class EnrichmentService(
    OrderInsightProjectionStore projectionStore,
    IProductCatalogClient productCatalogClient)
{
    internal async Task EnrichAsync(string orderId, CancellationToken cancellationToken)
    {
        var order = await projectionStore.GetOrderForEnrichmentAsync(orderId, cancellationToken);
        if (order is null)
        {
            return;
        }

        var products = new Dictionary<string, CatalogProduct>(StringComparer.Ordinal);
        foreach (var item in order.Items)
        {
            if (products.ContainsKey(item.ProductId))
            {
                continue;
            }

            var product = await productCatalogClient.GetProductAsync(item.ProductId, cancellationToken);
            if (product is null)
            {
                await projectionStore.MarkUnavailableAsync(order.OrderId, cancellationToken);
                return;
            }

            products.Add(item.ProductId, product);
        }

        await projectionStore.MarkReadyAsync(order.OrderId, products, cancellationToken);
    }
}
