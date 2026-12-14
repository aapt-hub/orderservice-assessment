# OrderService Assessment (aapt-hub/orderservice-assessment)

Containerized .NET 8 ASP.NET Core Web API (`OrderService`) built, tested, vulnerability-scanned, pushed to GHCR, and deployed via GitHub Actions.

## Part 1 — Service & Endpoints
- ASP.NET Core Web API (`OrderService`, `--use-controllers false`) exposing `GET /health` (`200 OK`, JSON `{"status":"healthy"}`) and `GET /version` (reads `APP_VERSION` environment variable, defaulting to `"dev"`).
- Verified locally (`dotnet run` + `curl` with and without `APP_VERSION`) and covered by xUnit integration tests in `OrderService.Tests/EndpointTests.cs`. Executed in CI as a gating step (2/2 passing, run `49234579747`).

## Part 2 — Vulnerability Scanning & Containerization
- Dependency scanning via `dotnet list package --vulnerable --include-transitive` and image scanning via Trivy (`--severity HIGH,CRITICAL --ignore-unfixed --exit-code 1`).
- Multi-stage `Dockerfile`: .NET 8 SDK build/test stage (`Release` configuration, framework-dependent) and Debian 12 runtime stage (`mcr.microsoft.com/dotnet/aspnet:8.0`) listening on port `8080`, running as non-root `appuser` (`UID 10001`) with `/var/lib/apt/lists/*` cleaned and `bin/`, `obj/`, and `TestResults/` excluded via `.gitignore` and `.dockerignore`.
- Patched 10 fixable `HIGH` Debian 12.15 CVEs (`CVE-2026-136270` and `CVE-2026-53613`) in commit `ce51120` following failed run `48591572811` (`3d5d75f`), achieving `0` `HIGH`/`CRITICAL` fixable vulnerabilities across Debian 12.15 and `.NET` targets.

## Part 3 & Part 4 — GitHub Actions CI/CD & Deployment
- `.github/workflows/ci.yml` triggers on `push` and `pull_request` to `main` plus `workflow_dispatch` (`redeploy_only` and `image_tag`), with NuGet caching and `needs:` dependencies across:
  - `format-build-test-deps`: `dotnet format --verify-no-changes` on both projects (gating), `dotnet build OrderService.Tests/OrderService.Tests.csproj -c Release` (gating), `dotnet test OrderService.Tests/OrderService.Tests.csproj -c Release --no-build` (gating), and `dotnet list package --vulnerable --include-transitive` (report-only).
  - `docker-build-and-scan`: builds image tarball, loads image, runs blocking Trivy `HIGH`/`CRITICAL` fixable scan, and uploads `scanned-image`.
  - `push-to-ghcr`: runs on `main` pushes (`!inputs.redeploy_only`) to push `:sha` and `:latest` tags to GHCR.
  - `deploy`: runs on `main` or manual `redeploy_only`, pulls the image, idempotently stops/removes any existing `orderservice-prod` container, and runs `orderservice-prod` on port `8080` with `APP_VERSION` set to the image tag; verification retries `GET /health` up to 10 times (2s apart) requiring a `healthy` body, then requires the `version` property of `GET /version` to equal the deployed image tag (ci.yml deploy job).
`main` pipeline validated by run `49234579747` (commit `4ae78cf`, 2026-12-14), all four jobs green: 2/2 xUnit tests passed, Trivy gate 0 HIGH/CRITICAL fixable, `/version` matched the deployed tag.

## Part 5 — Diagram, Worklog & Submission Artifacts
- `docs/ci-pipeline.md`: Mermaid diagram of triggers, jobs, `needs:` edges, and gating vs. report-only steps.
- `WORKLOG.md`: Commands, failures, fixes, container non-root and restart/health-rollback notes, and written responses on parallel vs. sequential checks, secrets and blast radius, `--ignore-unfixed` gaps for newly fixable CVEs, and scaling beyond a single `docker run` container.
- Repository files include `.github/workflows/ci.yml`, `Dockerfile`, application/test source, `docs/ci-pipeline.md`, `WORKLOG.md`, and `README.md`.
