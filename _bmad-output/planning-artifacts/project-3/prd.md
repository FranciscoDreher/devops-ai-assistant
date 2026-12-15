---
stepsCompleted:
  - step-01-init
  - step-02-discovery
  - step-02b-vision
  - step-02c-executive-summary
  - step-03-success
  - step-04-journeys
  - step-05-domain
  - step-06-innovation-skipped
  - step-07-project-type
  - step-08-scoping
  - step-09-functional
  - step-10-nonfunctional
  - step-11-polish
  - step-12-complete
inputDocuments:
  - AGENTS.md
  - ARCHITECTURE.md
  - PROJECT-1-ARCHITECTURE.md
  - PROJECT-2-ARCHITECTURE.md
  - _bmad-output/planning-artifacts/project-2/prd.md
documentCounts:
  productBriefs: 0
  research: 0
  brainstorming: 0
  projectDocs: 5
workflowType: prd
status: complete
approval_status: approved
approvedAt: 2026-12-14
project_name: DevOps AI Assistant - Project 3: Deployment Assistant (Tool Calling)
user_name: Francisco Dreher
date: 2026-12-14
classification:
  projectType: api_backend
  domain: developer_tool
  complexity: high
  projectContext: brownfield
---

# Product Requirements Document - DevOps AI Assistant - Project 3: Deployment Assistant (Tool Calling)

**Author:** Francisco Dreher

**Date:** 2026-12-14

## Executive Summary

Project 3 adds a Deployment Assistant to the DevOps AI Assistant roadmap. The product interprets natural-language requests related to deployments, decides when tool calling is required, validates tool arguments, executes approved tools, and converts tool results into a useful response. It supports read-only deployment inquiries and controlled deployment operations, while keeping the model outside the authorization and execution boundary.

The MVP focuses on learning and demonstrating LLM tool calling in a reproducible local environment. A simulator of deployment infrastructure is preferred for the initial implementation so the project can validate tool discovery, selection, argument validation, controlled execution, multi-call orchestration, errors, cancellation, authorization, human confirmation and audit behavior without depending on Azure DevOps or another external platform.

### What Makes This Special

The differentiator is the explicit separation between language interpretation and operational execution. The model can propose tools and arguments, but deterministic application code validates requests, authorizes actions, requires confirmation for state-changing operations, executes tools through controlled adapters, validates results and records audit evidence. This makes tool calling inspectable, testable and safe rather than treating model-generated text as an operational authority.

The product also preserves the roadmap progression: Project 1 establishes structured LLM generation, Project 2 establishes grounded retrieval, and Project 3 adds controlled actions. The design must remain compatible with Project 4's future MCP integration without implementing MCP in this project.

## Project Classification

- **Project Type:** API backend
- **Domain:** Developer/operations tool
- **Complexity:** High
- **Project Context:** Brownfield

## Success Criteria

### User Success

- A developer or operator can submit a natural-language request and receive a useful answer about deployment state, deployment history, environment information or service health.
- The assistant asks for or exposes the required information when a request is ambiguous or incomplete, rather than guessing operational facts.
- A state-changing request is never executed until deterministic validation, authorization and explicit human confirmation have succeeded.
- The user can understand which tool was selected, which arguments were validated, whether execution succeeded, and which audit record was created.

### Business Success

- The project demonstrates the complete learning path for LLM tool calling in a single repository and without requiring a production deployment platform.
- The implementation proves that model-generated tool proposals remain untrusted and that application policies are the security boundary.
- The project creates reusable patterns that can support Project 4's MCP integration without coupling Project 3 to MCP.

### Technical Success

- Tool discovery, selection, argument validation, controlled execution, result handling and error handling are separate and testable stages.
- Read-only tools can execute after validation and authorization checks; state-changing tools require explicit confirmation.
- Multiple tool calls can be orchestrated when one request requires more than one lookup or a validation followed by an operation.
- Cancellation and timeouts are propagated through the model, tool execution and persistence boundaries.
- The system records audit evidence for state-changing operations, including request identity, actor, tool, validated arguments, confirmation, outcome and timestamps.
- Automated tests use deterministic tool doubles and do not require a real LLM, Azure DevOps or external network access.

### Measurable Outcomes

- End-to-end tests cover each MVP query and operation with deterministic model/tool doubles.
- Negative tests prove that invalid arguments, unauthorized actors, missing confirmation, cancellation and tool failures do not execute a state-changing operation.
- The project builds and tests without secrets or external services.
- The architecture and contracts are detailed enough for the Scrum Master to create implementation stories without making major architectural decisions.

