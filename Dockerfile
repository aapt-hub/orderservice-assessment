FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY OrderService.csproj ./
RUN dotnet restore
COPY . ./
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080

# Custom extension: patch known Debian 12 packages in the runtime layer before switching to non-root
RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        bsdutils \
        libblkid1 \
        libc-bin \
        libc6 \
        libmount1 \
        libpam-modules \
        libpam-modules-bin \
        libpam-runtime \
        libpam0g \
        libsmartcols1 \
        libuuid1 \
        libzstd1 \
        mount \
        util-linux \
        util-linux-extra \
        zlib1g \
    && rm -rf /var/lib/apt/lists/* \
    && useradd --system --uid 10001 --shell /usr/sbin/nologin appuser

COPY --from=build --chown=appuser:appuser /app/publish ./

USER appuser
EXPOSE 8080
ENTRYPOINT ["dotnet", "OrderService.dll"]
