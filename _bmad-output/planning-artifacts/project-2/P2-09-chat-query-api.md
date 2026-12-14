# P2-09 - Chat query API and insufficient-evidence handling

- ID: P2-09
- Title: Chat query API and insufficient-evidence handling
- Type: User Story

## Description
As a technical support user, I need to query the corpus in natural language and receive an answer based on retrieved evidence with verifiable references, or a clear abstention when the information is unavailable.

## Objective
Expose the query and answer layer over HTTP, incorporating retrieval, grounded generation, and insufficient-evidence handling.

## Technical Context
The chat API is the MVP's core value: it must retrieve relevant chunks and generate a useful, safe answer without inventing facts. The policy must clearly define what happens when there are not enough passages to answer a question.

## Scope
- Define an endpoint for `POST /api/chat/query` (or equivalent) with a question and user context.
- Integrate the `AskRunbookQuestion` use case with retrieval and grounded generation.
- Define a response structure containing the final answer, citations, evidence assessment, and result status.
- Establish an abstention pattern when evidence is insufficient or chunks do not cover the question.
- Ensure the transport does not reveal secrets or call external providers during tests without configuration.

## Verifiable Acceptance Criteria
1. A query with sufficient evidence returns an answer accompanied by references to retrieved documents/chunks.
2. A query without sufficient evidence returns an explicit insufficient-information status and generates no unsupported facts.
3. The API returns structured results with system status and verifiable references.
4. Answers contain only information supported by the loaded corpus.
5. Transport and DTOs contain no Infrastructure or provider implementation details.

## Affected Components
- `src/DevOpsAI.Rag.Api/Endpoints/`
- `src/DevOpsAI.Rag.Api/Contracts/`
- `src/DevOpsAI.Rag.Application/Chat/`
- `src/DevOpsAI.Rag.Infrastructure/Generation/`

## Dependencies
- Depends on `P2-06`, `P2-07`, and `P2-08`.
- Requires the retrieval pipeline, grounded generation, and document API.

## Expected Tests
- Endpoint integration tests with a controlled corpus.
- Successful-answer and insufficient-evidence cases.
- Verification that citations are present and valid.

## Definition of Done
- Chat queries return verifiable evidence and make clear decisions about insufficient evidence.
- The API presents a consistent contract to HTTP clients.
- The final result is confirmed not to depend on unretrieved external knowledge.

## Tasks / Subtasks

- [x] Implement `AskRunbookQuestion` orchestration for embedding, retrieval, and grounded generation.
- [x] Add `POST /api/chat` HTTP contracts, endpoint mapping, validation, and safe trace IDs.
- [x] Add offline application and TestHost integration tests for answered, insufficient-evidence, and invalid-input cases.
- [x] Run build, full tests, formatter, whitespace checks, and Clean Architecture boundary verification.

## Dev Agent Record

### Implementation Plan

Reuse the existing `GenerateRunbookAnswer` use case and P2-06 retrieval contracts. Add a focused Application orchestrator that embeds the question, searches the knowledge index, and delegates grounded generation. Expose only HTTP-owned DTOs through a Minimal API endpoint and keep provider/persistence details in Infrastructure.

### Decisions

- Used `POST /api/chat`, the approved equivalent of the story's `/api/chat/query` example, because it matches the Project 2 architecture contract.
- Kept the request to the question-only contract already defined by the architecture; no optional user-context field was added without an Application consumer.
- Added `evidenceAssessment` to distinguish `sufficient` from `insufficient` alongside the stable `answered`/`insufficient_evidence` status.
- Mapped citations exclusively from trusted `CitationReference` metadata created by Application; no model-provided document metadata is accepted.
- Used controlled in-process fakes for embedding and generation in integration tests; no real Ollama, network, credentials, or secrets are required.

### Completion Notes

Implemented the P2-09 query flow and endpoint. A sufficient result returns `answered`, trusted chunk citations, and a trace ID. An insufficient result returns `insufficient_evidence`, an empty citation list, and skips prompt loading/generation. Invalid questions return the stable `INVALID_REQUEST` error contract.

Validation:
- `dotnet build devops-ai-assistant.sln --no-restore`: passed with 0 warnings and 0 errors.
- `dotnet test devops-ai-assistant.sln --no-build --no-restore`: passed, 192 tests.
- Targeted `dotnet format --verify-no-changes`: passed for all changed C# files.
- `git diff --check`: passed.
- Existing `RagProjectBoundaryTests` passed as part of the full suite.

### Debug Log

- The initial OpenAPI assertion expected `insufficient_evidence` in the generated schema. The endpoint description now documents the stable status values explicitly, and the contract test passes.

## File List

- `_bmad-output/planning-artifacts/project-2/P2-09-chat-query-api.md`
- `src/DevOpsAI.Rag.Application/Chat/AskRunbookQuestion.cs`
- `src/DevOpsAI.Rag.Api/Contracts/ChatCitationResponse.cs`
- `src/DevOpsAI.Rag.Api/Contracts/ChatQueryRequest.cs`
- `src/DevOpsAI.Rag.Api/Contracts/ChatQueryResponse.cs`
- `src/DevOpsAI.Rag.Api/Endpoints/ChatEndpoints.cs`
- `src/DevOpsAI.Rag.Api/DependencyInjection.cs`
- `src/DevOpsAI.Rag.Api/Program.cs`
- `tests/DevOpsAI.Rag.ApplicationTests/Chat/AskRunbookQuestionTests.cs`
- `tests/DevOpsAI.Rag.IntegrationTests/ChatEndpointsTests.cs`

## Change Log

- 2026-12-14: Implemented P2-09 chat query orchestration, HTTP contracts/endpoint, abstention handling, and offline tests.

## Status
review