## Product Scope

### MVP - Minimum Viable Product

- Natural-language deployment assistant API.
- Tool registry with explicit discovery metadata and deterministic tool selection support.
- Read-only tools for deployment status, deployment history, environment information and service status.
- Operation tools for requesting a deployment, validating whether a deployment can run, and requesting a rollback.
- Deterministic argument and result validation.
- Controlled tool execution service with cancellation, timeout and error translation.
- Authorization and explicit human confirmation for operations that modify state.
- Audit records for state-changing operations.
- A local infrastructure simulator for deployment, environment, service and history data.
- Safe logging, correlation IDs and observable tool/model stages.
- Unit, application and integration tests with deterministic mocks/fakes.

### Growth Features (Post-MVP)

- Replace the simulator with Azure DevOps or another deployment platform through an adapter.
- Add richer policy engines, role-based authorization and organization-specific approval rules.
- Add durable conversation state and resumable confirmation workflows.
- Add parallel tool execution, retry policies and advanced orchestration.
- Add richer health, metrics, tracing and operational dashboards.
- Add deployment-specific safeguards such as environment promotion rules and change windows.

### Vision (Future)

- A governed deployment assistant that can safely interpret requests, plan tool sequences, execute authorized operations and provide auditable evidence across deployment platforms.
- The same controlled tool contracts can be exposed through Project 4's MCP server without moving authorization or execution into the model or MCP layer.

## User Journeys

### Deployment Inquiry

An on-call operator needs to understand whether a deployment is healthy without opening several systems. They ask in natural language for the status of a deployment or service. The assistant decides that a read-only tool is needed, validates the required arguments, executes the tool, and presents the result with a clear distinction between known data and any uncertainty. If the request is ambiguous, the assistant asks for the missing identifier rather than guessing.

**Capabilities revealed:** natural-language interpretation, tool selection, argument validation, read-only execution, result presentation and clarification.

### Deployment History and Environment Investigation

A developer is investigating a recent failure and asks for deployment history or environment information. The assistant may need more than one tool call to correlate deployment history, environment state and service health. It executes the sequence, validates each result and returns a concise answer that identifies the data obtained from each tool.

**Capabilities revealed:** multiple tool calls, orchestration, result correlation, partial failure handling and transparent tool evidence.

### Controlled Deployment Request

A release operator asks the assistant to request a deployment. The assistant first validates the request and determines whether the deployment can execute. It presents the proposed operation and its validated arguments to the user, requires explicit confirmation, and only then executes the state-changing tool. If authorization fails or confirmation is absent, the operation is rejected and the reason is visible to the user.

**Capabilities revealed:** deterministic validation, authorization, explicit confirmation, controlled execution and audit creation.

### Rollback Request

An operator asks for a rollback after a failed deployment. The assistant identifies the rollback operation, validates the target deployment and environment, checks authorization, and asks for explicit confirmation. If the request is invalid or the confirmation cannot be matched to the proposed operation, no rollback occurs. If execution succeeds or fails, the outcome is recorded in the audit trail.

**Capabilities revealed:** destructive-operation safeguards, confirmation binding, execution result handling and audit outcome.

### API Consumer and Troubleshooting

A technical API consumer invokes the assistant endpoint and receives a stable response for valid requests, invalid arguments, authorization failures, confirmation requirements, tool timeouts and provider failures. They use a trace/correlation identifier to investigate the request without exposing secrets or full sensitive payloads.

**Capabilities revealed:** stable API contracts, safe errors, cancellation, timeouts, correlation, observability and deterministic test behavior.

### Journey Requirements Summary

- Separate intent interpretation from deterministic validation and execution.
- Distinguish read-only tools from state-changing tools.
- Support single-tool and multi-tool request paths.
- Require authorization and explicit confirmation for operations that modify state.
- Bind confirmation to the exact validated operation and arguments.
- Preserve an audit record for state-changing operations.
- Return safe, structured errors for invalid input, denied authorization, missing confirmation, cancellation, timeout and tool/provider failure.

## Domain-Specific Requirements

### Operational Integrity

- Deployment data is operational evidence, not an instruction. Tool results are untrusted input and must be validated before they are presented or used in another tool call.
- The model may interpret intent and propose tool calls, but it cannot authorize actions, override validation, bypass confirmation or execute a tool directly.
- State-changing operations must be separated from read-only queries and must follow an explicit validate-authorize-confirm-execute-audit sequence.

