# GalileoIQ Interview Manual Outline

Use this as the backbone for the final study manual once the product is built.

## 1. Elevator Pitch

- what GalileoIQ is
- who uses it
- why companies would buy it
- how it differs from ArnoDesk

## 2. Business Problem

- document knowledge is fragmented
- keyword search is weak
- important deadlines and clauses are missed
- teams need explainable AI, not black-box answers

## 3. System Design

Topics to explain:

- client-server architecture
- Angular frontend structure
- ASP.NET Core layered backend
- PostgreSQL + pgvector
- ingestion and AI processing flow

## 4. Backend Architecture

- Domain layer responsibilities
- Application layer responsibilities
- Infrastructure layer responsibilities
- API layer responsibilities
- why interfaces and DTOs were used

## 5. Database Design

- main tables
- relationships
- why relational modeling fits the product
- why vectors live beside relational data

## 6. AI Pipeline

- upload to text normalization
- chunking strategy
- embeddings generation
- retrieval strategy
- answer generation with citations
- extraction flow

## 7. Security Model

- authentication
- authorization
- workspace scoping
- audit events
- safe document access

## 8. Frontend Design

- why Angular
- layout decisions
- search workspace UX
- dashboard information density
- responsive design choices

## 9. Performance and Scalability

- async processing
- pagination
- caching
- indexing
- future background workers

## 10. Testing Strategy

- backend integration tests
- service tests
- frontend component tests
- critical workflow smoke tests

## 11. Tradeoffs

Examples:

- why PostgreSQL over MongoDB
- why citations are required
- why async ingestion is better than blocking upload flow
- why a layered architecture is worth the extra structure

## 12. Future Extensions

- multilingual search
- document relationship graph
- approval hooks into ArnoDesk
- email notification digests
- advanced risk scoring

## 13. Common Interview Questions

- Why did you choose this product idea?
- How does semantic search work here?
- How do you keep AI answers trustworthy?
- Why use .NET and Angular together?
- How would you scale this to millions of documents?
- What would you change for a production deployment?
