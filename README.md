# GraphDev — Automated Microservice Dependency Visualizer

GraphDev is an enterprise-grade, real-time architectural visualizer for microservice network topologies, service contracts, and recursive failure blast-radius analysis.

---

## 🏛 Architecture Overview

```
GraphDev/
├── backend/                              # .NET 10 Web API (Clean Architecture)
│   ├── GraphDev.sln
│   ├── src/
│   │   ├── GraphDev.Domain/              # Core entities (Nodes, Edges, Endpoints, Enums)
│   │   ├── GraphDev.Application/         # CQRS DTOs, Validators (FluentValidation), Topology Service
│   │   ├── GraphDev.Infrastructure/      # EF Core 10 (SQL Server & In-Memory for testing), DbContext Configurations
│   │   └── GraphDev.Api/                 # RESTful API Controllers, ProblemDetails Middleware, Swagger
│   └── tests/
│       ├── GraphDev.UnitTests/           # xUnit + FluentAssertions + Moq
│       └── GraphDev.IntegrationTests/    # WebApplicationFactory integration tests
└── frontend/                             # Angular 22 Standalone Architecture
    ├── src/app/
    │   ├── core/models/                  # Strict TypeScript domain interfaces & Cytoscape models
    │   ├── services/                     # TopologyService (HttpClient, data transformation)
    │   ├── state/                        # TopologyStore (Angular Signals state management)
    │   └── components/
    │       ├── topology-viewer/          # Cytoscape.js canvas integration with signals
    │       ├── service-detail-drawer/    # Slide-over showing endpoints & downstream impact
    │       └── dependency-manager/       # Service registration & dependency establishment form
    └── e2e/                              # Playwright end-to-end test suite
```

---

## 🚀 Key Architectural Features

1. **Recursive Downstream Blast-Radius Analysis**:
   - `GET /api/v1/services/{id}/impact-analysis` traverses all incoming caller dependency paths to compute transitive failures, handles circular references safely via visited hashing, and computes depth distance from source.
2. **Modern State Management (Signals Store)**:
   - Zero `BehaviorSubject` leaks. Employs `signal()`, `computed()`, and `effect()` for reactive Cytoscape updates, client-side filtering, and highlight synchronization.
3. **Robust Data Integrity & Performance**:
   - EF Core 10 fluent mappings with composite indexes on `SourceServiceId`, `TargetServiceId`, and `[ServiceId, HttpMethod, Path]` for fast lookup.
   - Comprehensive FluentValidation enforcing non-cyclic single-step dependencies and valid RFC HTTP methods.
   - Centralized `GlobalExceptionHandlerMiddleware` adhering to RFC 7807 (`ProblemDetails`).

---

## 🧪 Testing Suite

### Running Backend Tests
```bash
cd backend
dotnet test
```
- **8 Tests Passing (100%)**:
  - `ImpactAnalysisIntegrationTests`: Validates multi-level downstream failure propagation, cyclic dependency handling, and 400/404 ProblemDetails responses.
  - `TopologyEndpointTests`: Validates network graph retrieval and endpoint persistence.
  - `ServicesControllerTests`: Unit tests validating HTTP status codes (`200 OK`, `400 Bad Request`, `404 Not Found`).

### Running Frontend Tests
```bash
cd frontend
npm test          # Component & Service Unit Tests (Jasmine/Karma or Vitest)
npx playwright test # E2E tests
```
