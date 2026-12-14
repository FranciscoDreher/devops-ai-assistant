# Project 2 API and Observability Contract

## HTTP outcomes

- `POST /api/chat` returns `200 OK` for both `answered` and `insufficient_evidence`.
- `insufficient_evidence` is a normal use-case outcome, not a technical failure.
- Technical dependency failures return a safe error code and trace ID.
- Every chat response and safe API error includes a `traceId`.

## Safe operational logs

The API records structured completion events without request or document payloads:

- request method, endpoint template, HTTP status code, duration and trace ID
- chat status, citation count, duration and trace ID
- safe error code and trace ID

The service does not log questions, document content, prompts, generated answers, provider responses, credentials or tokens.

## Metrics

The `DevOpsAI.Rag.Api` meter publishes these instruments:

- `rag.api.requests`: request count by method, endpoint, status code and outcome
- `rag.api.request.duration`: request duration in milliseconds
- `rag.chat.outcomes`: chat outcome count by status and citation presence
- `rag.chat.answers_with_citations`: answered responses that contain at least one citation
- `rag.chat.insufficient_evidence`: insufficient-evidence outcomes

Metric tags do not include questions, document IDs, document content or answer text.
