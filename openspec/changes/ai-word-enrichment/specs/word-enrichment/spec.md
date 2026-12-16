# Spec Delta

## Purpose

Enables AI-driven generation of example sentences for word meanings, storing them in a dedicated `Example` entity linked to `Meaning`, and exposing enrichment as an opt-in flag on the word-add flow with asynchronous processing via a message queue.

## ADDED Requirements

### Requirement: Example entity per meaning
The system SHALL persist example sentences as `Example` records linked to a `Meaning` via a non-nullable FK. Each record SHALL store a `Sentence` (non-empty string) and a boolean `IsAiGenerated` flag.

#### Scenario: Example linked to meaning
- **WHEN** an example is created for a meaning
- **THEN** the example is retrievable via `GET /api/examples?meaningId={id}` and the response includes `id`, `sentence`, `isAiGenerated`, and `meaningId`

#### Scenario: Example cannot exist without a meaning
- **WHEN** the parent meaning is deleted
- **THEN** all associated examples are also deleted (cascade)

### Requirement: Opt-in enrichment on word add
The system SHALL accept a `bool enrichWithAi` field on the word-add request (default `false`). When `true` and after the word and its meanings are persisted, the system SHALL enqueue one enrichment message per meaning.

#### Scenario: Enrichment flag absent defaults to false
- **WHEN** a word is added without the `enrichWithAi` field
- **THEN** no enrichment messages are queued and the word is saved normally

#### Scenario: Enrichment flag set to true queues messages
- **WHEN** a word with two meanings is added with `enrichWithAi = true`
- **THEN** two enrichment messages are published to the queue, one per meaning, and the API responds immediately without waiting for generation

### Requirement: Asynchronous example generation
The system SHALL consume enrichment messages from a RabbitMQ queue and generate one example sentence per message by calling an Azure OpenAI model via Semantic Kernel. On successful generation, the system SHALL persist the result as an `Example` with `IsAiGenerated = true`.

#### Scenario: Successful generation persists example
- **WHEN** an enrichment message for a meaning is consumed
- **THEN** an `Example` record is created for that meaning with `IsAiGenerated = true` and a non-empty `Sentence`

#### Scenario: Failed generation does not create a partial record
- **WHEN** the Azure OpenAI call fails during enrichment
- **THEN** no `Example` record is persisted for that meaning and the message is requeued or dead-lettered according to EasyNetQ defaults

### Requirement: Example deletion by administrator
An authenticated user with the `Administrator` role SHALL be able to delete an example by its ID via `DELETE /api/examples/{id}`.

#### Scenario: Successful deletion
- **WHEN** an administrator sends `DELETE /api/examples/{id}` for an existing example
- **THEN** the example is removed and the response is `200 OK`

#### Scenario: Deletion by non-administrator is rejected
- **WHEN** a user without the `Administrator` role sends `DELETE /api/examples/{id}`
- **THEN** the response is `403 Forbidden`

#### Scenario: Deletion of non-existent example
- **WHEN** an administrator sends `DELETE /api/examples/{id}` for an ID that does not exist
- **THEN** the response is `404 Not Found`

### Requirement: AI provenance visible in BlazorApp
The BlazorApp SHALL display examples beneath their parent meaning and SHALL visually distinguish AI-generated examples (via an "AI" badge) from manually created ones.

#### Scenario: AI-generated example shows badge
- **WHEN** a meaning is displayed and it has an example with `isAiGenerated = true`
- **THEN** the example sentence is shown with an "AI" badge

#### Scenario: Meaning with no examples renders without example section
- **WHEN** a meaning has no associated examples
- **THEN** no example section or empty placeholder is rendered for that meaning
