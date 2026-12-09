# OrderService

.NET 8 minimal web API built with a multi-stage `Dockerfile`, scanned with Trivy, published to GitHub Container Registry (`ghcr.io`), and verified on `arc02`.

## Endpoints

- `GET /health` - Returns HTTP `200 OK` with `{"status":"healthy"}`.
- `GET /version` - Returns HTTP `200 OK` with `{"application":"OrderService","version":"<APP_VERSION>"}` (defaults to `"dev"` when `APP_VERSION` is unset).

## Local Build & Run

```bash
dotnet restore
dotnet format --verify-no-changes
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
APP_VERSION=dev dotnet run --urls http://localhost:8080
```

## Docker & `arc02` Deployment

The `Dockerfile` builds and publishes `OrderService` in a .NET 8 SDK stage, then runs it in a Debian 12 `aspnet:8.0` runtime stage as non-root user `appuser` (`UID 10001`) on port `8080`.

```bash
IMAGE_TAG="c735ce339f133827c47145591678c9fda3a18eb1"
IMAGE_REF="ghcr.io/aapt-hub/orderservice:${IMAGE_TAG}"

docker pull "${IMAGE_REF}"
docker rm -f orderservice-prod 2>/dev/null || true
docker run -d --name orderservice-prod \
  -p 8080:8080 \
  -e APP_VERSION="${IMAGE_TAG}" \
  "${IMAGE_REF}"

curl -sf http://localhost:8080/health && echo
curl -sf http://localhost:8080/version && echo
```

## CI/CD Workflow (`.github/workflows/ci.yml`)

- **`format-build-test-deps`:** Restores/caches NuGet packages, checks formatting (`dotnet format --verify-no-changes`), builds in `Release`, runs `dotnet test`, and checks vulnerable NuGet packages.
- **`docker-build-and-scan`:** Builds the Docker image, loads it into the local daemon, runs Trivy (`HIGH,CRITICAL`, `ignore-unfixed: true`) as a blocking gate, and uploads the scanned image artifact.
- **`push-to-ghcr`:** Runs on `main` pushes (when `redeploy_only` is false) and pushes `:<sha>` and `:latest` tags to `ghcr.io/aapt-hub/orderservice`.
- **`deploy`:** Runs on `main` pushes after `push-to-ghcr` succeeds, or on `workflow_dispatch` with `redeploy_only=true` and `image_tag` set to an existing tag, then verifies `/health` and `/version`.
