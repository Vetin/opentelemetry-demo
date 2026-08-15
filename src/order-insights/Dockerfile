# Copyright The OpenTelemetry Authors
# SPDX-License-Identifier: Apache-2.0

FROM --platform=${BUILDPLATFORM} mcr.microsoft.com/dotnet/sdk:10.0.302@sha256:72dd743782f2ae7e5476fd64f6a460045e3998dc862218b80e6944cba79a01b0 AS builder
ARG TARGETARCH
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["/src/order-insights/", "OrderInsights/"]
COPY ["/pb/demo.proto", "OrderInsights/src/protos/demo.proto"]
RUN dotnet restore "./OrderInsights/OrderInsights.csproj" -r linux-$TARGETARCH
WORKDIR "/src/OrderInsights"
RUN dotnet publish "./OrderInsights.csproj" -r linux-$TARGETARCH -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.10@sha256:f1126d438ccc359f51cc6d4701a8deae513856cf10f5fe645d29ea6403dcac6b
USER app
WORKDIR /app
COPY --from=builder /app/publish .

USER root
RUN mkdir -p "/var/log/opentelemetry/dotnet"
RUN chown app "/var/log/opentelemetry/dotnet"
RUN chown app "/app/instrument.sh"
USER app
ENV OTEL_DOTNET_AUTO_TRACES_ADDITIONAL_SOURCES=OrderInsights

ENTRYPOINT ["./instrument.sh", "dotnet", "OrderInsights.dll"]
