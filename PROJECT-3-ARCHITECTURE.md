---
stepsCompleted:
  - 1
  - 2
  - 3
  - 4
  - 5
  - 6
  - 7
  - 8
inputDocuments:
  - AGENTS.md
  - ARCHITECTURE.md
  - PROJECT-1-ARCHITECTURE.md
  - PROJECT-2-ARCHITECTURE.md
  - _bmad-output/planning-artifacts/project-2/prd.md
  - _bmad-output/planning-artifacts/project-3/prd.md
  - src/DevOpsAI.Application/AI/IAiTextGenerator.cs
  - src/DevOpsAI.Application/Incidents/IncidentPolisher.cs
  - src/DevOpsAI.Infrastructure/AI/MicrosoftExtensionsAiTextGenerator.cs
  - src/DevOpsAI.Rag.Application/Chat/AskRunbookQuestion.cs
  - src/DevOpsAI.Rag.Application/Chat/GenerateRunbookAnswer.cs
  - src/DevOpsAI.Rag.Infrastructure/Generation/OllamaRunbookAnswerGenerator.cs
  - src/DevOpsAI.Rag.Api/Endpoints/ChatEndpoints.cs
  - src/DevOpsAI.Rag.Api/Program.cs
  - tests/DevOpsAI.Rag.UnitTests/RagProjectBoundaryTests.cs
workflowType: architecture
project_name: DevOps AI Assistant - Project 3: Deployment Assistant (Tool Calling)
user_name: Francisco Dreher
date: 2026-12-14
lastStep: 8
status: complete
completedAt: 2026-12-14
---

# Project 3 Architecture — Deployment Assistant (Tool Calling)

**Status:** Complete

**PRD:** [_bmad-output/planning-artifacts/project-3/prd.md](./_bmad-output/planning-artifacts/project-3/prd.md)

## Project Context Analysis

### Requirements Overview

**Functional Requirements**

The PRD defines 50 functional requirements across natural-language interpretation, tool discovery and selection, argument/result validation, tool execution and orchestration, deployment queries, deployment operations, authorization and confirmation, audit/observability and the local MVP API.

Architecturally, the core is a deterministic orchestration pipeline around an untrusted model:

```text
Natural-language request
  -> application intent/tool-call request
  -> model proposes tools and arguments
  -> deterministic validation
  -> authorization
  -> confirmation for state-changing operations
  -> controlled tool execution
  -> result validation
  -> response/audit
```

The architecture must support both single-tool and sequential multi-tool flows. Read-only tools can execute after validation; deployment and rollback operations require authorization and explicit confirmation.

**Non-Functional Requirements**

The 23 non-functional requirements make security, reliability, portability and testability primary drivers:

- model output is untrusted and cannot authorize actions;
- state-changing operations require deterministic authorization, confirmation and audit persistence;
- cancellation and timeout propagate through model/tool stages;
- invalid arguments/results are rejected rather than converted to success;
- provider/platform SDK types remain outside Domain/Application;
- tests use deterministic model/tool doubles;
- every request has a correlation identifier and safe operational logs.

**Scale & Complexity**

- Primary domain: API backend / developer operations tool.
- Complexity level: high because of security boundaries, orchestration, confirmation and audit.
- Architectural components: 10-14 focused components plus adapters and tests.
- Deployment shape: one modular monolith process for the MVP; no microservices.
- External dependencies: optional AI provider, local simulator, future Azure/platform adapter.

### Technical Constraints & Dependencies

- Preserve Clean Architecture: Presentation -> Application -> Domain; Infrastructure implements Application ports.
- Domain and Application must not reference ASP.NET Core, EF Core, provider-specific AI SDKs or external deployment-platform SDKs.
- Keep Microsoft.Extensions.AI usage inside Infrastructure.
- Reuse Projects 1 and 2 only where a real responsibility is shared; do not reference their assemblies merely for convenience.
- Project 3 must remain compatible with Project 4 MCP without implementing MCP.
- The MVP uses a local infrastructure simulator rather than Azure DevOps or another external platform.
- The repository targets .NET 10, nullable reference types, central package management, analyzers, xUnit/NSubstitute and `dotnet format`.

### Cross-Cutting Concerns Identified

- deterministic validation at every trust boundary;
- authorization and confirmation as application policy, never model policy;
- audit persistence and operation identity;
- cancellation, timeout and partial failure handling;
- safe error translation and correlation;
- structured model/tool output validation;
- provider and platform replaceability;
- testability through deterministic fakes;
- compatibility with future MCP contracts.

## Starter Template Evaluation

### Primary Technology Domain

The project is a .NET 10 API backend in an existing brownfield solution. A new starter template is not appropriate because Projects 1 and 2 already establish the repository's solution structure, build rules, test stack and Clean Architecture conventions.

### Starter Options Considered

| Option | Assessment |
|---|---|
| New ASP.NET Core starter | Rejected: would create a second solution structure and duplicate repository conventions. |
| Generic tool-calling sample | Rejected: samples are not designed around this repository's Clean Architecture, audit or confirmation requirements. |
| Extend the existing solution | **Selected:** add Project 3-specific Domain, Application, Infrastructure, API and test projects while preserving Projects 1 and 2. |

### Selected Foundation

**Foundation:** existing repository solution and project conventions.

**Rationale**

- The repository already targets .NET 10 and uses ASP.NET Core Minimal APIs.
- Project 2 demonstrates an isolated module with four production projects and three test projects.
- Project 3 requires a distinct module boundary and must not reference Project 1 or Project 2 assemblies.
- Existing central package management, analyzers, formatting, test stack and boundary tests are reusable as repository conventions.

**Architectural Decisions Provided by the Existing Foundation**

- Language/runtime: C# / .NET 10 with nullable reference types.
- Host: ASP.NET Core Minimal API.
- AI integration: Microsoft.Extensions.AI inside Infrastructure.
- Testing: xUnit, NSubstitute and ASP.NET Core Test Host.
- Build quality: central package management, analyzers and `dotnet format`.
- Code organization: isolated `DevOpsAI.Deployment.*` module and `tests/DevOpsAI.Deployment.*` projects.
- Configuration: strongly typed `IOptions<T>` and environment variables/secrets.

