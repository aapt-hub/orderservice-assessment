# OrderService CI/CD Pipeline (ci.yml)

```mermaid
flowchart TD
  subgraph Triggers["Workflow Triggers"]
    P["push (branches: main)"]
    PR["pull_request (branches: main)"]
    WD["workflow_dispatch\n(redeploy_only: bool, image_tag: string)"]
  end

  subgraph Job1["Job 1: format-build-test-deps"]
    J1C["if: !inputs.redeploy_only"]
    J1S["Checkout + .NET 8 SDK + NuGet Cache\ndotnet format --verify-no-changes (both projects) (GATING)\ndotnet build OrderService.Tests/OrderService.Tests.csproj -c Release (GATING)\ndotnet test OrderService.Tests/OrderService.Tests.csproj -c Release --no-build (GATING)\ndotnet list package --vulnerable --include-transitive (REPORT-ONLY)"]
  end

  subgraph Job2["Job 2: docker-build-and-scan"]
    J2C["if: !inputs.redeploy_only\nneeds: format-build-test-deps"]
    J2S["Setup Buildx + Build image -> /tmp/orderservice.tar\ndocker load image\nTrivy scan: HIGH,CRITICAL, fixable only,\nexit-code: 1 (GATING)\nUpload artifact: scanned-image"]
  end

  subgraph Job3["Job 3: push-to-ghcr"]
    J3C["if: github.ref == 'refs/heads/main' && !inputs.redeploy_only\nneeds: docker-build-and-scan\npermissions: contents:read, packages:write"]
    J3S["Download scanned-image + docker load\nGHCR login\nTag :sha & :latest + push to ghcr.io/<owner>/orderservice"]
  end

  subgraph Job4["Job 4: deploy"]
    J4C["if: !cancelled() &&\n((main && push-to-ghcr == success) ||\n(redeploy_only && push-to-ghcr == skipped))\nneeds: push-to-ghcr\npermissions: contents:read, packages:read"]
    J4S["GHCR login\nResolve IMAGE_TAG (image_tag or github.sha)\ndocker pull + recreate orderservice-prod (:8080)\nRetry GET /health ('healthy')\nGET /version version == IMAGE_TAG (GATING)"]
  end

  P --> J1C
  PR --> J1C
  WD --> J1C
  WD -. "redeploy_only: true" .-> J4C

  J1C --> J1S --> J2C
  J2C --> J2S --> J3C
  J3C --> J3S --> J4C
  J4C --> J4S

```
