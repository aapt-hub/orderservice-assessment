# Contributing to OrderService

Thanks for contributing to **OrderService** (`aapt-hub/orderservice-assessment`). Please follow these guidelines when making changes, opening pull requests, or triggering deployments.

## Prerequisites

Install the following tools before developing or testing locally:

- **.NET 8 SDK** (`8.0.x`) — required to build, format, run unit/integration tests, and check NuGet vulnerabilities.
- **Docker** (with **Docker Buildx**) — required to build the multi-stage container image, verify runtime behavior, and run local container checks.
- **Trivy** — optional locally, or required if you want to run container vulnerability scans (`HIGH,CRITICAL`, fixable-only) before pushing.
- **Git** and **GitHub CLI (`gh`)** — recommended for branch workflows and inspecting GitHub Actions runs.

## Local Development & Verification

1. Clone and enter the repository:
   `git clone [https://github.com/aapt-hub/orderservice-assessment.git](https://github.com/aapt-hub/orderservice-assessment.git) && cd orderservice-assessment`
2. Restore dependencies and run the service locally:
   `dotnet restore && dotnet run --project OrderService`
3. Test endpoints (with and without `APP_VERSION`):
   `curl -s http://localhost:5000/health`
   `curl -s http://localhost:5000/version`
   `APP_VERSION=1.0.0-dev dotnet run --project OrderService`
4. Run formatting, build, and tests:
   `dotnet format --verify-no-changes && dotnet build -c Release --no-restore && dotnet test -c Release --no-build`
5. Check vulnerable NuGet packages:
   `dotnet list package --vulnerable --include-transitive`

## Container & Vulnerability Gate

The CI pipeline builds a multi-stage container image (`.NET 8 SDK` build stage and `[mcr.microsoft.com/dotnet/aspnet:8.0](https://mcr.microsoft.com/dotnet/aspnet:8.0)` runtime stage on port `8080` running as non-root `appuser`) and enforces a Trivy scan gate (`--severity HIGH,CRITICAL --ignore-unfixed --exit-code 1`).

To test locally before pushing:
`docker build -t orderservice:local . && trivy image --severity HIGH,CRITICAL --ignore-unfixed --exit-code 1 orderservice:local`

## Pull Requests & CI/CD

- **Branching & PRs:** Branch from `main` and open a PR targeting `main`.
- **Required CI checks:** `.github/workflows/ci.yml` runs formatting verification, `Release` build, unit/integration tests, dependency vulnerability reporting, and Docker build + Trivy gating.
- **Main pushes & manual redeploys:** Pushes to `main` that pass scanning push tags to GHCR and run `deploy` (`orderservice-prod` on port `8080` with `/health` and `/version` checks); `workflow_dispatch` supports `redeploy_only` and `image_tag`.
- **Documentation updates:** Keep `README.md`, `CONTRIBUTING.md`, `WORKLOG.md`, and `docs/ci-pipeline.md` updated when changing endpoints, container setup, security gates, or CI workflows.