**Initialization Story:** P3-01 creates the Project 3 solution skeleton and boundary tests; no business logic is added in that story.

## Core Architectural Decisions

### Decision Priority Analysis

**Critical Decisions**

- Isolated Project 3 module with Clean Architecture dependency direction.
- Application-controlled tool calling; the model proposes calls, the application executes them.
- Local SQLite persistence for audit, confirmation and simulator state.
- Explicit authorization and confirmation for state-changing operations.
- Raw `IChatClient` integration with Microsoft.Extensions.AI; no automatic function invocation.
- Sequential multi-call orchestration with bounded depth.

**Important Decisions**

- Local Ollama via the existing Microsoft.Extensions.AI/OllamaSharp pattern for the MVP, with deterministic fake model for tests.
- Future Azure/OpenAI/AI Foundry adapter behind the application-owned model port.
- Stable application-owned tool contracts and provider-neutral tool schemas.
- Structured JSON errors and correlation IDs.
- Simulator adapters that implement the same tool contracts as future platform adapters.

**Deferred Decisions**

- Production identity provider and role model.
- Azure DevOps-specific API, permissions and rate limits.
- Parallel tool execution, retries and resumable confirmations.
- Distributed audit storage and independent service deployment.

### Data Architecture

**Decision:** Use one local SQLite database for MVP audit records, confirmation records and simulator state.

**Rationale**

- The repository already uses EF Core SQLite for local learning and reproducible state.
- Audit and confirmation require durable, inspectable records.
- The simulator must be deterministic and restartable.
- One database keeps the MVP simple and permits a future adapter without changing application contracts.

**Data rules**

- Audit records are append-oriented and immutable after final outcome.
- Confirmation records are scoped to an operation identity, actor and canonical argument hash.
- Simulator state is isolated from Project 2 SQLite data.
- EF Core entities and database-specific types remain in Infrastructure.
- The MVP does not promise concurrent writers or multi-user production durability.

### Authentication and Security

**Decision:** Use explicit actor context and deterministic application authorization. The MVP uses local test identities and policy data; production authentication remains a future adapter.

**Authorization flow**

```text
actor context
  -> deterministic policy
  -> authorization decision
  -> confirmation requirement
  -> explicit confirmation
  -> tool execution
  -> audit
```

**Confirmation flow**

- A proposed state-changing operation receives an operation ID.
- The confirmation record contains the tool name, canonical argument hash, actor, expiry and status.
- The caller explicitly confirms the exact operation ID.
- Confirmation is rejected when actor, tool, arguments or operation identity do not match.
- A confirmation token is not a substitute for authorization.

### API and Communication Patterns

**Decision:** ASP.NET Core Minimal API with explicit JSON request/response contracts and OpenAPI.

**MVP endpoints**

```text
POST /api/deployments/assist
POST /api/deployments/confirm
GET  /health
GET  /ready
```

The exact endpoint shapes are defined in the contracts section; endpoints are transport-only and do not execute tools.

**Error contract**

```json
{
  "code": "CONFIRMATION_REQUIRED",
  "message": "Explicit confirmation is required for this operation.",
  "traceId": "..."
}
```

Expected failures use stable codes. Provider exceptions, stack traces, secrets and raw tool responses are not exposed.

### AI and Tool Calling

**Decision:** Use a raw `IChatClient` from Microsoft.Extensions.AI in Infrastructure and never `FunctionInvokingChatClient`.

**Why**

- `FunctionInvokingChatClient` can execute tool delegates automatically, which would blur the application authorization boundary.
- Application code must decide whether a proposed call is valid, authorized and confirmed.
- The Infrastructure adapter maps provider-neutral tool metadata to provider schemas and parses model proposals.

**Provider boundary**

```text
Application IToolCallingModel
  -> Infrastructure MicrosoftExtensionsAiToolCallingModel
  -> raw IChatClient
  -> Ollama/Azure provider
```

The adapter does not execute tool delegates. It returns structured `ToolCallProposal` data for application validation.

### Infrastructure and Deployment

**Decision:** Keep a single-process modular monolith for the MVP.

- API project is the composition root.
- Infrastructure implements application-owned model, tool, authorization, confirmation, audit and simulator ports.
- Local Ollama and deterministic fake model are selected through options/DI.
- Future Azure and deployment-platform adapters are added inside Infrastructure.
- No microservice, queue or distributed workflow is introduced for the MVP.

### Decision Impact Analysis

**Implementation sequence**

1. Create isolated projects and boundary tests.
2. Define Domain/Application contracts and deterministic validation.
3. Implement tool registry, execution service and orchestration.
4. Implement authorization, confirmation and audit.
5. Implement local simulator and model adapter.
6. Expose HTTP endpoints and observability.
7. Add tests, configuration and documentation.

**Cross-component dependencies**

- Tool registry descriptors drive model discovery and argument schemas.
- Tool execution uses the same validated argument object as authorization, confirmation and audit.
- Confirmation hashes canonical arguments; audit references the operation and confirmation record.
- The model adapter cannot execute tools; the orchestrator owns the loop.
- The API maps application outcomes only; it does not know provider or simulator types.

## Implementation Patterns & Consistency Rules

### Naming Patterns

**Code**

- PascalCase for classes, records, methods and public properties.
- camelCase for variables and parameters.
- Interfaces use the `I` prefix.
- Async methods end in `Async`.
- One primary public type per file.
- Explicit names: `DeploymentAssistant`, `ToolExecutionService`, `ConfirmDeploymentOperation`, `OperationAuditRecord`.
- Avoid generic names such as `Helper`, `Manager`, `Data`, `Info` or `Result`.

**Tools and JSON**

- Tool names use lower_snake_case: `get_deployment_status`, `request_deployment`, `request_rollback`.
- JSON fields use camelCase.
- Status values use lower_snake_case.
- Error codes use uppercase snake_case.
- Dates/timestamps use UTC ISO-8601.

**Database**

- EF Core entity and property names use PascalCase.
- Table and column names follow EF Core conventions unless a migration explicitly requires otherwise.
- Audit and confirmation identifiers are stable opaque IDs; callers never rely on database integer IDs.

