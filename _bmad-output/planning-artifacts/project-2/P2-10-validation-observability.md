# P2-10 - Automated validation, evaluation, and observability

- ID: P2-10
- Title: Automated validation, evaluation, and observability
- Type: User Story

## Description
As the team validating the MVP, we need reproducible tests and sufficient observability to confirm that the system retrieves relevant information, generates answers with valid citations, and remains reliable in error scenarios or after process restarts.

## Objective
Establish automated validation, evaluation metrics, and operational traceability for the local RAG MVP.

## Technical Context
The project requires offline measurements against a controlled corpus and validation against expected results. The solution must not depend on real keys or external LLMs in routine tests; observability must record durations and outcomes without exposing sensitive content.

## Scope
- Create a baseline set of application and integration tests for generation, citations, and retrieval.
- Define a local evaluation strategy using representative questions with known relevance.
- Record basic metrics for latency, successful outcomes, answers with citations, and insufficient-evidence cases.
- Verify result consistency after process restarts and document changes.
- Prepare for future post-MVP improvements without introducing unnecessary complexity.

## Verifiable Acceptance Criteria
1. Automated tests run without real keys or external network access.
2. Evaluation measures at least relevant retrieval and citation validity.
3. Insufficient-content answers are clearly distinguished from technical failures.
4. Logs and metrics contain no sensitive user or document content.
5. The local collection is validated through at least an ingestion, query, replacement, and deletion sequence.

## Affected Components
- `tests/DevOpsAI.Rag.UnitTests/`
- `tests/DevOpsAI.Rag.ApplicationTests/`
- `tests/DevOpsAI.Rag.IntegrationTests/`
- `docs/prompts/runbook-chatbot/`
- `docs/api/`
- `src/DevOpsAI.Rag.Api/ErrorHandling/`

## Dependencies
- Depends on all preceding stories.
- Starts when the MVP can support a real query and persistence flow.

## Expected Tests
- Full end-to-end integration test suite.
- Evaluation with a controlled corpus and valid-citation checks.
- Observability and safe-logging validation.

## Definition of Done
- The project has automated tests covering the MVP's core functionality.
- Answers, citations, and retrieval can be evaluated without a production environment.
- The solution provides a solid verification and observability foundation for future Project 2 evolution.

## Tasks / Subtasks

- [x] Add offline lifecycle coverage for ingestion, query, replacement, deletion, and process restart.
- [x] Extend the controlled evaluation to report retrieval Recall@k/MRR and citation validity.
- [x] Add safe API request/chat logs and built-in metrics for latency and outcomes.
- [x] Add offline tests distinguishing insufficient evidence from technical failures and verifying sensitive payloads are omitted.
- [x] Run build, full tests, formatter, and architecture validation.

## Dev Agent Record

### Implementation Plan

Reuse the existing TestHost, synthetic corpus, SQLite fixtures, and deterministic fakes. Add only the API observability required by P2-10, extend the existing evaluation fixture to validate citations, and add focused offline lifecycle/error/logging tests.

### Decisions

- Use `System.Diagnostics.Metrics` and structured `ILogger` events so P2-10 adds no package dependency.
- Record only endpoint templates, HTTP outcomes, durations, chat status, citation count, and trace IDs.
- Keep insufficient evidence as a successful HTTP chat outcome and expose technical failures through the existing safe error contract.

### Completion Notes

Implemented P2-10 validation and observability:
- Added safe request/chat structured logs and built-in `System.Diagnostics.Metrics` instruments.
- Added offline lifecycle coverage for ingestion, query, replacement, deletion, and host restart.
- Added technical-failure and safe-log/metric tests using deterministic fakes.
- Extended the synthetic retrieval evaluation to report Recall@k, MRR, and citation validity.
- Documented the safe observability contract.

Validation:
- `dotnet build devops-ai-assistant.sln --no-restore`: passed with 0 warnings and 0 errors.
- `dotnet test devops-ai-assistant.sln --no-build --no-restore`: passed, 199 tests.
- Targeted `dotnet format ... whitespace --verify-no-changes --include ...`: passed for every changed C# file.
- Full `dotnet format devops-ai-assistant.sln --verify-no-changes --no-restore`: blocked by pre-existing end-of-line violations in unrelated files; P2-10 changed files pass targeted formatting.
- `git diff --check`: passed.
- `RagProjectBoundaryTests` passed as part of the full suite.

### Debug Log

- The initial observability test failed because the API had no safe request/chat completion events or metrics.

### Senior Developer Review (AI)

- Medium: request observability used endpoint display names rather than route templates. The middleware now reads `RouteEndpoint.RoutePattern.RawText`, and the integration test verifies `/api/chat`.
- Medium: the metrics test asserted instrument names but did not verify metric tags. The test now captures tags and verifies that sensitive document/question markers are absent.
- Medium: the provider-failure test checked the HTTP response but not the captured logs. The test now verifies that the sensitive provider detail is absent from logs.

All P2-10 acceptance criteria are implemented. The review fixes are covered by focused integration tests.

## File List

- `_bmad-output/planning-artifacts/project-2/P2-10-validation-observability.md`
- `docs/api/project-2-openapi.md`
- `src/DevOpsAI.Rag.Api/DependencyInjection.cs`
- `src/DevOpsAI.Rag.Api/Endpoints/ChatEndpoints.cs`
- `src/DevOpsAI.Rag.Api/Observability/RagApiObservability.cs`
- `src/DevOpsAI.Rag.Api/Observability/RagRequestObservabilityMiddleware.cs`
- `src/DevOpsAI.Rag.Api/Program.cs`
- `tests/DevOpsAI.Rag.IntegrationTests/ChatEndpointsTests.cs`
- `tests/DevOpsAI.Rag.IntegrationTests/Persistence/SqliteRunbookKnowledgeIndexTests.cs`

## Change Log

- 2026-12-14: Started P2-10 implementation and added the BMAD task sequence.
- 2026-12-14: Implemented P2-10 validation, evaluation, and safe observability.
- 2026-12-14: Completed the independent senior code review and fixed route-template logging plus observability test gaps.

## Status

done
