OrderService Technical Assessment — WORKLOG
Environment & Scope
- Host: arc02 Linux environment (aapt-hub/orderservice-assessment on GitHub).
- Service: .NET 8 Web API exposing GET /health and GET /version (APP_VERSION, defaulting to "dev").
- Security & CI: Multi-stage Dockerfile (appuser, UID 10001, port 8080, targeted Debian runtime package updates), GitHub Actions .github/workflows/ci.yml, and Trivy (v0.35.0).
Running Log: Commands, Decisions, What Didn't Work & Trade-offs
1. Repository & Initial CI Run
- Initialized Git on main, set Git author identity after the initial commit failed on missing author config, and pushed commit 52d8216.
- CI #1 (52d8216) failed in 43s due to missing aquasecurity/trivy-action@0.28.0. Switching to @v0.35.0 (commit 028cc51) resolved it and CI #2 passed in 2m 41s. Trade-off: @v0.35.0 is valid and clean, while pinning a full commit SHA gives stronger immutability.
2. Vulnerability Scan Demo (Newtonsoft.Json 9.0.1 -> 13.0.1)
- dotnet was not installed directly on the arc02 host shell, and an accidental docker run without an image argument pulled bash:latest instead of mcr.microsoft.com/dotnet/sdk:8.0.
- Ran SDK commands inside mcr.microsoft.com/dotnet/sdk:8.0 with /root/.nuget/packages cached in a named volume and the repo mounted at /src.
- Before (9.0.1): NuGet reported High (GHSA-5crp-9r3c-p9vr) and Trivy reported 1 HIGH finding (CVE-2024-21907, fixed in 13.0.1) in app/OrderService.deps.json (0 on Debian 12.15 and .NET 8.0.34 shared runtimes).
- After (13.0.1): Rebuilt image and re-ran Trivy (--severity HIGH,CRITICAL --ignore-unfixed), reducing app/OrderService.deps.json findings to 0.
3. Evidence Status Summary
- Verified: Manual workflow_dispatch redeploy (redeploy_only=true with existing image tag in run 48244689503), CONTRIBUTING.md addition (36bb86e), and main CI run 48608630626 passing all four jobs (format-build-test-deps, docker-build-and-scan, push-to-ghcr, deploy). Superseded by later green main runs; most recent verified: 49234579747 (4ae78cf) as of 2026-12-14, including the /version == IMAGE_TAG equality assertion and HEALTHCHECK build.
- Pending / Not Yet Captured:
  - Cold Docker build (--no-cache --pull) and Trivy scan on arc02 (not yet captured in terminal output).
  - Negative CI tests on branches (formatting failure and vulnerable package Trivy gate failure skipping deploy): prior attempts on test/neg-format-1796926052 (2a8282d) and test/neg-trivy-1796926058 (ac99369) hit empty gh run list / HTTP 404 during polling, and touch /usr/local/bin/cve-test-marker does not trigger a Trivy CVE.