### Structure Patterns

**Project organization**

- Domain contains only deployment concepts and invariants.
- Application contains use cases, policies, application-owned contracts and orchestration.
- Infrastructure contains provider, persistence, simulator and platform adapters.
- API contains transport mapping, endpoint registration, composition and HTTP error handling.
- Tests mirror production areas and are kept in `tests/DevOpsAI.Deployment.*`.

**File organization**

- A use case owns its request/result types in the same capability folder.
- Ports are grouped by responsibility, not by provider.
- Infrastructure adapters are grouped by provider/technology (`AI`, `Tools`, `Persistence`, `Simulator`, `Authorization`).
- No shared `Common` or generic framework project is added for Project 3.

### Format Patterns

**API responses**

- Success responses are explicit typed JSON objects.
- Errors use `{ code, message, traceId }`.
- A confirmation-required response is a normal application outcome, not an HTTP error.
- `200` is used for a completed assistant response; `400` for invalid input; `401/403` for auth when introduced; `409` for confirmation conflicts; `503` for unavailable dependencies; `500` for unexpected failures.

**Tool contracts**

- Tool arguments are a validated application-owned object, not arbitrary `Dictionary<string, object>`.
- Tool results are typed and validated before use.
- Tool errors are categorized by application-owned codes.
- Model-generated arguments and results are never trusted by direct cast or unchecked deserialization.

### Communication Patterns

**Model/tool loop**

- The model receives tool schemas and natural-language context.
- The model returns `ToolCallProposal` objects.
- Application validates and executes only registered tools.
- Tool results are converted to `ToolCallOutcome` and fed back to the model only after validation.
- The loop is sequential and bounded by configured maximum calls/depth.

**Authorization and confirmation**

- `ActorContext` is explicit.
- Authorization decisions are deterministic application policy.
- Confirmation is a separate explicit request.
- Confirmation hashes canonical arguments and binds to operation ID and actor.

### Process Patterns

**Async I/O**

- Every async I/O method accepts `CancellationToken`.
- Caller cancellation is rethrown; timeout cancellation is translated to a safe application error.
- No `.Result`, `.Wait()` or unbounded external call.

**Validation and errors**

- Validate request, model proposal, tool argument, tool result and confirmation at the boundary where each value enters.
- Expected failures are represented by application outcomes or typed exceptions.
- No broad catch that converts all failures into success.
- Never expose provider exceptions, stack traces, secrets or raw tool responses.

**Configuration**

- Use `IOptions<T>` for grouped configuration.
- Environment variables and local secret storage supply secrets.
- Configuration keys are documented and no real secret is committed.

### Enforcement Guidelines

All agents MUST:

- Preserve the project reference graph and pass boundary tests.
- Keep provider/platform SDK types out of Domain and Application.
- Never use `FunctionInvokingChatClient` or an executable `AIFunction` delegate for application-controlled tools.
- Never allow model output to authorize or confirm an operation.
- Validate model proposals and tool results before use.
- Propagate cancellation and apply configured timeout.
- Add focused tests for every security or orchestration rule.
- Run `dotnet build`, `dotnet test` and `dotnet format --verify-no-changes`.

**Good examples**

```text
ToolExecutionService.ValidateArgumentsAsync(...)
ToolExecutionService.AuthorizeAsync(...)
ToolExecutionService.ConfirmAsync(...)
ToolExecutionService.ExecuteAsync(...)
ToolExecutionService.ValidateResultAsync(...)
```

**Anti-patterns**

```text
model directly calls a tool
model decides authorization
Dictionary<string, object> arguments without schema validation
raw provider exception returned to API
generic ToolManager that executes every tool
silent fallback to fabricated deployment data
```

## Project Structure & Boundaries

### Complete Project Directory Structure

