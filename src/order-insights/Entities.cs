// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrderInsights;

[Table("order", Schema = "order_insights")]
[PrimaryKey(nameof(OrderId))]
internal sealed class OrderInsightEntity
{
    [Column("order_id")]
    public required string OrderId { get; set; }

    [ConcurrencyCheck]
    public required string Status { get; set; }

    [ConcurrencyCheck]
    public int EnrichmentAttempts { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<OrderInsightItemEntity> Items { get; set; } = [];
}

[Table("order_item", Schema = "order_insights")]
[PrimaryKey(nameof(OrderId), nameof(ProductId))]
internal sealed class OrderInsightItemEntity
{
    public required string OrderId { get; set; }

    public required string ProductId { get; set; }

    public int Quantity { get; set; }

    public required string ItemCostCurrencyCode { get; set; }

    public long ItemCostUnits { get; set; }

    public int ItemCostNanos { get; set; }

    public string? ProductName { get; set; }

    public List<string> Categories { get; set; } = [];
}

internal sealed class OrderInsightsDbContext(DbContextOptions<OrderInsightsDbContext> options) : DbContext(options)
{
    internal DbSet<OrderInsightEntity> Orders => Set<OrderInsightEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrderInsightEntity>()
            .HasMany(order => order.Items)
            .WithOne()
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OrderInsightItemEntity>()
            .Property(item => item.Categories)
            .HasColumnType("text[]");
    }
}
