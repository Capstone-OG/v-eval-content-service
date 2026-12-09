# CẬP NHẬT TIẾN ĐỘ (UPDATE) - V-EVAL CONTENT SERVICE

## [09/12/2026] - Lưu Trữ & Đồng Bộ Hệ Số Phân Biệt IRT (`item_discrimination_a`) Xuyên Suốt REST, CQRS & gRPC

- **Schema & Domain Constant ([`ItemDiscrimination.cs`](./V-Eval-Content_Service.Domain/Constants/ItemDiscrimination.cs), [`Question.cs`](./V-Eval-Content_Service.Domain/Entities/Question.cs), [`ContentDbContext.cs`](./V-Eval-Content_Service.Infrastructure/Persistence/ContentDbContext.cs), [`Program.cs`](./V-Eval-Content_Service.API/Program.cs))**:
  - Bổ sung `ItemDiscriminationA` (`DEFAULT 1.2`) và `DiscriminationReason` vào bảng `v_eval_content."Questions"` kèm `ALTER TABLE ... ADD COLUMN IF NOT EXISTS` an toàn khi API khởi động.
  - Chuẩn hóa 4 mốc mặc định (`0.65` LOW / `1.20` STANDARD / `1.55` HIGH / `1.85` VERY_HIGH) và chuẩn hóa khoảng `[0.35, 2.50]` qua `ItemDiscrimination`.
- **REST CQRS, Validators & gRPC Contracts ([`QuestionsController.cs`](./V-Eval-Content_Service.API/Controllers/QuestionsController.cs), [`ImportMockExamCommandHandler.cs`](./V-Eval-Content_Service.Application/MockExams/Commands/ImportMockExam/ImportMockExamCommandHandler.cs), [`content.proto`](./V-Eval-Content_Service.API/Protos/content.proto), [`ContentGrpcService.cs`](./V-Eval-Content_Service.API/Services/ContentGrpcService.cs))**:
  - Truyền nhận `itemDiscriminationA`, `discriminationTier`, `discriminationReason` qua Create/Update/Get/Flagged Questions (`GetQuestionById` vẫn giữ `PassageContent`/`PassageImageUrl` từ `origin/develop`), `ImportMockExam`, `GetMockExamById`, `ImportCurriculum`, `UpdatePattern`, `GetCurriculumTree` và bổ sung `double item_discrimination_a` vào 4 gRPC messages (`QuestionSummary`, `GetQuestionDetailResponse`, `QuestionAnswerKey`, `QuizQuestionItem`).
- **Kiểm Thử ([`ItemDiscriminationTests.cs`](./V-Eval-Content_Service.Tests/Helpers/ItemDiscriminationTests.cs))**:
  - Hợp nhất sạch với `origin/develop` (`06dc961`); `dotnet test --no-restore --nologo` & `dotnet build` sẽ được kiểm chứng lại ngay sau merge.