```text
src/
+-- DevOpsAI.Deployment.Domain/
|   +-- Deployments/
|   |   +-- DeploymentIdentifier.cs
|   |   +-- DeploymentStatus.cs
|   |   +-- DeploymentHistoryEntry.cs
|   |   +-- DeploymentRecord.cs
|   +-- Environments/
|   |   +-- EnvironmentIdentifier.cs
|   |   +-- EnvironmentSnapshot.cs
|   +-- Services/
|   |   +-- ServiceIdentifier.cs
|   |   +-- ServiceHealth.cs
|   +-- Operations/
|   |   +-- OperationType.cs
|   |   +-- OperationRisk.cs
|   |   +-- OperationIdentity.cs
|   +-- ProjectMarker.cs
|
+-- DevOpsAI.Deployment.Application/
|   +-- Assistant/
|   |   +-- DeploymentAssistant.cs
|   |   +-- AssistDeploymentRequest.cs
|   |   +-- AssistDeploymentResponse.cs
|   +-- ToolCalling/
|   |   +-- ToolDescriptor.cs
|   |   +-- ToolCallProposal.cs
|   |   +-- ToolCallOutcome.cs
|   |   +-- ToolRegistry.cs
|   |   +-- ToolCallOrchestrator.cs
|   |   +-- ToolExecutionService.cs
|   |   +-- ToolArgumentValidator.cs
|   |   +-- ToolResultValidator.cs
|   +-- Tools/
|   |   +-- IDeploymentTool.cs
|   |   +-- IDeploymentToolExecutor.cs
|   |   +-- DeploymentToolContracts.cs
|   +-- Security/
|   |   +-- ActorContext.cs
|   |   +-- IActorAuthorizationPolicy.cs
|   |   +-- IConfirmationStore.cs
|   |   +-- ConfirmDeploymentOperation.cs
|   +-- Audit/
|   |   +-- OperationAuditRecord.cs
|   |   +-- IOperationAuditStore.cs
|   +-- Ports/
|   |   +-- IToolCallingModel.cs
|   |   +-- ToolCallingModelResponse.cs
|   +-- Configuration/
|   |   +-- DeploymentOptions.cs
|   |   +-- ToolExecutionOptions.cs
|   |   +-- ConfirmationOptions.cs
|   +-- ProjectMarker.cs
|
+-- DevOpsAI.Deployment.Infrastructure/
|   +-- AI/
|   |   +-- MicrosoftExtensionsAiToolCallingModel.cs
|   |   +-- AiOptions.cs
|   +-- Tools/
|   |   +-- SimulatorDeploymentTool.cs
|   |   +-- SimulatorDeploymentToolDefinitions.cs
|   +-- Simulator/
|   |   +-- SimulatorDeploymentStore.cs
|   |   +-- SimulatorSeedData.cs
|   +-- Persistence/
|   |   +-- DeploymentDbContext.cs
|   |   +-- Entities/
|   |   +-- SqliteOperationAuditStore.cs
|   |   +-- SqliteConfirmationStore.cs
|   +-- Security/
|   |   +-- LocalActorIdentityProvider.cs
|   |   +-- LocalAuthorizationPolicy.cs
|   +-- DependencyInjection.cs
|   +-- ProjectMarker.cs
|
+-- DevOpsAI.Deployment.Api/
|   +-- Contracts/
|   |   +-- AssistDeploymentRequest.cs
|   |   +-- AssistDeploymentResponse.cs
|   |   +-- ConfirmDeploymentOperationRequest.cs
|   |   +-- ApiErrorResponse.cs
|   +-- Endpoints/
|   |   +-- AssistantEndpoints.cs
|   |   +-- ConfirmationEndpoints.cs
|   +-- ErrorHandling/
|   |   +-- DeploymentApiExceptionHandler.cs
|   +-- Observability/
|   |   +-- DeploymentApiObservability.cs
|   |   +-- DeploymentRequestObservabilityMiddleware.cs
|   +-- DependencyInjection.cs
|   +-- Program.cs
|   +-- appsettings.json
|   +-- appsettings.Development.json

tests/
+-- DevOpsAI.Deployment.UnitTests/
|   +-- Domain/
|   +-- ProjectBoundaryTests.cs
+-- DevOpsAI.Deployment.ApplicationTests/
|   +-- Assistant/
|   |   +-- DeploymentAssistantTests.cs
|   +-- ToolCalling/
|   |   +-- ToolRegistryTests.cs
|   |   +-- ToolExecutionServiceTests.cs
|   |   +-- ToolCallOrchestratorTests.cs
|   +-- Security/
|   |   +-- ConfirmationTests.cs
|   |   +-- AuthorizationTests.cs
|   +-- Audit/
|       +-- OperationAuditTests.cs
+-- DevOpsAI.Deployment.IntegrationTests/
|   +-- Api/
|   |   +-- AssistantEndpointsTests.cs
|   |   +-- ConfirmationEndpointsTests.cs
|   +-- Infrastructure/
|   |   +-- MicrosoftExtensionsAiToolCallingModelTests.cs
|   |   +-- SqliteAuditTests.cs
|   |   +-- SimulatorToolTests.cs
|   +-- Fakes/
|   |   +-- FakeToolCallingModel.cs
|   |   +-- FakeDeploymentTool.cs
|   +-- Fixtures/
|       +-- tool-calling-cases.json

docs/
+-- prompts/deployment-assistant/
|   +-- system.md
|   +-- tool-selection.md
|   +-- response-format.md
+-- adr/
    +-- P3-ADR-001-isolated-clean-architecture-module.md
    +-- P3-ADR-002-local-sqlite-audit-and-simulator.md
    +-- P3-ADR-003-application-controlled-tool-calling.md
    +-- P3-ADR-004-confirmation-and-audit.md
    +-- P3-ADR-005-local-provider-and-future-azure.md
    +-- P3-ADR-006-project-4-compatibility.md

PROJECT-3-ARCHITECTURE.md
```

### Architectural Boundaries

**Dependency graph**

```text
DevOpsAI.Deployment.Api
  -> DevOpsAI.Deployment.Application
  -> DevOpsAI.Deployment.Infrastructure

DevOpsAI.Deployment.Infrastructure
  -> DevOpsAI.Deployment.Application
  -> DevOpsAI.Deployment.Domain

DevOpsAI.Deployment.Application
  -> DevOpsAI.Deployment.Domain

DevOpsAI.Deployment.Domain
  -> no project references
```

The API references Infrastructure only in the composition root. Endpoints and HTTP contracts do not use Infrastructure types.

**Component boundaries**

- Domain: deployment/environment/service concepts and invariants.
- Application: use cases, tool registry, orchestrator, execution policy, authorization, confirmation and audit coordination.
- Infrastructure: Microsoft.Extensions.AI, local provider, SQLite, simulator, local identity/policy and future platform adapters.
- API: HTTP contracts, mapping, OpenAPI, correlation and errors.

### Requirements to Structure Mapping

| FR area | Primary location |
|---|---|
| FR1-FR5 natural-language interpretation | `Assistant/DeploymentAssistant` and `Ports/IToolCallingModel` |
| FR6-FR11 tool discovery/selection | `ToolCalling/ToolRegistry`, `ToolDescriptor` |
| FR12-FR16 validation | `ToolArgumentValidator`, `ToolResultValidator` |
| FR17-FR23 execution/orchestration | `ToolExecutionService`, `ToolCallOrchestrator` |
| FR24-FR30 deployment queries/operations | `Tools/DeploymentToolContracts`, simulator tools |
| FR31-FR38 confirmation/authorization | `Security/*`, `ConfirmDeploymentOperation` |
| FR39-FR43 audit/observability | `Audit/*`, API observability |
| FR44-FR50 API/simulator/tests | API projects, Infrastructure simulator, integration tests |

### Integration Points

- API -> Application use cases.
- Application -> application-owned ports.
- Infrastructure -> model, tool, persistence, authorization and simulator adapters.
- API composition root -> Infrastructure registration.
- No Project 3 assembly references Project 1 or Project 2.
- No Project 3 Domain/Application package references provider SDK, EF Core or ASP.NET Core.

### Development Workflow Integration

- P3-01 creates projects, references and boundary tests.
- P3-02 adds Domain contracts.
- P3-03 adds Application contracts and deterministic validation.
- P3-04 adds tool registry and execution.
- P3-05 adds model adapter and tool-call parsing.
- P3-06 adds authorization, confirmation and audit.
- P3-07 adds simulator tools.
- P3-08 adds API endpoints.
- P3-09 adds tests and observability.
- P3-10 adds configuration and documentation.