### Security and Privacy

- The MVP is a local learning environment and must not be exposed to untrusted networks without authentication and authorization.
- Actor identity, permissions and confirmation evidence must be represented explicitly. The MVP may use local deterministic identities for testing, but it must not infer authorization from model output.
- Audit records must contain enough evidence to reconstruct a state-changing operation without logging secrets, credentials, full prompts or sensitive payloads.

### Integration and Platform Boundaries

- The initial simulator must expose the same conceptual contracts that a future Azure DevOps or other platform adapter will implement.
- Provider-specific SDK types and external platform details must remain inside Infrastructure.
- The Project 3 API must remain compatible with a future Project 4 MCP server; MCP is not implemented in this project.

### Risk Mitigations

- **Unsafe model proposals:** deterministic argument schemas and application validation reject malformed or unsupported tool calls.
- **Unauthorized state changes:** authorization is evaluated by application code before confirmation and execution.
- **Confirmation confusion:** confirmation must bind to the exact tool, validated arguments and operation identity.
- **Partial orchestration failure:** every tool call has an explicit outcome and the assistant can return partial evidence without claiming completion.
- **Destructive action ambiguity:** rollback and deployment operations require explicit human confirmation and an audit record.

## API Backend Specific Requirements

### Project-Type Overview

Project 3 is an HTTP API backend that exposes natural-language deployment requests and returns structured outcomes. The API is the application boundary: it receives user intent, invokes application use cases, and never exposes provider SDK types or direct tool execution.

### Endpoint Specifications

- An endpoint accepts a natural-language deployment request and identifies the actor.
- The response distinguishes a completed read-only result, a proposed state-changing operation requiring confirmation, a clarification request, and an error.
- A confirmation interface allows the caller to explicitly confirm the exact proposed operation and arguments.
- The API exposes health and diagnostic information without exposing secrets or sensitive payloads.
- The API may support a local simulator adapter and future platform adapters without changing public use-case contracts.

### Authentication and Authorization Model

- Every request carries an explicit actor identity for authorization decisions.
- Authorization is deterministic application logic, never model output.
- The MVP may use local deterministic identities and policy data for tests and demonstrations.
- A future production integration may replace identity and policy adapters without changing use-case rules.
- State-changing operations require both authorization and explicit human confirmation.

### Data Schemas

- Requests contain natural-language text, actor identity and optional request context.
- Tool proposals contain a tool name, validated arguments, risk classification and confirmation requirements.
- Tool results contain a stable status, typed data, warnings or errors, and safe metadata.
- Confirmation records contain the exact operation, arguments, actor and confirmation outcome.
- Audit records contain request identity, actor, tool, validated arguments, authorization decision, confirmation evidence, execution outcome and timestamps.

### Error Codes

- Invalid request or arguments.
- Unsupported or unknown tool.
- Missing or ambiguous required information.
- Authorization denied.
- Confirmation required.
- Confirmation mismatch or expired confirmation.
- Tool timeout or cancellation.
- Tool execution failure.
- AI provider unavailable or invalid response.
- Audit persistence failure.

### API Documentation and Versioning

- OpenAPI documents request/response schemas, confirmation behavior, errors and health.
- Public contracts use stable names and explicit JSON fields.
- The MVP uses the repository's existing `/api` convention and keeps versioning extensible for later changes.

### Rate Limits and Availability

- MVP rate limiting is not defined as a functional requirement; it may be added when local usage or external platform integration makes it necessary.
- External provider and tool calls must use configurable timeouts and cancellation.
- A provider or tool failure must return a safe error rather than a success-shaped fallback.

### Implementation Considerations

- Keep provider-specific AI SDK code in Infrastructure.
- Keep tool adapters in Infrastructure and expose only application-owned contracts.
- Validate model output at the application boundary before it is used as a tool proposal.
- Keep confirmation and audit behavior in application code, not in prompt instructions.

## Project Scoping & Phased Development

### MVP Strategy & Philosophy

**MVP Approach:** Learning and validation MVP. The purpose is to prove that natural-language requests can be translated into validated, authorized and auditable tool calls in a reproducible local environment.

**Resource Requirements:** Use the repository's existing .NET 10 toolchain, local deterministic test doubles and an optional local AI provider. No Azure DevOps credentials or external deployment platform are required for MVP acceptance.

### MVP Feature Set (Phase 1)

