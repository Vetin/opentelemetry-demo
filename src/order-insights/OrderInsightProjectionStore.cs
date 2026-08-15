// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace OrderInsights;

internal sealed class OrderInsightProjectionStore(IDbContextFactory<OrderInsightsDbContext> contextFactory)
{
    internal const int MaxEnrichmentRounds = 3;

    internal async Task StorePendingAsync(SanitizedOrder order, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await db.Orders
            .Include(candidate => candidate.Items)
            .SingleOrDefaultAsync(candidate => candidate.OrderId == order.OrderId, cancellationToken);

        if (existing is not null)
        {
            return;
        }

        var projection = new OrderInsightEntity
        {
            OrderId = order.OrderId,
            Status = InsightStatus.Pending,
            UpdatedAt = DateTimeOffset.UtcNow,
            Items = order.Items.Select(item => new OrderInsightItemEntity
            {
                OrderId = order.OrderId,
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                ItemCostCurrencyCode = item.CurrencyCode,
                ItemCostUnits = item.CostUnits,
                ItemCostNanos = item.CostNanos,
            }).ToList(),
        };

        db.Orders.Add(projection);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
            })
        {
            db.ChangeTracker.Clear();
            if (!await db.Orders.AnyAsync(
                    candidate => candidate.OrderId == order.OrderId,
                    cancellationToken))
            {
                throw;
            }
        }
    }

    internal async Task<SanitizedOrder?> GetOrderForEnrichmentAsync(string orderId, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var order = await db.Orders
            .AsNoTracking()
            .Include(candidate => candidate.Items)
            .SingleOrDefaultAsync(candidate => candidate.OrderId == orderId, cancellationToken);

        if (
            order is null ||
            order.Status == InsightStatus.Ready ||
            order.EnrichmentAttempts >= MaxEnrichmentRounds)
        {
            return null;
        }

        return new SanitizedOrder(
            order.OrderId,
            order.Items.Select(item => new SanitizedOrderItem(
                item.ProductId,
                item.Quantity,
                item.ItemCostCurrencyCode,
                item.ItemCostUnits,
                item.ItemCostNanos)).ToArray());
    }

    internal async Task MarkReadyAsync(
        string orderId,
        IReadOnlyDictionary<string, CatalogProduct> products,
        CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var order = await db.Orders
            .Include(candidate => candidate.Items)
            .SingleAsync(candidate => candidate.OrderId == orderId, cancellationToken);

        if (order.Status == InsightStatus.Ready)
        {
            return;
        }

        foreach (var item in order.Items)
        {
            var product = products[item.ProductId];
            item.ProductName = product.Name;
            item.Categories = product.Categories.ToList();
        }

        order.Status = InsightStatus.Ready;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await db.Entry(order).ReloadAsync(cancellationToken);
            if (order.Status != InsightStatus.Ready)
            {
                throw;
            }
        }
    }

    internal async Task MarkUnavailableAsync(string orderId, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var order = await db.Orders.SingleAsync(candidate => candidate.OrderId == orderId, cancellationToken);
        if (order.Status == InsightStatus.Ready || order.EnrichmentAttempts >= MaxEnrichmentRounds)
        {
            return;
        }

        order.Status = InsightStatus.Unavailable;
        order.EnrichmentAttempts++;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await db.Entry(order).ReloadAsync(cancellationToken);
            if (order.Status != InsightStatus.Ready)
            {
                throw;
            }
        }
    }

    internal async Task<IReadOnlyList<string>> GetOrdersNeedingEnrichmentAsync(CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Orders
            .AsNoTracking()
            .Where(order =>
                order.Status != InsightStatus.Ready &&
                order.EnrichmentAttempts < MaxEnrichmentRounds)
            .OrderBy(order => order.UpdatedAt)
            .Select(order => order.OrderId)
            .Take(100)
            .ToArrayAsync(cancellationToken);
    }

    internal async Task<OrderInsightsResponse?> GetReadModelAsync(string orderId, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var order = await db.Orders
            .AsNoTracking()
            .Include(candidate => candidate.Items)
            .SingleOrDefaultAsync(candidate => candidate.OrderId == orderId, cancellationToken);

        if (order is null)
        {
            return null;
        }

        return new OrderInsightsResponse(
            order.Status,
            order.Items.Sum(item => item.Quantity),
            order.Items.SelectMany(item => item.Categories).Distinct().Order().ToArray());
    }
}