## Architecture Validation Results

### Coherence Validation

**Decision compatibility**

- .NET 10, ASP.NET Core Minimal API, Microsoft.Extensions.AI, EF Core SQLite, xUnit and NSubstitute are compatible with the repository's existing solution and central package management.
- The raw `IChatClient` decision prevents automatic tool execution and supports application-controlled validation, authorization and confirmation.
- SQLite supports local audit, confirmation and simulator state.
- The modular monolith structure supports the MVP without introducing distributed infrastructure.

**Pattern consistency**

- Application-owned contracts and ports align with Clean Architecture.
- The tool registry, orchestrator and execution service use the same validated argument/result objects.
- Confirmation hashes canonical arguments and audit records reference the operation identity.
- API contracts map application outcomes only and do not depend on provider or simulator types.

**Structure alignment**

- The project tree contains every component needed by the PRD.
- Domain/Application are isolated from provider and persistence frameworks.
- Infrastructure contains the only provider/platform SDK references.
- API is the composition root and is the only presentation project.

### Requirements Coverage Validation

**Functional requirements**

- FR1-FR5: `DeploymentAssistant`, model port and clarification outcomes.
- FR6-FR11: tool registry and descriptors.
- FR12-FR16: argument/result validators.
- FR17-FR23: execution service and bounded orchestration.
- FR24-FR30: deployment query and operation tools.
- FR31-FR38: authorization and explicit confirmation.
- FR39-FR43: audit and observability.
- FR44-FR50: API, simulator, deterministic tests and OpenAPI.

**Non-functional requirements**

- Security: application authorization, confirmation binding, secret-safe logs and untrusted model output.
- Reliability: typed validation, cancellation, timeout, partial failure and audit persistence rules.
- Portability: provider/platform adapters and application-owned contracts.
- Testability: deterministic fake model/tools and boundary tests.
- Observability: trace IDs, safe stage/outcome logs and stable errors.

### Implementation Readiness Validation

**Decision completeness**

- Critical decisions have rationale and explicit consequences.
- Project structure and dependency graph are complete.
- Naming, format, communication and process patterns are defined.
- The first implementation story is P3-01, the solution skeleton.

**Structure completeness**

- Production projects, test projects, contracts, adapters, persistence, prompts and ADR paths are defined.
- Integration points and project references are explicit.
- No circular project reference is introduced.

**Gap analysis**

| Priority | Gap | Resolution |
|---|---|---|
| Critical | Local model may not support tool calling consistently | Benchmark a supported local model; keep deterministic fake model for routine tests. |
| Critical | Production identity and policy are not defined | MVP uses local deterministic identities/policy; production auth remains a future adapter. |
| Important | Exact deployment/tool schemas are not yet fixed | Define schemas in P3-02/P3-03 from the PRD; use one schema source for model discovery and validation. |
| Important | External platform audit atomicity differs from local simulator | Local simulator and audit use one SQLite transaction; future external adapters require documented compensation/verification. |
| Important | Confirmation expiry and replay behavior need a concrete policy | Define expiry and replay rules in P3-06; store the operation hash and status. |
| Deferred | Azure DevOps endpoint, permissions and rate limits | Add only after the simulator MVP and adapter contract are stable. |

### Architecture Completeness Checklist

- [x] Project context and PRD analyzed.
- [x] Complexity and technical constraints identified.
- [x] Clean Architecture boundaries established.
- [x] Critical technology decisions documented.
- [x] Tool-calling and execution boundaries defined.
- [x] Authorization, confirmation and audit rules defined.
- [x] Project structure and dependency graph defined.
- [x] Implementation patterns and naming rules defined.
- [x] Testing and observability strategy defined.
- [x] MVP/future boundaries identified.
- [x] Pending decisions and risks recorded.

### Architecture Readiness Assessment

**Overall status:** Ready for implementation planning.

**Confidence:** High for the MVP architecture; medium for local provider tool-call support until a model benchmark is completed.

**Key strengths**

- Clear trust boundary between model proposals and application execution.
- Deterministic validation, authorization and confirmation.
- Isolated Project 3 module without coupling to Projects 1 or 2.
- Local-first simulator and test strategy.
- Explicit Project 4 compatibility without MCP implementation.

**Implementation handoff**

- First story: P3-01 solution skeleton only.
- Then P3-02 Domain contracts.
- Do not implement business logic in P3-01.
- Every story must preserve the dependency graph and pass boundary tests.

## Detailed Component Architecture

### Component Diagram

```mermaid
flowchart LR
    Client[API consumer] --> API[Deployment API]

    subgraph Presentation
        API
    end

    subgraph Application
        Assistant[DeploymentAssistant]
        Orchestrator[ToolCallOrchestrator]
        Registry[ToolRegistry]
        Executor[ToolExecutionService]
        Auth[Authorization Policy]
        Confirm[Confirmation Use Case]
        Audit[Audit Coordinator]
        ModelPort[IToolCallingModel]
        ToolPort[IDeploymentTool]
        StorePorts[Audit / Confirmation Ports]
    end

    subgraph Domain
        DomainTypes[Deployment / Environment / Service / Operation]
    end

    subgraph Infrastructure
        AiAdapter[Microsoft.Extensions.AI Adapter]
        ToolAdapters[Simulator Tool Adapters]
        Sqlite[EF Core SQLite]
        LocalAuth[Local Identity / Policy]
        Future[Future Azure / Platform Adapters]
    end

    API --> Assistant
    Assistant --> Orchestrator
    Orchestrator --> Registry
    Orchestrator --> ModelPort
    Orchestrator --> Executor
    Executor --> Auth
    Executor --> Confirm
    Executor --> ToolPort
    Executor --> Audit
    Assistant --> DomainTypes
    ModelPort --> AiAdapter
    ToolPort --> ToolAdapters
    StorePorts --> Sqlite
    Auth --> LocalAuth
    Future -. future adapter .-> ToolPort
```

### Component Responsibilities

