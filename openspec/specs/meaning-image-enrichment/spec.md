# Meaning Image Enrichment Specification

## Purpose

Allows each vocabulary meaning to carry an optional AI-generated image that is produced
asynchronously on request and displayed alongside the meaning's text to aid visual memory retention.

## Requirements

### Requirement: Meaning stores an optional image
A `Meaning` SHALL have an optional binary image property (`Image`) that is `null` by default and
set only after AI generation completes.

#### Scenario: New meaning has no image
- **WHEN** a meaning is created without requesting image generation
- **THEN** `Meaning.Image` is `null`

#### Scenario: Image persists after generation
- **WHEN** AI image generation completes for a meaning
- **THEN** `Meaning.Image` is populated with the generated image bytes and persisted to the database

### Requirement: User can request AI image generation at meaning creation
When adding a meaning, an Administrator SHALL be able to opt in to AI image generation via a
checkbox. The checkbox MUST only appear when the meaning does not already have an image.

#### Scenario: Checkbox shown for new meaning
- **WHEN** an Administrator opens a form to add a new meaning (Image is null)
- **THEN** a "Generate image with AI" checkbox is visible and unchecked by default

#### Scenario: Checkbox hidden for meaning with existing image
- **WHEN** an Administrator views a meaning that already has a generated image
- **THEN** the "Generate image with AI" checkbox is NOT shown

#### Scenario: Image generation triggered on save
- **WHEN** an Administrator saves a meaning with the "Generate image with AI" checkbox checked
- **THEN** the system asynchronously generates and stores an image for that meaning

### Requirement: Generated image is displayed in the word detail view
When a meaning has a generated image, the word detail view SHALL display that image as a thumbnail
alongside an AI badge indicator.

#### Scenario: Image and badge shown
- **WHEN** a word detail view loads a meaning that has an image
- **THEN** the image is rendered as a thumbnail and an "AI" badge is displayed beside it

#### Scenario: No image element shown when absent
- **WHEN** a word detail view loads a meaning with no image
- **THEN** no image thumbnail or image-related badge is displayed for that meaning

### Requirement: Generated image is included in Anki export
When a meaning has a generated image, the Anki export SHALL embed that image inline in the
back-of-card HTML field.

#### Scenario: Image embedded in export
- **WHEN** an Anki export is generated for a vocabulary containing a meaning with an image
- **THEN** the back-of-card HTML for that meaning contains an inline `<img>` element with the
  image data encoded as a base64 data URI

#### Scenario: Export unaffected when image absent
- **WHEN** an Anki export is generated for a meaning with no image
- **THEN** the back-of-card HTML for that meaning contains no `<img>` element
