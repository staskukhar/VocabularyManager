# Spec Delta

## Purpose

Enables AI-driven generation of meanings for words that have none and of example sentences for word meanings, storing examples in a dedicated `Example` entity linked to `Meaning`, and exposing enrichment as an opt-in flag on the word-add flow with asynchronous processing via a message queue.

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
The system SHALL accept a `bool enrichWithAi` field on the word-add request (default `false`). When `true` and after the word and its meanings are persisted, the system SHALL enqueue one enrichment message per meaning. When `true` and the request contains no meanings, the system SHALL enqueue one meaning-generation message for the word.

#### Scenario: Enrichment flag absent defaults to false
- **WHEN** a word is added without the `enrichWithAi` field
- **THEN** no enrichment messages are queued and the word is saved normally

#### Scenario: Enrichment flag set to true queues messages
- **WHEN** a word with two meanings is added with `enrichWithAi = true`
- **THEN** two enrichment messages are published to the queue, one per meaning, and the API responds immediately without waiting for generation

#### Scenario: Word without meanings queues meaning generation
- **WHEN** a word with no meanings is added with `enrichWithAi = true`
- **THEN** one meaning-generation message is published for that word and the API responds immediately without waiting for generation

### Requirement: Meaning generation for words without meanings
The system SHALL consume a meaning-generation message and, when the word has no meanings, generate up to a configured maximum number of meanings using the Azure OpenAI model. The maximum SHALL be configurable and SHALL default to 3. Each generated meaning SHALL have a part of speech, a definition, a CEFR level, and one example with `IsAiGenerated = true`.

#### Scenario: Successful generation persists meanings with examples
- **WHEN** a meaning-generation message is consumed for a word that has no meanings
- **THEN** between one and the configured maximum number of meanings are saved for the word, each with one AI-generated example

#### Scenario: Configured maximum is respected
- **WHEN** the maximum is configured as 2 and the model returns more than two meanings
- **THEN** only two meanings are saved

#### Scenario: Word that already has meanings is left unchanged
- **WHEN** a meaning-generation message is consumed for a word that already has at least one meaning
- **THEN** no meanings or examples are added

#### Scenario: Deleted word is discarded
- **WHEN** a meaning-generation message is consumed for a word that no longer exists
- **THEN** the message is discarded without calling the model

#### Scenario: Unusable generation result
- **WHEN** the model call fails or returns no meaning with a definition
- **THEN** nothing is saved for the word and the message is handled as a failed message according to EasyNetQ defaults

### Requirement: Validation of generated meanings
The system SHALL validate model output before saving it: a level outside `A1`–`C2` SHALL be stored as empty, text longer than its column limit SHALL be truncated, and a meaning without a definition or an example SHALL be discarded.

#### Scenario: Invalid level is cleared
- **WHEN** the model returns a meaning with a definition and the level `advanced`
- **THEN** the meaning is saved with an empty level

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