| Component | Responsibility |
|---|---|
| `DeploymentAssistant` | Validate the request, invoke the model/orchestrator, assemble the response and propagate cancellation. |
| `IToolCallingModel` | Application-owned model port for tool-aware completions; no provider SDK types. |
| `ToolRegistry` | Discover available tools and resolve a proposal to a registered contract/executor. |
| `ToolCallOrchestrator` | Execute a bounded model/tool loop and feed validated tool results back to the model. |
| `ToolExecutionService` | Validate arguments, authorize, require confirmation, execute, validate results and coordinate audit. |
| `ToolArgumentValidator` | Validate model-proposed arguments against the registered tool contract. |
| `ToolResultValidator` | Validate tool output before it is returned or used by another call. |
| `IActorAuthorizationPolicy` | Deterministically authorize an actor for a tool and arguments. |
| `ConfirmDeploymentOperation` | Create and verify a confirmation bound to operation ID, actor and argument hash. |
| `IOperationAuditStore` | Persist state-changing attempt/audit records. |
| `MicrosoftExtensionsAiToolCallingModel` | Map application tool schemas to Microsoft.Extensions.AI and parse model proposals. |
| `SimulatorDeploymentTool` | Implement deployment/environment/service tools against deterministic local state. |
| `DeploymentDbContext` | Persist audit, confirmation and simulator state in SQLite. |
| API endpoints | Map HTTP and JSON only; no provider/tool execution. |

## Tool Calling Flow

### End-to-End Sequence

```mermaid
sequenceDiagram
    participant C as Client
    participant API as Deployment API
    participant A as DeploymentAssistant
    participant O as ToolCallOrchestrator
    participant M as IToolCallingModel
    participant R as ToolRegistry
    participant E as ToolExecutionService
    participant P as Authorization/Confirmation
    participant T as Deployment Tool
    participant D as Audit Store

    C->>API: POST assist(request, actor)
    API->>A: AssistAsync(request, cancellation)
    A->>O: Start(request)
    O->>M: CompleteAsync(context + tool schemas)
    M-->>O: ToolCallProposal[]

    loop bounded sequential calls
        O->>R: Resolve(toolName)
        R-->>O: ToolContract + executor
        O->>E: ExecuteAsync(proposal, actor)
        E->>E: Validate arguments
        E->>P: Authorize
        P-->>E: Authorized/Denied
        alt state-changing and not confirmed
            E->>D: Create pending audit
            E-->>O: ConfirmationRequired(operationId, args)
            O-->>A: ConfirmationRequired
            A-->>API: confirmation_required
            API-->>C: operation details
        else read-only or confirmed
            E->>T: Execute(validated args)
            T-->>E: ToolResult
            E->>E: Validate result
            E->>D: Record outcome
            E-->>O: ToolCallOutcome
            O->>M: Continue with validated result
        end
    end

    O-->>A: Final response or partial failure
    A-->>API: typed outcome
    API-->>C: JSON response
```

### Orchestration Rules

- The model can propose zero, one or multiple calls.
- Calls are executed sequentially in MVP.
- The maximum number of calls/depth is configurable and initially bounded to 5.
- A tool result is validated before it is sent back to the model.
- A model proposal for an unknown tool is rejected.
- A model proposal with invalid arguments is rejected before authorization or execution.
- A state-changing proposal is not executed until authorization and confirmation succeed.
- Partial results are returned with explicit `partial_failure` status when a later call fails.
- The model cannot decide that an operation is authorized or confirmed.

## Application Contracts

### Model Port

```csharp
public interface IToolCallingModel
{
    Task<ToolCallingModelResponse> CompleteAsync(
        ToolCallingModelRequest request,
        CancellationToken cancellationToken);
}

public sealed record ToolCallingModelRequest(
    string UserRequest,
    IReadOnlyList<ToolDescriptor> Tools,
    IReadOnlyList<ToolCallOutcome> PreviousResults);

public sealed record ToolCallingModelResponse(
    IReadOnlyList<ToolCallProposal> Proposals,
    string? FinalText);
```

### Tool Registry and Contracts

```csharp
public sealed record ToolDescriptor(
    string Name,
    string Description,
    JsonElement ArgumentsSchema,
    ToolRisk Risk,
    bool ConfirmationRequired);

public sealed record ToolCallProposal(
    string CallId,
    string ToolName,
    JsonElement Arguments);

public sealed record ToolCallOutcome(
    string CallId,
    string ToolName,
    ToolOutcomeStatus Status,
    JsonElement? Result,
    ToolError? Error);

public interface IDeploymentTool
{
    Task<ToolCallOutcome> ExecuteAsync(
        ToolCallProposal proposal,
        CancellationToken cancellationToken);
}
```

The registry resolves a tool name to a contract and executor. It does not accept arbitrary delegates or model-supplied executors.

### Assistant and Confirmation Contracts

```csharp
public sealed record AssistDeploymentRequest(
    string NaturalLanguageRequest,
    string ActorId,
    string? Context);

public sealed record AssistDeploymentResponse(
    AssistantOutcomeStatus Status,
    string? Answer,
    ProposedOperation? ProposedOperation,
    IReadOnlyList<ToolCallOutcome> ToolOutcomes,
    string TraceId);

public sealed record ConfirmDeploymentOperationRequest(
    string OperationId,
    string ActorId,
    bool Confirmed);
```

### Tool Argument and Result Validation

Each tool contract owns a deterministic validator:

```text
proposal.toolName
  -> registry contract
  -> schema/type validation
  -> domain-specific validation
  -> canonical arguments
  -> authorization
  -> confirmation/execution
```

Validation must reject:

- unknown properties;
- missing required properties;
- unsupported enum values;
- invalid identifiers;
- out-of-range values;
- duplicate arguments;
- arguments that cannot be canonicalized;
- tool results with a mismatched status/schema.

### Example Confirmation Response

```json
{
  "status": "confirmation_required",
  "operation": {
    "operationId": "op_...",
    "toolName": "request_rollback",
    "arguments": {
      "deploymentId": "dep-123",
      "environmentId": "prod"
    },
    "argumentHash": "...",
    "expiresAtUtc": "2026-12-14T14:05:36Z"
  },
  "traceId": "..."
}
```

