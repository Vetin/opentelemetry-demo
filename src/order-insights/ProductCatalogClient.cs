// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

using Grpc.Core;
using Grpc.Net.Client;
using Oteldemo;

namespace OrderInsights;

internal interface IProductCatalogClient
{
    Task<CatalogProduct?> GetProductAsync(string productId, CancellationToken cancellationToken);
}

internal sealed class ProductCatalogClient : IProductCatalogClient
{
    private const int RetryAttempts = 3;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(1);
    private readonly ProductCatalogService.ProductCatalogServiceClient client;

    internal ProductCatalogClient(IConfiguration configuration)
    {
        var address = configuration["PRODUCT_CATALOG_ADDR"]
            ?? throw new InvalidOperationException("PRODUCT_CATALOG_ADDR is required.");
        var channel = GrpcChannel.ForAddress(address.StartsWith("http", StringComparison.OrdinalIgnoreCase)
            ? address
            : $"http://{address}");
        client = new ProductCatalogService.ProductCatalogServiceClient(channel);
    }

    public async Task<CatalogProduct?> GetProductAsync(string productId, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= RetryAttempts; attempt++)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(RequestTimeout);

            try
            {
                var product = await client.GetProductAsync(
                    new GetProductRequest { Id = productId },
                    deadline: DateTime.UtcNow.Add(RequestTimeout),
                    cancellationToken: timeout.Token);
                return new CatalogProduct(product.Name, product.Categories.ToArray());
            }
            catch (RpcException) when (!cancellationToken.IsCancellationRequested)
            {
                if (attempt < RetryAttempts)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(100 * attempt), cancellationToken);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                if (attempt < RetryAttempts)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(100 * attempt), cancellationToken);
                }
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                if (attempt < RetryAttempts)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(100 * attempt), cancellationToken);
                }
            }
        }

        return null;
    }
}
