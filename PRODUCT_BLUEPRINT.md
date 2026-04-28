# GalileoIQ Product Blueprint

## 1. Product Summary

GalileoIQ is an AI-powered document intelligence platform for organizations that need to search, understand, compare, and monitor important documents such as:

- contracts
- invoices
- procurement agreements
- policies
- SOPs
- compliance documents
- vendor paperwork

It combines structured metadata, semantic search, grounded AI answers, and operational dashboards in one product.

## 2. What Makes It Different From Existing Portfolio Projects

Not another:

- workflow approval system
- CRUD admin dashboard
- ecommerce app
- recommendation engine clone

Instead, GalileoIQ demonstrates:

- document ingestion pipelines
- vector search
- retrieval-augmented generation
- explainable AI with citations
- version diffing
- risk flagging
- business-facing analytics

## 3. User Roles

### Admin

- manage users and workspaces
- configure extraction templates
- view system-wide audit events

### Operations Manager

- review uploaded documents
- monitor expiring agreements and risks
- assign owners and tags

### Analyst

- upload documents
- run search and extraction
- review AI summaries

### Executive Viewer

- read summaries
- review top risks and deadlines
- ask grounded questions

## 4. Core Modules

### A. Document Workspace

Purpose:

- central place for uploaded files and metadata

Features:

- upload PDF/DOCX/TXT
- assign title, category, owner, vendor, effective date, expiration date
- tag documents
- view processing status

### B. Semantic Search

Purpose:

- search by meaning, not only exact keywords

Features:

- natural language search
- metadata filters
- category, owner, tag, status filters
- relevance ranking
- highlighted snippets

### C. AI Copilot

Purpose:

- ask questions against selected documents or full workspace

Features:

- grounded answers only
- inline citation references
- answer panel plus source panel
- follow-up question flow

### D. Structured Extraction

Purpose:

- pull business-critical fields from documents

Examples:

- contract start date
- expiration date
- renewal notice window
- payment terms
- parties
- currency and amount
- governing law
- risk clauses

### E. Version Compare

Purpose:

- compare document revisions

Features:

- old vs new version
- changed clause list
- highlighted additions and removals
- "high-impact changes" summary

### F. Risk Dashboard

Purpose:

- turn document intelligence into business action

Widgets:

- expiring contracts in 30/60/90 days
- high-risk documents
- missing key fields
- processing backlog
- most queried documents

### G. Audit & Security

Purpose:

- make the platform trustworthy

Features:

- role-based permissions
- upload/search/ask/extract audit events
- document access logs
- workspace-level visibility controls

## 5. Product Pages

### 1. Login

- premium branded entry
- seeded demo access for portfolio walkthrough

### 2. Dashboard

- KPI cards
- risk and deadline charts
- recent activity
- AI processing queue

### 3. Document Library

- searchable table/grid
- filters
- quick metadata view
- upload entry point

### 4. Document Detail

- file preview
- metadata
- extracted fields
- AI summary
- related questions
- activity timeline

### 5. AI Search Workspace

- query input
- ranked results
- snippet citations
- filter rail

### 6. Compare View

- version A vs version B
- clause change map
- impact summary

### 7. Admin Console

- users
- roles
- templates
- audit trail

## 6. Architecture

### Frontend

- Angular 19
- Tailwind CSS
- component-based feature modules
- service layer for API integration
- route guards for role protection
- charts for dashboard metrics

### Backend

- ASP.NET Core 8 Web API
- layered architecture:
  - Domain
  - Application
  - Infrastructure
  - Api

### Data Layer

- PostgreSQL for relational data
- pgvector for embeddings
- EF Core for ORM and migrations

### AI Pipeline

- upload document
- normalize text
- chunk content
- generate embeddings
- store chunks + vectors
- run extraction prompts
- save extracted fields and AI summary

### Search Pipeline

- user query
- embed query
- vector similarity search
- filter by workspace metadata
- send top chunks to answer generation
- return answer with citations

## 7. Data Model

### Users

- Id
- FullName
- Email
- PasswordHash
- Role
- CreatedAtUtc

### Workspaces

- Id
- Name
- Description
- CreatedByUserId
- CreatedAtUtc

### Documents

- Id
- WorkspaceId
- Title
- Category
- OwnerUserId
- VendorName
- Status
- EffectiveDate
- ExpirationDate
- UploadedAtUtc
- FilePath
- MimeType
- FileHash

### DocumentVersions

- Id
- DocumentId
- VersionNumber
- UploadedAtUtc
- UploadedByUserId
- SourceText
- Summary

### DocumentChunks

- Id
- DocumentVersionId
- ChunkIndex
- Content
- Embedding

### ExtractedFields

- Id
- DocumentVersionId
- FieldName
- FieldValue
- ConfidenceScore
- SourceChunkId

### Questions

- Id
- WorkspaceId
- AskedByUserId
- QuestionText
- AnswerText
- AskedAtUtc

### Citations

- Id
- QuestionId
- DocumentChunkId
- Snippet

### RiskFlags

- Id
- DocumentVersionId
- Severity
- Type
- Message
- CreatedAtUtc

### AuditEvents

- Id
- UserId
- Action
- EntityType
- EntityId
- MetadataJson
- CreatedAtUtc

## 8. AI Features To Include

### Must-Have

- summary generation
- semantic search
- grounded Q&A with citations
- field extraction

### Strong Optional

- risk flagging
- renewal deadline detection
- compare-summary generation

### Later, If Needed

- multilingual summaries
- automatic taxonomy suggestion
- relationship graph between documents

## 9. Non-Functional Priorities

### Security

- JWT auth
- RBAC
- document access checks
- audit logs

### Explainability

- every answer must show source citations
- extracted fields should keep source references

### Performance

- async ingestion
- paginated lists
- vector search with metadata filters
- caching for dashboard aggregates

### Maintainability

- clean module boundaries
- DTOs and service interfaces
- feature-oriented frontend folders

## 10. Seeded Demo Story

The demo environment should include:

- several vendor contracts
- one procurement framework
- one invoice pack
- one internal policy document
- one updated contract version for compare view

This gives a believable walkthrough:

- upload
- search
- ask
- compare
- detect risk
- review dashboard

## 11. Interview Value

GalileoIQ gives strong talking points for:

- why PostgreSQL + pgvector
- why layered architecture in .NET
- chunking strategy
- citation-based answer generation
- security and explainability tradeoffs
- async document processing
- enterprise UI design decisions

## 12. Recommended Build Order

### Phase 1

- auth
- document upload metadata
- dashboard shell
- document library UI

### Phase 2

- chunking and embeddings storage
- semantic search
- AI summary generation

### Phase 3

- Q&A with citations
- extracted fields panel
- compare view

### Phase 4

- risk dashboard
- admin console
- audit trail polish