The client must explicitly confirm the operation ID; the server revalidates the actor, tool, arguments and hash.

## Tool Registry and Discovery

### Registry Strategy

- Tool descriptors are defined in Application or in a small Infrastructure registration module.
- The registry is built at startup from registered tool contracts.
- Model discovery uses the registry's stable descriptors.
- The registry is the only authority for tool-name resolution.
- Tool descriptions are versioned prompt assets or application-owned metadata.
- Unknown or disabled tools are never sent to the model.

### MVP Tool Set

| Tool | Risk | Confirmation |
|---|---|---|
| `get_deployment_status` | Read-only | No |
| `get_deployment_history` | Read-only | No |
| `get_environment_info` | Read-only | No |
| `get_service_status` | Read-only | No |
| `validate_deployment` | Read-only | No |
| `request_deployment` | State-changing | Yes |
| `request_rollback` | State-changing | Yes |

Tool schemas use explicit properties, enums and limits. The model receives schemas only for enabled tools.

## Microsoft.Extensions.AI Integration

### Adapter Rules

- Infrastructure contains `Microsoft.Extensions.AI` and provider SDK types.
- The adapter uses raw `IChatClient`.
- It maps application tool descriptors to provider tool schemas.
- It parses `FunctionCallContent`/provider response content into `ToolCallProposal`.
- It never uses `FunctionInvokingChatClient`.
- It never supplies executable `AIFunction` delegates to the model.
- It translates provider exceptions to application-owned model errors.
- It applies model ID, temperature, timeout and cancellation options.

### Provider Strategy

**MVP**

- Local Ollama via the repository's existing OllamaSharp/Microsoft.Extensions.AI pattern.
- Deterministic fake model for routine tests.
- A model benchmark is required before claiming tool-call support.

**Future**

- Azure OpenAI / Azure AI Foundry adapter behind `IToolCallingModel`.
- Provider selection through configuration.
- No provider-specific type enters Application or Domain.

## Authorization, Confirmation and Audit

### Authorization

`IActorAuthorizationPolicy` evaluates actor, tool, operation risk and validated arguments. The MVP uses local deterministic policy data. The model does not participate in authorization.

### Confirmation

- Confirmation is required only for state-changing tools.
- A pending operation has an operation ID, actor, tool, canonical arguments, argument hash, expiry and status.
- Confirmation is explicit and separate from the original natural-language request.
- Confirmation mismatch, expiry or replay is rejected.
- Confirmation is not used as authorization.

### Audit

`OperationAuditRecord` contains:

- audit ID;
- operation ID;
- request ID/trace ID;
- actor ID;
- tool name;
- canonical argument hash;
- authorization decision;
- confirmation status;
- execution outcome;
- safe error category;
- created/updated timestamps.

Audit records are created before execution. The local simulator and audit outcome are persisted in one SQLite transaction. If audit persistence is unavailable, the operation is not executed.

For future external platforms, atomic audit + external side effects is not guaranteed. The adapter must define compensation or verification; this is a pending ADR-level decision.

## Error, Timeout and Cancellation Strategy

### Error Categories

| Category | HTTP / Outcome |
|---|---|
| `INVALID_REQUEST` | 400 |
| `INVALID_TOOL_ARGUMENTS` | 400 |
| `UNKNOWN_TOOL` | 400 |
| `CONFIRMATION_REQUIRED` | 200 normal outcome |
| `CONFIRMATION_MISMATCH` | 409 |
| `AUTHORIZATION_DENIED` | 403 |
| `TOOL_TIMEOUT` | 504 or safe 503 |
| `TOOL_CANCELLED` | 499/controlled cancellation |
| `MODEL_UNAVAILABLE` | 503 |
| `INVALID_MODEL_OUTPUT` | 502/500 categorized |
| `AUDIT_UNAVAILABLE` | 503; no execution |
| `INTERNAL_ERROR` | 500 |

### Timeout and Cancellation

- `CancellationToken` propagates from HTTP through model, orchestration and tool calls.
- Caller cancellation is rethrown and mapped to cancellation outcome.
- External calls use linked timeout cancellation.
- Timeout is translated to `TOOL_TIMEOUT` or `MODEL_TIMEOUT`.
- No `.Result`, `.Wait()` or unbounded wait.
- A timed-out tool is never presented as successful.

### Partial Failure

If a multi-call sequence has a valid partial result and a later failure:

- return `partial_failure`;
- include validated successful tool outcomes;
- include a safe failure category;
- do not claim the complete request succeeded;
- do not invent missing data.

## Observability

### Structured Logs

Log:

- request/trace ID;
- stage (`model`, `registry`, `validation`, `authorization`, `confirmation`, `tool`, `audit`);
- outcome;
- duration;
- tool name;
- argument hash;
- failure category;
- model/provider and model ID.

Never log:

- API keys or credentials;
- full prompts or generated responses;
- full tool arguments/results when they may contain sensitive data;
- raw provider exceptions or stack traces to clients.

### Metrics

- model call count/duration/failure;
- proposal count;
- tool call count/duration/failure;
- validation failure count;
- authorization decision count;
- confirmation required/matched/mismatched;
- audit persistence failure;
- orchestration depth.

## Testing Strategy

### Domain Tests

- identifiers and operation invariants;
- operation risk/confirmation rules;
- no infrastructure dependencies.

### Application Tests

- model proposes no tool;
- model proposes one tool;
- model proposes multiple tools;
- unknown tool is rejected;
- invalid arguments are rejected before authorization/execution;
- read-only tool executes;
- state-changing tool requires authorization and confirmation;
- denied authorization does not execute;
- missing/mismatched confirmation does not execute;
- tool result is validated;
- partial failure is returned;
- cancellation propagates;
- timeout maps to safe error;
- audit is created for denied/cancelled/failed/succeeded attempts.

### Infrastructure Tests

- fake `IChatClient` returns structured tool calls;
- adapter rejects malformed provider output;
- adapter never invokes a tool delegate;
- local simulator state and history behavior;
- SQLite audit/confirmation persistence and restart;
- local authorization policy.

### API Integration Tests