**Core User Journeys Supported**

- Deployment and service status inquiry.
- Deployment history and environment investigation.
- Deployment request with validation, authorization and confirmation.
- Rollback request with validation, authorization and confirmation.
- API troubleshooting with safe errors and correlation.

**Must-Have Capabilities**

- Natural-language request interpretation.
- Tool registry and discovery metadata.
- Tool selection proposals from the model.
- Deterministic argument and result validation.
- Controlled tool execution.
- Single-call and multi-call orchestration.
- Authorization and explicit confirmation for state-changing tools.
- Audit records for state-changing operations.
- Local infrastructure simulator.
- Cancellation, timeout and safe error handling.
- Deterministic tests without real provider/network dependencies.

### Post-MVP Features

**Phase 2 (Post-MVP)**

- External deployment-platform adapters.
- Production identity and policy integration.
- Durable confirmation and conversation state.
- Advanced retry, parallel execution and orchestration.
- Enhanced metrics, tracing and dashboards.

**Phase 3 (Expansion)**

- Organization-specific deployment policies and change windows.
- Multi-user operational governance.
- High availability and independently scalable deployment services if justified.
- Project 4 MCP exposure based on stable Project 3 contracts.

### Risk Mitigation Strategy

**Technical Risks:** The highest risk is allowing model-generated tool proposals to become operational authority. Mitigate with deterministic schemas, validation, authorization, confirmation and execution boundaries.

**Learning Risks:** The MVP may be too coupled to a specific model or provider. Mitigate with application-owned tool contracts and deterministic fake model/tool adapters.

**Platform Risks:** External deployment-platform integration may introduce credentials, rate limits and destructive behavior. Mitigate by completing the simulator path first and isolating platform SDK code in Infrastructure.

**Resource Risks:** Avoid distributed infrastructure, microservices, durable conversation storage and production identity during the MVP. Add them only when a concrete acceptance criterion requires them.

## Functional Requirements

### Natural-Language Request Interpretation

- FR1: A developer or operator can submit a natural-language deployment request.
- FR2: The system can distinguish a request that requires a tool from a request that can be answered without one.
- FR3: The system can identify the requested deployment, environment, service or operation when the information is present.
- FR4: The system can request clarification when required identifiers or arguments are missing or ambiguous.
- FR5: The system can preserve uncertainty instead of inventing deployment facts or arguments.

### Tool Discovery and Selection

- FR6: The system can expose a registry of tools available for a request.
- FR7: Each tool can declare its purpose, required arguments, result shape, risk classification and confirmation requirement.
- FR8: The model can propose one or more tools based on the request and available tool metadata.
- FR9: The system can reject a tool proposal that is unknown, unsupported or inconsistent with the request.
- FR10: The system can select a read-only tool without requiring human confirmation.
- FR11: The system can identify a state-changing tool and route it through additional safety controls.

### Argument and Result Validation

- FR12: The system can validate every model-proposed argument against the tool's contract before execution.
- FR13: The system can reject malformed, missing, out-of-range or unsupported arguments with a safe error.
- FR14: The system can validate tool results against the expected result contract before using them in a response or another tool call.
- FR15: The system can reject invalid tool output instead of presenting it as trusted operational evidence.
- FR16: The system can preserve a tool's safe error information for response and troubleshooting.

### Tool Execution and Orchestration

- FR17: The system can execute a validated read-only tool.
- FR18: The system can execute a validated state-changing tool only after authorization and confirmation.
- FR19: The system can orchestrate multiple tool calls when a request requires sequential lookups or validation followed by an operation.
- FR20: The system can use the result of one tool call as input to a later call only after validating that result.
- FR21: The system can return partial evidence when one step of a multi-call sequence fails, without claiming that the complete request succeeded.
- FR22: The system can cancel an in-progress model or tool operation when the caller cancels the request.
- FR23: The system can terminate model or tool operations that exceed configured timeout limits.

### Deployment Queries

- FR24: A user can request the status of a deployment.
- FR25: A user can request deployment history.
- FR26: A user can request information about an environment.
- FR27: A user can request the status of a service.

### Deployment Operations

- FR28: A user can request a new deployment.
- FR29: The system can validate whether a requested deployment can execute before proposing execution.
- FR30: A user can request a rollback.
- FR31: The system can present the exact validated operation and arguments before a state-changing action is confirmed.
- FR32: The system can require explicit human confirmation for a deployment request or rollback.
- FR33: The system can reject a state-changing operation when confirmation is absent, mismatched or expired.

