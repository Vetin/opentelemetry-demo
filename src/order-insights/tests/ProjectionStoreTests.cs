// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Oteldemo;
using Xunit;

namespace OrderInsights.Tests;

public class ProjectionStoreTests
{
    [Fact]
    public void SanitizedOrderDoesNotRetainSensitiveOrderFields()
    {
        var result = new OrderResult
        {
            OrderId = "order-123",
            ShippingTrackingId = "tracking-should-not-escape",
            ShippingAddress = new Address
            {
                StreetAddress = "1 Main Street",
                City = "Sensitive City",
                State = "Sensitive State",
                Country = "Sensitive Country",
                ZipCode = "12345",
            },
            Items =
            {
                new OrderItem
                {
                    Item = new CartItem { ProductId = "product-1", Quantity = 2 },
                    Cost = new Money { CurrencyCode = "USD", Units = 10, Nanos = 0 },
                },
            },
        };

        var sanitized = SanitizedOrderFactory.Create(result);

        Assert.Equal("order-123", sanitized.OrderId);
        Assert.Single(sanitized.Items);
        Assert.Equal("product-1", sanitized.Items[0].ProductId);
        Assert.DoesNotContain(typeof(SanitizedOrder).GetProperties(), property =>
            property.Name.Contains("Shipping", StringComparison.OrdinalIgnoreCase) ||
            property.Name.Contains("Tracking", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task DuplicateDeliveryKeepsOneDurablePendingProjection()
    {
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<OrderInsightsDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        var factory = new PooledDbContextFactory<OrderInsightsDbContext>(options);
        var store = new OrderInsightProjectionStore(factory);
        var order = new SanitizedOrder("order-123", [
            new SanitizedOrderItem("product-1", 2, "USD", 10, 0),
        ]);

        await store.StorePendingAsync(order, CancellationToken.None);
        await store.StorePendingAsync(order, CancellationToken.None);

        await using var db = await factory.CreateDbContextAsync();
        var projection = await db.Orders.Include(candidate => candidate.Items).SingleAsync();
        Assert.Equal(InsightStatus.Pending, projection.Status);
        Assert.Single(projection.Items);
    }

    [Fact]
    public async Task FailedEnrichmentStopsAfterTheBoundedRetryBudget()
    {
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<OrderInsightsDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        var factory = new PooledDbContextFactory<OrderInsightsDbContext>(options);
        var store = new OrderInsightProjectionStore(factory);
        var catalog = new UnavailableCatalogClient();
        var enrichment = new EnrichmentService(store, catalog);
        var order = new SanitizedOrder("order-123", [
            new SanitizedOrderItem("product-1", 2, "USD", 10, 0),
        ]);

        await store.StorePendingAsync(order, CancellationToken.None);
        for (var attempt = 0; attempt < OrderInsightProjectionStore.MaxEnrichmentRounds; attempt++)
        {
            await enrichment.EnrichAsync(order.OrderId, CancellationToken.None);
        }
        await enrichment.EnrichAsync(order.OrderId, CancellationToken.None);

        Assert.Empty(await store.GetOrdersNeedingEnrichmentAsync(CancellationToken.None));
        Assert.Equal(OrderInsightProjectionStore.MaxEnrichmentRounds, catalog.Calls);
        Assert.Equal(
            InsightStatus.Unavailable,
            (await store.GetReadModelAsync(order.OrderId, CancellationToken.None))?.Status);
    }

    private sealed class UnavailableCatalogClient : IProductCatalogClient
    {
        internal int Calls { get; private set; }

        public Task<CatalogProduct?> GetProductAsync(
            string productId,
            CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult<CatalogProduct?>(null);
        }
    }
}
