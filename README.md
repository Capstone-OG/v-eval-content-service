# V-Eval-Content_Service

> Authoritative **Curriculum Knowledge Graph (DAG), Question Bank, Exam Repository, and Study Material** microservice for **V-Eval**.

- **Repository**: `https://github.com/Capstone-OG/v-eval-content-service.git`
- **Default Branch**: `main`

---

## Business Domain

`V-Eval-Content_Service` owns the entire pedagogical taxonomy and assessment inventory powering V-Eval:

- **National High School Curriculum DAG**:
  - Models the Vietnamese high school textbook hierarchy (`Subject → Grade 10/11/12 → Chapter → Lesson → Leaf Skill`) comprising **`962` standardized textbook leaf skills** across 8 subjects (*Mathematics, Physics, Chemistry, Biology, Literature, English, History, Geography*) plus V-ACT quantitative logic topics.
  - Encodes directed prerequisite relationships (`skill_prerequisites`) so `V-Eval-Practice_Service` can enforce prerequisite unlocking and build valid DAG study paths.
- **Calibrated Question Bank & IRT Metadata**:
  - Stores standalone questions and multi-question reading/science **Passages** with LaTeX content, options, answer keys, explanations, Bloom taxonomy levels, and **IRT 2PL psychometric parameters** (`difficulty_b`, `item_discrimination_a`, `discrimination_reason`).
- **Diagnostic & V-ACT Mock Exam Management**:
  - Manages 30-question diagnostic blueprints and 120-question V-ACT mock exams with draft/review/published lifecycle states.
  - Supports automated structured exam import from `V-Eval-Ai_Engine` with transactional integrity across exams, passages, questions, and media assets.
- **Structured Study Materials**:
  - Links each leaf skill to curated theory notes, worked examples, and common-trap callouts used by the P-L-A-R *Learn* phase and Foundation Knowledge Reader.

---

## Architecture & Technical Design

Implemented with **Clean Architecture** and **CQRS (`MediatR`)** backed by an isolated PostgreSQL database (`DB2: Content`) and **Supabase Object Storage**:

```text
V-Eval-Content_Service/
├── V-Eval-Content_Service.Domain/          # Skills, SkillPrerequisites, Exams, Passages, Questions, LearningMaterials
├── V-Eval-Content_Service.Application/     # CQRS handlers, DAG tree builders, import pipelines, validators
├── V-Eval-Content_Service.Infrastructure/  # EF Core 9 (Npgsql), repositories, Supabase Object Storage adapter
├── V-Eval-Content_Service.API/             # REST endpoints, gRPC server (content.proto), Program.cs
├── Dockerfile
└── V-Eval-Content_Service.sln
```

### Key Technical Patterns

- **gRPC Server-to-Server Contract (`grpc/content.proto`)**:
  - Exposes binary HTTP/2 RPCs for full skill-tree/DAG retrieval, prerequisite edge resolution, adaptive question sampling (by `skill_id` and difficulty/Bloom target), and exam answer-key verification for `V-Eval-Practice_Service`.
- **Canonical Skill Integrity**:
  - Enforces strict hierarchical leaf skills (`parent_id IS NOT NULL`) mapped to textbook chapters and lessons, ensuring question tagging, DAG rendering, and adaptive sampling stay aligned without orphan skills.
- **Media & LaTeX Pipeline**:
  - Persists diagrams, charts, and cropped figures in Supabase Object Storage and embeds stable asset references alongside KaTeX-compatible LaTeX expressions.

---

## Tech Stack

- **Framework**: .NET 9, ASP.NET Core Web API, Clean Architecture
- **Application Layer**: MediatR (CQRS), FluentValidation
- **Persistence & Storage**: Entity Framework Core 9, `Npgsql`, Supabase PostgreSQL, Supabase Object Storage
- **Inter-Service**: gRPC HTTP/2 (`Grpc.AspNetCore`)