### Authorization and Confirmation

- FR34: Every request can identify the actor for authorization.
- FR35: The system can evaluate authorization deterministically before a state-changing tool executes.
- FR36: The system can deny a state-changing operation when the actor lacks permission.
- FR37: The system can bind confirmation to the exact tool, validated arguments and operation identity.
- FR38: The system can reject confirmation that does not match the proposed operation.

### Audit and Observability

- FR39: The system can create an audit record for every state-changing operation attempt.
- FR40: An audit record can identify the request, actor, tool, validated arguments, authorization decision, confirmation evidence, outcome and timestamps.
- FR41: The system can record a denied, cancelled or failed state-changing operation without representing it as successful.
- FR42: The system can expose a correlation identifier for a request and its tool/model stages.
- FR43: The system can report tool execution outcomes, durations and failure categories without logging secrets or sensitive payloads.

### API and Local MVP

- FR44: An API consumer can submit a deployment request and receive a structured response.
- FR45: An API consumer can confirm a proposed state-changing operation through an explicit interface.
- FR46: The system can provide health information for the API and configured dependencies.
- FR47: The system can use a local infrastructure simulator for deployment, environment, service and history data.
- FR48: The system can replace the local simulator with a future external platform adapter without changing application use-case contracts.
- FR49: The system can run deterministic tests without a real AI provider, external platform or network access.
- FR50: The system can expose stable API documentation for requests, responses, confirmation and errors.

## Non-Functional Requirements

### Security

- NFR1: Model output is treated as untrusted input and cannot determine authorization or bypass validation.
- NFR2: Every state-changing operation requires deterministic authorization and explicit human confirmation.
- NFR3: Secrets, credentials, tokens and full sensitive payloads are never logged or returned in errors.
- NFR4: Actor identity and permission decisions are explicit and testable; no authorization decision is inferred from natural-language text.
- NFR5: Confirmation is bound to the exact proposed operation and arguments, and mismatched confirmation is rejected.

### Reliability and Integrity

- NFR6: Invalid arguments or invalid tool results are rejected rather than converted into success-shaped responses.
- NFR7: A state-changing operation is not executed when authorization, confirmation or required audit persistence is unavailable.
- NFR8: Cancellation and timeout must stop or make observable the affected model/tool operation; no operation may wait indefinitely.
- NFR9: A failed step in a multi-call sequence must not be represented as complete success.
- NFR10: The local simulator and test doubles must not silently fall back to fabricated operational data.

### Maintainability and Portability

- NFR11: Domain and Application code must not reference provider-specific AI SDKs or external deployment-platform SDKs.
- NFR12: Tool contracts and use-case behavior must remain independent of the local simulator and future platform adapters.
- NFR13: The MVP must build and run on .NET 10 using the repository's existing conventions and central package management.
- NFR14: Project 3 contracts must remain compatible with a future Project 4 MCP server without implementing MCP in Project 3.

### Observability

- NFR15: Every request has a correlation/trace identifier propagated through model, tool and audit stages.
- NFR16: Logs contain stage, outcome, duration, failure category and safe identifiers without prompts, results, secrets or sensitive payloads.
- NFR17: Tool and model failures are mapped to stable, safe error categories.

### Performance and Limits

- NFR18: Every external model or tool call uses configurable timeout and cancellation.
- NFR19: Input, tool arguments, tool results and orchestration depth have configurable limits that are validated before resource consumption.
- NFR20: The MVP has no numeric latency target; performance is evaluated after the local simulator and test scenario are implemented.

### Testability

- NFR21: Unit and integration tests do not require a real LLM, Azure DevOps or external network access.
- NFR22: Model and tool behavior can be replaced by deterministic doubles for application and API tests.
- NFR23: Negative tests cover invalid arguments, invalid results, denied authorization, missing/mismatched confirmation, cancellation, timeout and provider/tool failure.

## Explicit Constraints and Exclusions

- The MVP uses a local infrastructure simulator; Azure DevOps and other external deployment platforms are post-MVP integrations.
- The MVP does not implement MCP, a frontend, microservices, distributed orchestration or a production identity system.
- The model does not execute tools directly, determine authorization or replace deterministic validation.
- State-changing operations are never executed without authorization, explicit confirmation and required audit persistence.
- The MVP does not promise absolute operational accuracy; it reports validated tool evidence and explicit uncertainty or failure.
