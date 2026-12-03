# CẬP NHẬT TIẾN ĐỘ - V-EVAL CONTENT SERVICE

## [03/12/2026] - Quy Trình Bản Nháp Chỉnh Sửa SGK Từ Giảng Viên & Phê Duyệt / Lưu Trữ Phiên Bản (`TextbookRevisionDrafts`, `TextbookRevisionsController`)

- **Cơ Sở Dữ Liệu & Domain ([TextbookRevisionDraft.cs](./V-Eval-Content_Service.Domain/Entities/TextbookRevisionDraft.cs), [ContentDbContext.cs](./V-Eval-Content_Service.Infrastructure/Persistence/ContentDbContext.cs), [SQL.sql](../../docs/SQL/SQL.sql))**:
  - Thêm bảng `v_eval_content."TextbookRevisionDrafts"` và 3 chỉ mục lưu vòng đời bản nháp chỉnh sửa SGK (`DRAFT`, `PENDING_REVIEW`, `APPROVED`, `ARCHIVED`, `REJECTED`), ảnh chụp nội dung trước/sau (`Original*`/`Proposed*`), số phiên bản `VersionNumber` và cờ hiệu lực `IsActive`.
- **Application CQRS, Repository & REST API ([TextbookRevisionRepository.cs](./V-Eval-Content_Service.Infrastructure/Persistence/Repositories/TextbookRevisionRepository.cs), [TextbookRevisionsController.cs](./V-Eval-Content_Service.API/Controllers/TextbookRevisionsController.cs), [ApiControllerBase.cs](./V-Eval-Content_Service.API/Controllers/Base/ApiControllerBase.cs))**:
  - Cung cấp 8 endpoints `/api/content/textbook-revisions/*` (`active`, `my-drafts`, `queue`, `history`, `draft`, `submit`, `review`, `rollback`) cùng phân quyền theo `X-User-Role` / JWT claims.
  - Phê duyệt hoặc khôi phục luôn chuyển bản hiệu lực cũ sang `ARCHIVED` (`IsActive = false`) để lưu trữ vĩnh viễn và đồng bộ ngược xuống `Materials` khi có `SkillId`, đồng thời xóa cache `ContentCacheKeys.InvalidateCatalog`.
- **Kiểm Thử**: `dotnet test` ([TextbookRevisionWorkflowTests.cs](./V-Eval-Content_Service.Tests/TextbookRevisions/TextbookRevisionWorkflowTests.cs)) đạt **38/38 Passed**, `V-Eval-Content_Service.API` build **0 Error(s)**.
