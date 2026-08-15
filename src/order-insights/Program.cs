// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

using Microsoft.EntityFrameworkCore;

using OrderInsights;

var builder = WebApplication.CreateBuilder(args);

var databaseConnectionString = builder.Configuration["DB_CONNECTION_STRING"]
    ?? throw new InvalidOperationException("DB_CONNECTION_STRING is required.");

builder.Services.AddDbContextFactory<OrderInsightsDbContext>(options =>
    options.UseNpgsql(databaseConnectionString).UseSnakeCaseNamingConvention());
builder.Services.AddSingleton<OrderInsightProjectionStore>();
builder.Services.AddSingleton<IProductCatalogClient, ProductCatalogClient>();
builder.Services.AddSingleton<EnrichmentService>();
builder.Services.AddHostedService<KafkaOrderConsumer>();
builder.Services.AddHostedService<PendingEnrichmentWorker>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok());
app.MapGet("/order-insights/{orderId}", async Task<IResult> (
    string orderId,
    OrderInsightProjectionStore projectionStore,
    CancellationToken cancellationToken) =>
{
    var insight = await projectionStore.GetReadModelAsync(orderId, cancellationToken);
    if (insight is null)
    {
        return Results.NotFound();
    }

    return insight.Status switch
    {
        InsightStatus.Ready => Results.Ok(insight),
        InsightStatus.Pending => Results.Json(insight, statusCode: StatusCodes.Status202Accepted),
        _ => Results.Json(insight, statusCode: StatusCodes.Status503ServiceUnavailable),
    };
});

await app.RunAsync();
