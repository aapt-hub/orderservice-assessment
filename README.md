# OrderService Assessment (aapt-hub/orderservice-assessment)

ASP.NET Core (.NET 8) `OrderService` assessment implementation covering service scaffolding, dependency and container vulnerability scanning, multi-stage containerization, GitHub Actions CI/CD with `workflow_dispatch` and caching, deployment verification, pipeline diagramming, and `WORKLOG.md` engineering notes.

## Service & Endpoints (Part 1)
- ASP.NET Core Web API (`OrderService`) exposing `GET /health` (`200 OK` JSON `{"status":"healthy"}`) and `GET /version` (reads `APP_VERSION`, defaulting to `"dev"`), verified locally and in integration tests (`OrderService.Tests/EndpointTests.cs`).

## Vulnerability Scanning & Containerization (Part 2)
- Dependency checks via `dotnet list package --vulnerable --include-transitive` and container image scanning with Trivy (`--severity HIGH,CRITICAL --ignore-unfixed --exit-code 1`).
- Multi-stage `Dockerfile` using .NET 8 SDK for build/test and Debian 12 runtime (`mcr.microsoft.com/dotnet/aspnet:8.0`) on port `8080`, running as non-root `appuser` (`UID 10001`) with `/var/lib/apt/lists/*` cleaned and `bin/`, `obj/`, and `TestResults/` excluded via `.gitignore` and `.dockerignore`.
- Patched 10 fixable `HIGH` Debian 12.15 CVEs (`CVE-2026-136270` and `CVE-2026-53613`) in commit `ce51120` after run `48591572811` (`3d5d75f`), reaching `0` `HIGH`/`CRITICAL` fixable findings across OS and `.NET` dependency targets.

## GitHub Actions CI/CD & Deployment (Parts 3 & 4)
- `.github/workflows/ci.yml` runs on `push` / `pull_request` to `main` and `workflow_dispatch` (`redeploy_only` and `image_tag`) across `format-build-test-deps`, `docker-build-and-scan` (blocking gate), `push-to-ghcr` (`main` only), and `deploy` (`main` or `redeploy_only`, pulling GHCR image, recreating `orderservice-prod` on port `8080`, and verifying `/health` and `/version`).
- NuGet caching is configured alongside build/test/scan steps, and run `48596461905` on `main` (`b8f93f9`) passed all four jobs.

## Documentation & Submission Artifacts (Part 5)
- `WORKLOG.md` records commands, failures, fixes, container non-root and restart/health-rollback trade-offs, and written answers on parallel vs. sequential checks, secrets/blast radius, `--ignore-unfixed` gaps for newly fixable CVEs, and scaling beyond a single `docker run` container.
- `docs/ci-pipeline.md` contains the Mermaid diagram showing triggers, jobs, `needs:` dependencies, and gating vs. report-only steps.

## Documentation & Submission Artifacts (Part 5)
- WORKLOG.md records commands, failures, fixes, container non-root and restart/health-rollback trade-offs, and written answers on parallel vs. sequential checks, secrets/blast radius, --ignore-unfixed gaps for newly fixable CVEs, and scaling beyond a single docker run container.
- docs/ci-pipeline.md contains the Mermaid diagram showing triggers, jobs, needs: dependencies, and gating vs. report-only steps.