- valid read-only request;
- confirmation-required response;
- confirmation endpoint success/mismatch/expiry;
- invalid request;
- denied authorization;
- provider unavailable;
- tool timeout/cancel;
- stable error contract and trace ID;
- OpenAPI schema.

### Test Rules

- Routine tests do not call real LLMs or networks.
- Use NSubstitute for application ports.
- Use fake `IChatClient` for provider adapter tests.
- Use temporary SQLite databases.
- Use deterministic simulator seed data.
- Do not assert exact LLM wording.
- Assert tool selection, validation, authorization, confirmation, audit, errors and state transitions.

## Configuration

### Local MVP

```text
Deployment:DatabasePath
Deployment:SimulatorSeedPath
Ai:Provider=Ollama
Ai:ModelId=<local model>
Ai:Endpoint=<local endpoint>
Ai:TimeoutSeconds
ToolExecution:TimeoutSeconds
ToolExecution:MaxCalls
ToolExecution:MaxDepth
Confirmation:ExpiryMinutes
Authorization:PolicySource
```

Use environment variables or user secrets for provider credentials. The local MVP can use a deterministic fake model and no secret.

### Future Azure

```text
Ai:Provider=AzureOpenAI
Ai:Endpoint
Ai:ModelId
Ai:ApiKey
DeploymentPlatform:Provider=AzureDevOps
DeploymentPlatform:Organization
DeploymentPlatform:Project
DeploymentPlatform:Token
```

Provider-specific keys remain in Infrastructure configuration. No real secret is committed.

## Reuse and New Components

### Reuse from Projects 1 and 2

**Reuse patterns, not assemblies**

- .NET 10 / C# conventions.
- Minimal API and OpenAPI patterns.
- `IOptions<T>` and environment configuration.
- Microsoft.Extensions.AI adapter pattern.
- Structured output/validation patterns.
- Safe error/correlation middleware.
- xUnit/NSubstitute/Test Host test structure.
- Project boundary tests and Clean Architecture isolation.
- Versioned prompt assets.

**Do not reuse directly**

- `DevOpsAI.Api`, `DevOpsAI.Application`, `DevOpsAI.Infrastructure`.
- `DevOpsAI.Rag.*` assemblies.
- Project 1's `IAiTextGenerator` because it is text-only and does not cover tool proposals.
- Project 2's RAG contracts because they solve grounded retrieval, not deployment tools.

### New Project 3 Components

- tool descriptors and registry;
- model tool-call proposal contract;
- bounded tool-call orchestrator;
- tool execution service;
- argument/result validators;
- authorization policy;
- confirmation lifecycle;
- operation audit;
- local deployment simulator;
- deployment-specific API contracts;
- future platform adapter boundary.

## MVP vs Future

### MVP

- One local modular monolith.
- Local SQLite audit, confirmation and simulator state.
- Local Ollama or deterministic fake model.
- Sequential tool calls only.
- Four read-only tools, validation tool and two state-changing tools.
- Local deterministic actor/policy.
- Explicit confirmation and audit.
- Safe logs, health/readiness and OpenAPI.
- Offline tests and integration tests.

### Future

- Azure DevOps / Azure platform adapters.
- Real identity, RBAC and approval policy.
- Durable confirmation and conversation state.
- Parallel tool execution, retries and compensation.
- Distributed observability and audit storage.
- Production rate limits and secrets management.
- MCP exposure through Project 4.

## Risks and Pending Decisions

| Risk / decision | Mitigation / status |
|---|---|
| Local model does not reliably produce tool calls | Benchmark supported local model; keep deterministic fake model. |
| Model hallucinates tool names or arguments | Registry resolution + deterministic schema/domain validation. |
| Model proposes destructive operation | Risk classification, authorization, confirmation and audit. |
| Confirmation replay or mismatch | Operation ID, actor, argument hash, expiry and status checks. |
| Audit persistence failure | Block execution; local simulator/audit transaction; external compensation pending. |
| Multi-call loop becomes unbounded | Configurable max calls/depth and explicit partial failure. |
| Tool result is malicious or malformed | Validate schema and domain invariants before use. |
| Provider schema differs from application contract | Keep mapping in Infrastructure and test malformed outputs. |
| Local policy is not production authorization | Mark MVP-only; future identity/policy adapter. |
| Azure integration changes semantics | Use adapter contract and integration tests; no provider type in Application. |
| Project 4 coupling | Expose application-owned contracts only; no MCP implementation in Project 3. |

**Pending decisions**

- Exact local model and benchmark threshold.
- Exact tool argument schemas and enum values.
- Confirmation expiry and replay policy.
- Local actor/policy format.
- External platform audit compensation.
- Future Azure DevOps permissions and rate-limit behavior.

## Architecture Decision Records

Create the following ADRs during implementation or architecture refinement:

- P3-ADR-001: isolated Project 3 Clean Architecture module.
- P3-ADR-002: SQLite for local audit, confirmation and simulator state.
- P3-ADR-003: application-controlled tool calling with raw `IChatClient`.
- P3-ADR-004: authorization, confirmation and audit sequence.
- P3-ADR-005: local Ollama/fake model and future Azure provider adapter.
- P3-ADR-006: Project 4 compatibility without MCP.

## Definition of Done

Project 3 architecture is implemented when:

- the solution builds and all tests pass;
- Domain/Application project references and package boundaries are enforced;
- no Project 3 assembly references Projects 1 or 2;
- model output is untrusted and cannot execute tools or authorize actions;
- every tool proposal is validated before execution;
- read-only tools execute without confirmation;
- deployment/rollback tools require authorization and explicit confirmation;
- confirmation matches operation ID, actor, tool and argument hash;
- audit records exist for state-changing attempts and outcomes;
- local simulator and SQLite state are deterministic and restartable;
- multi-call orchestration is bounded and handles partial failure;
- cancellation and timeout propagate safely;
- API errors and logs are safe and correlate with a trace ID;
- deterministic tests cover security, validation, orchestration and errors;
- no real provider/network/secret is required by routine tests;
- `dotnet build`, `dotnet test` and `dotnet format --verify-no-changes` pass;
- README, OpenAPI, prompts and architecture/ADRs match implementation;
- no MCP or future platform code is added prematurely.