4. CONTRIBUTING.md & Main Pipeline Run (36bb86e / 48608630626)
- Added CONTRIBUTING.md in commit 36bb86e covering prerequisites, local setup/testing, container/Trivy checks, and PR/CI workflows.
- Main CI run 48608630626 (https://github.com/aapt-hub/orderservice-assessment/actions/runs/48608630626) succeeded across format-build-test-deps (41s), docker-build-and-scan (1m8s), push-to-ghcr (12s), and deploy (15s). (Historical record for commit 36bb86e; superseded - most recent verified green main run: 49234579747 on 4ae78cf, 2026-12-14.)
Written Answers
5. Running as root & USER appuser changes
Running as root inside a container increases host-kernel risk if a container escape or service vulnerability occurs without strong isolation. Using USER appuser required running apt-get and useradd (UID 10001, /usr/sbin/nologin) as root first, copying /app with --chown=appuser:appuser, switching to USER appuser before ENTRYPOINT, and binding to non-privileged port 8080.
6. docker run without restart policy or health-based rollback
Without a restart policy, a crashed or OOM-killed container stays down until manually restarted; without health-based rollback, a container can start its process while failing /health and serve broken traffic. On a single host, the smallest practical improvement is adding --restart unless-stopped to docker run and verifying /health before cutting over or retiring the previous healthy container.
7. Running format checks, tests, and security scans in parallel
Parallelizing independent checks speeds up wall-clock feedback on healthy runs. However, it can waste compute/runner minutes when a fast check like formatting or unit tests would fail early, and parallel steps touching shared artifacts or caches can introduce contention or race conditions.
8. Secrets in the pipeline & blast radius of a log leak
Secrets live in GitHub Actions' encrypted secret store (secrets.GITHUB_TOKEN injected at runtime rather than hardcoded in workflow YAML). If a credential leaks into build/job logs, anyone with log read access (or compromised log storage) can use it within its granted scope—such as GHCR package push/pull if packages: write is enabled—requiring immediate revocation, rotation, and audit review.
9. --ignore-unfixed gap & newly fixed base-image CVEs next month
--ignore-unfixed avoids failing builds on CVEs without an upstream patch yet, leaving a gap once a fix is published later and existing images or cached layers aren't re-checked. Closing that gap takes scheduled scans and --pull rebuilds against updated base images paired with automated dependency/base-image alerts like Dependabot.
10. Scaling to 3 replicas behind a load balancer & Dockerfile limits
Running 3 replicas behind a load balancer requires multiple instances across hosts/nodes, health-checked load balancing, and externalized stateless configuration. A Dockerfile change alone cannot solve multi-replica traffic routing, health-based load shedding, zero-downtime rolling updates, distributed state/sessions, or shared rate limiting and observability.
11. Manual workflow_dispatch Redeploy Verification (redeploy_only=true)
- Dispatched ci.yml on main with redeploy_only=true and image_tag=028cc51 in runs 48238925858 and 48241377538.
- Confirmed format-build-test-deps, docker-build-and-scan, and push-to-ghcr were skipped while deploy ran and failed at docker pull ghcr.io/aapt-hub/orderservice:028cc51 (not found) because tag 028cc51 was not present in GHCR (and docker push from arc02 failed with unauthenticated), leaving orderservice-prod untouched and skipping endpoint verification.
- Noted non-blocking Node.js 20 deprecation warnings where actions are forced onto Node.js 24 (docker/login-action@v3 in deploy).
12. Final YAML Indentation & workflow_dispatch Redeploy Verification
- Fixed with: block indentation in .github/workflows/ci.yml (commit c735ce3); push run 48243470771 succeeded in 2m 2s with 2 artifacts and published image tag c735ce339f133827c47145591678c9fda3a18eb1 to GHCR.
- Verified workflow_dispatch with redeploy_only=true and image_tag=c735ce339f133827c47145591678c9fda3a18eb1 in run 48244689503 (deploy succeeded in 14s; format-build-test-deps, docker-build-and-scan, and push-to-ghcr skipped), with a non-blocking Node.js 20 to Node.js 24 runner notice on docker/login-action@v3.
13. Endpoint Integration Tests, Build Hygiene, and Final Verification
- Exposed public partial class Program in Program.cs and excluded OrderService.Tests/** from OrderService.csproj compilation so OrderService.csproj builds cleanly while test code compiles in OrderService.Tests.
- Added OrderService.Tests targeting net8.0 with Microsoft.AspNetCore.Mvc.Testing (8.*) and xUnit integration tests in OrderService.Tests/EndpointTests.cs covering GET /health (200 OK, status == "healthy") and GET /version (200 OK, application == "OrderService" and APP_VERSION handling).
- Updated .gitignore (d62f059, 6883986) to exclude bin/, obj/, TestResults/, **/bin/, and **/obj/, and removed tracked build outputs from Git history on main.
- Updated .dockerignore (191be79) to exclude TestResults/, **/bin/, and **/obj/ from the Docker build context.
- Verified dotnet format --verify-no-changes, dotnet build -c Release, dotnet test -c Release --no-build (2 passed, 0 failed), and a local multi-stage docker build (orderservice-local-check), then confirmed orderservice-prod is running on port 8080 (200 OK on /health and /version) with repository HEAD at 191be79c39aa4833082b4648e1bb8eb386316f93.
14. 2026-12-10 — Trivy OS Gate Failure on 3d5d75f, Runtime Patch (ce51120), and Green CI Run (48594294748)
- Summary: Failed CI run 48591572811 on main (commit 3d5d75f) passed format-build-test-deps but failed in docker-build-and-scan at the Trivy gate (HIGH,CRITICAL, fixable only, exit-code 1). All .NET targets (OrderService.deps.json, Microsoft.AspNetCore.App 8.0.34, Microsoft.NETCore.App 8.0.34) reported 0 vulnerabilities, while Debian 12.15 in mcr.microsoft.com/dotnet/aspnet:8.0 had 10 fixable HIGH CVEs (0 CRITICAL): CVE-2026-136270 and CVE-2026-53613.
- Resolution & Verification: Patched the Debian 12 runtime stage in Dockerfile (commit ce51120) to install fixed packages for CVE-2026-136270 and CVE-2026-53613 alongside existing runtime packages, removed /var/lib/apt/lists/*, and ran as non-root appuser (UID 10001). Local cold build (--pull --no-cache) and Trivy scan (--severity HIGH,CRITICAL --ignore-unfixed --exit-code 1) reported 0 vulnerabilities across all OS and .NET targets. CI run 48594294748 on main (ce51120) succeeded across format-build-test-deps (40s), docker-build-and-scan (1m12s), push-to-ghcr (18s), and deploy (13s).
- Engineering Notes: arc02 is an EL10 host managed with dnf (checked via dnf check-update; no pending updates), whereas container runtime patches apply inside the Debian 12 image build. Using --ignore-unfixed avoids blocking on unpatched advisories while gating on newly fixable CVEs as vendor updates become available.

15. 2026-12-14 — Assessment Gap Remediation (GAP-1..GAP-4): CI Test Execution, /version Tag Match, HEALTHCHECK, Docs Accuracy
- GAP-3 (CI must execute the test project): Discovered from run 48613464964 logs that root-level `dotnet build`/`dotnet test` (no .sln present) silently targeted only OrderService.csproj - the "Run unit tests" step passed while executing zero tests. Fixed by scoping format/build/test explicitly to both projects (PR #1, squash-merge 847fc62); verified by runs 49223062006 (PR) and 49223518603 (main): "Passed!  - Failed:     0, Passed:     2, Skipped:     0, Total:     2".
- GAP-1 (/version must equal IMAGE_TAG): Deploy verification previously required only a non-empty /version body. Added an IMAGE_TAG export via GITHUB_ENV and an equality assertion parsing the JSON version property with jq -er (ci.yml deploy job, commit 4ae78cf). Deliberate deviation from the assessment's plain-string /version example: /version keeps its JSON {"application","version"} shape because the integration tests and deployed contract already use it; the pipeline enforces the tag match instead. Verified in run 49234579747: "Expected version (IMAGE_TAG): 4ae78cfea970580fe452ee4050351a4dea7bc641; deployed /version: 4ae78cfea970580fe452ee4050351a4dea7bc641".
- GAP-2 (Docker HEALTHCHECK): Runtime image had no HEALTHCHECK. Added curl to the runtime apt layer and HEALTHCHECK (--interval=30s --timeout=3s --retries=3 --start-period=10s) against http://127.0.0.1:8080/health (Dockerfile, commit 4ae78cf). The Trivy gate in run 49234579747 confirmed 0 HIGH/CRITICAL fixable findings with curl added.
- GAP-4 (documentation accuracy): Corrected the stale run reference (48599215782 -> 49234579747), aligned the README deploy-verification and format/build/test command descriptions with ci.yml, annotated superseded WORKLOG run records (48608630626), and updated the docs/ci-pipeline.md nodes to match the current pipeline (commit 40793c2).
- Still pending: negative-CI demonstrations (a failing test or format failure stopping the pipeline) and the cold Docker build/Trivy capture on arc02 are not yet captured.

Verification & Evidence Log
Cold Docker Build & Trivy Gate (on arc02)
- Command: docker build --no-cache --pull -t orderservice:cold-<ts> . and trivy image --severity HIGH,CRITICAL --ignore-unfixed --exit-code 1 orderservice:cold-<ts>
- Result: Not yet captured in terminal output; verify directly on arc02 before claiming cold-build/Trivy evidence.
Negative CI Branch Tests
- Formatting Failure Branch (test/neg-format-1796926052, commit 2a8282d): Pushed branch and deleted local branch, but gh run list returned empty during the initial poll (HTTP 404 on gh run watch), so run ID/URL and job status were not captured.
- Trivy Gate Failure Branch (test/neg-trivy-1796926058, commit ac99369): Pushed branch with a dummy marker file (touch /usr/local/bin/cve-test-marker) and deleted local branch, but gh run list returned empty during the initial poll (HTTP 404 on gh run watch), and a dummy marker file does not trigger a Trivy CVE finding.
Manual workflow_dispatch Redeploy
- Command: gh workflow run ci.yml --repo aapt-hub/orderservice-assessment --ref main -f redeploy_only=true -f image_tag=<tag>
- Run ID / URL: Run 48244689503 — https://github.com/aapt-hub/orderservice-assessment/actions/runs/48244689503
- Result: Workflow run 48244689503 completed with only a non-blocking Node.js 20 deprecation annotation on docker/login-action@v3 in deploy. Confirm live /health and /version responses on orderservice-prod (port 8080) if needed.
