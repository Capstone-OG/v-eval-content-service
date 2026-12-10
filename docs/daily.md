# NHẬT KÝ KIỂM TRA TIẾN ĐỘ VẬN HÀNH (DAILY CHECK LOG) - CONTENT SERVICE

## [09/12/2026] - Triển Khai Hệ Số Phân Biệt IRT (`item_discrimination_a`) Cho Ngân Hàng Câu Hỏi, Import Đề Thi & gRPC

- **Domain, EF Core & Startup DDL ([`ItemDiscrimination.cs`](../V-Eval-Content_Service.Domain/Constants/ItemDiscrimination.cs), [`Question.cs`](../V-Eval-Content_Service.Domain/Entities/Question.cs), [`ContentDbContext.cs`](../V-Eval-Content_Service.Infrastructure/Persistence/ContentDbContext.cs), [`Program.cs`](../V-Eval-Content_Service.API/Program.cs))**:
  - Bổ sung `item_discrimination_a` (`double precision NOT NULL DEFAULT 1.2`) và `discrimination_reason` (`text`) vào `Question` entity, `ContentDbContext`, `SQL.sql`/`db_2_content.sql` và câu lệnh `ALTER TABLE ... ADD COLUMN IF NOT EXISTS` khi API khởi động (`IsRelational()`).
  - Bổ sung `ItemDiscrimination` chuẩn hóa 4 mốc mặc định (`0.65 / 1.20 / 1.55 / 1.85`) và kiểm soát miền giá trị `[0.35, 2.50]`.
- **REST Handlers, Validators & gRPC ([`QuestionDtos.cs`](../V-Eval-Content_Service.Application/Questions/DTOs/QuestionDtos.cs), [`ImportMockExamCommandHandler.cs`](../V-Eval-Content_Service.Application/MockExams/Commands/ImportMockExam/ImportMockExamCommandHandler.cs), [`GetMockExamByIdQueryHandler.cs`](../V-Eval-Content_Service.Application/MockExams/Queries/GetMockExamById/GetMockExamByIdQueryHandler.cs), [`ContentGrpcService.cs`](../V-Eval-Content_Service.API/Services/ContentGrpcService.cs), [`content.proto`](../V-Eval-Content_Service.API/Protos/content.proto))**:
  - Ràng buộc FluentValidation `[0.35, 2.50]` khi chỉ định thủ công ở `CreateQuestionCommandValidator`/`UpdateQuestionCommandValidator`; bảo toàn `itemDiscriminationA` hiện có khi `PUT` không gửi lại trường này; mở rộng `ImportCurriculum`, `UpdatePattern`, `GetCurriculumTree`, `GetFlaggedQuestions` và 4 message gRPC (`QuestionSummary`, `GetQuestionDetailResponse`, `QuestionAnswerKey`, `QuizQuestionItem`).
- **Kiểm Thử ([`ItemDiscriminationTests.cs`](../V-Eval-Content_Service.Tests/Helpers/ItemDiscriminationTests.cs))**:
  - `dotnet test --no-restore --nologo` đạt **54/54 Passed** (`0` Failed, `0` Skipped); `dotnet build V-Eval-Content_Service.API.csproj` đạt **0 Error(s)** (`8` warnings có sẵn tại `UpdatePatternCommand.cs`).

---

## [05/12/2026] - Chống Nhận Nhầm `"tính chất vật lí"` Của Hóa Học Sang Vật Lí (`SubjectTaxonomyHelper`)

- **Sửa Luật Phân Loại Môn Học Trong [`SubjectTaxonomyHelper.cs`](../V-Eval-Content_Service.Application/Common/Helpers/SubjectTaxonomyHelper.cs)**:
  - Chuẩn hóa loại bỏ cụm `"tính chất vật lí"` / `"tính chất vật lý"` trước khi khớp từ khóa `"vật lí"` trong `InferSubjectName`, đồng thời kiểm tra từ khóa chuyên đề Hóa học (`polymer`, `tơ tự nhiên`, `tơ tổng hợp`, `ester`, `hóa học`) trước từ khóa trần `"vật lí"`, bảo đảm các câu hỏi Hóa học không bị gán nhầm `SubjectName = "Vật lí"` khi `ContentGrpcService` tổng hợp `ExamAnswerKey`.
- **Kiểm Thử**: Thêm test hồi quy trong [`ContentGrpcServiceSubjectIsolationTests.cs`](../V-Eval-Content_Service.Tests/Services/ContentGrpcServiceSubjectIsolationTests.cs); `dotnet test` đạt **40/40 Passed** (`0` lỗi); `dotnet build` cô lập cho `V-Eval-Content_Service.API` đạt **0 Error(s)** (`8` warnings có sẵn tại `UpdatePatternCommand.cs`).

---

## [05/12/2026] - Trả Về `PassageContent` & `PassageImageUrl` Trong API Chi Tiết Câu Hỏi (`GetQuestionById`)

- **Ánh Xạ Đầy Đủ Ngữ Liệu Đọc Hiểu & Ảnh Ngữ Liệu ([`QuestionDtos.cs`](../V-Eval-Content_Service.Application/Questions/DTOs/QuestionDtos.cs), [`GetQuestionByIdQueryHandler.cs`](../V-Eval-Content_Service.Application/Questions/Queries/GetQuestionById/GetQuestionByIdQueryHandler.cs))**:
  - Bổ sung `PassageContent` và `PassageImageUrl` vào `QuestionDetailDto` và ánh xạ từ `question.Passage?.Content` / `question.Passage?.ImageUrl` trong `GetQuestionByIdQueryHandler` (trước đây chỉ trả `PassageTitle`), giúp hiển thị đầy đủ đoạn văn và bảng số liệu trên Sổ tay lỗi sai SM-2.

---

## [03/12/2026] - Quy Trình Bản Nháp Chỉnh Sửa SGK Từ Giảng Viên & Phê Duyệt / Lưu Trữ Phiên Bản (`TextbookRevisionDrafts`, `TextbookRevisionsController`)

- **Bảng & Entity Phiên Bản Chỉnh Sửa SGK ([`TextbookRevisionDraft.cs`](../V-Eval-Content_Service.Domain/Entities/TextbookRevisionDraft.cs), [`ContentDbContext.cs`](../V-Eval-Content_Service.Infrastructure/Persistence/ContentDbContext.cs), [`SQL.sql`](../../../docs/SQL/SQL.sql))**:
  - Tạo bảng `v_eval_content."TextbookRevisionDrafts"` với các trạng thái `DRAFT`, `PENDING_REVIEW`, `APPROVED`, `ARCHIVED`, `REJECTED`, số phiên bản tuần tự `VersionNumber`, liên kết gốc `BaselineVersionId`, cờ hiệu lực `IsActive` và ảnh chụp trước/sau (`OriginalTheory`, `OriginalMethod`, `ProposedTheory`, `ProposedMethod`).
- **Repository & Chuỗi CQRS Có Bảo Toàn Phiên Bản Cũ ([`TextbookRevisionRepository.cs`](../V-Eval-Content_Service.Infrastructure/Persistence/Repositories/TextbookRevisionRepository.cs), [`TextbookRevisionMapper.cs`](../V-Eval-Content_Service.Application/TextbookRevisions/TextbookRevisionMapper.cs))**:
  - Tự kiểm tra tạo bảng an toàn `CREATE TABLE IF NOT EXISTS` khi truy vấn lần đầu; khi Giám đốc Học thuật phê duyệt (`ReviewTextbookRevisionCommand`) hoặc khôi phục (`RollbackTextbookRevisionCommand`), phiên bản đang hiệu lực trước đó luôn được chuyển sang `ARCHIVED` (`IsActive = false`) thay vì ghi đè mất dữ liệu, đồng thời đồng bộ nội dung mới xuống `Materials` nếu có `SkillId`.
  - Triệt tiêu lỗ hổng Giảng viên sửa đè trực tiếp tài liệu chính thức: chỉ `ACADEMIC_DIRECTOR` mới được gọi `POST /review` và `POST /rollback` (`403 Forbidden` cho non-director), còn Học viên bị chặn `403 Forbidden` ở endpoint bản nháp (`SaveTextbookDraftCommand`).
- **REST APIs & Xác Thực Caller ([`ApiControllerBase.cs`](../V-Eval-Content_Service.API/Controllers/Base/ApiControllerBase.cs), [`TextbookRevisionsController.cs`](../V-Eval-Content_Service.API/Controllers/TextbookRevisionsController.cs))**:
  - Expose 8 endpoint dưới `/api/content/textbook-revisions`: `GET active`, `GET my-drafts`, `GET queue`, `GET history`, `POST draft`, `POST {revisionId}/submit`, `POST {revisionId}/review`, `POST {revisionId}/rollback`, kèm xóa cache `ContentCacheKeys.InvalidateCatalog` khi duyệt/rollback.
- **Kiểm Thử**: Thêm [`TextbookRevisionWorkflowTests.cs`](../V-Eval-Content_Service.Tests/TextbookRevisions/TextbookRevisionWorkflowTests.cs); `dotnet test` đạt **38/38 Passed** (`0` lỗi); `dotnet build` cho `V-Eval-Content_Service.API` đạt **0 Error(s)**.

---

## [29/11/2026] - Sửa Lỗi `Guid.Empty` Ở `GetMilestoneQuiz` Làm Mất Đề Thi Thử V-ACT 120 Câu (`MilestoneQuizHelper`, `ContentGrpcService`)

- **Loại Bỏ Lỗi Parse `Guid.Empty` Thành SkillId ([`MilestoneQuizHelper.cs`](../V-Eval-Content_Service.Application/Common/Helpers/MilestoneQuizHelper.cs), [`ContentGrpcService.cs`](../V-Eval-Content_Service.API/Services/ContentGrpcService.cs))**:
  - Sửa `GetMilestoneQuiz` dùng `MilestoneQuizHelper.ParseNonEmptyGuid` để `Guid.Empty` (`00000000-...`) không bị xem là `parsedSkillId.HasValue == true`, khôi phục luồng vào đúng nhánh tải `ExamQuestions` của đề thi chính thức theo `ExamId`.
  - Khi tải đề thi theo `ExamId` (`!parsedSkillId.HasValue`), dùng `SelectOrderedExamQuestions` giữ nguyên thứ tự `QuestionOrder` (`1..120`) của đề V-ACT thay vì xáo ngẫu nhiên `Random.Shared.Next()` hay thay thế câu ngoài đề, và trả đúng `exam.DurationMinutes` (`ResolveDurationMinutes`, vd. `150` phút) thay vì `count * 2 = 240`.
- **Kiểm Thử**: Thêm [`MilestoneQuizHelperTests.cs`](../V-Eval-Content_Service.Tests/Helpers/MilestoneQuizHelperTests.cs); `dotnet test --no-restore` đạt **33/33 Passed**; `dotnet build` cho `V-Eval-Content_Service.API` đạt **0 lỗi**.

---

## [29/11/2026] - Sửa Phân Loại Miền Động (Zero-Hardcode `GENERAL` Fallback) Trong `SubjectTaxonomyHelper` & `ContentGrpcService`

- **Loại Bỏ Fallback Cứng `return "DOM_MATH"` ([`SubjectTaxonomyHelper.cs`](../V-Eval-Content_Service.Application/Common/Helpers/SubjectTaxonomyHelper.cs))**:
  - Sửa `ResolveDomainCode` ưu tiên nhận diện theo `Domain.Name` thực tế và 4 mã chuẩn; khi gặp miền `GENERAL` hoặc domain lạ, tự động suy luận miền chuẩn từ `InferSubjectName(chapterName, skillName, "GENERAL")` qua `MapSubjectToDomainCode(...)` (trả `"GENERAL"` nếu chưa đủ ngữ cảnh, tuyệt đối không gán mặc định thành `"DOM_MATH"`).
  - Mở rộng `InferSubjectName` nhận diện các tiền tố môn học rõ ràng (vd. `"toán ·"`, `"ngữ văn"`, `"reading analysis"`, `"nhiệt động lực học"`).
- **Đồng Bộ `ContentGrpcService` & `GetDiagnosticTestQuery` ([`ContentGrpcService.cs`](../V-Eval-Content_Service.API/Services/ContentGrpcService.cs), [`GetDiagnosticTestQuery.cs`](../V-Eval-Content_Service.Application/Diagnostic/Queries/GetDiagnosticTest/GetDiagnosticTestQuery.cs))**:
  - Truyền đầy đủ `chapterName` và `skillName` vào `ResolveDomainCode` tại `GetSkillsTree`, `GetExamAnswerKey`, `GetQuestionDetail` và `GetMilestoneQuiz`, ngăn các kỹ năng thuộc miền `GENERAL` như `Ngữ văn · Cấu trúc câu` bị gán nhầm thành `DOM_MATH`.
  - Xóa bỏ bản sao `ResolveDomainCode`/`InferSubjectName` cũ trong `GetDiagnosticTestQuery.cs` để dùng chung helper `SubjectTaxonomyHelper`.
- **Kiểm Thử**: Bổ sung test case trong [`ContentGrpcServiceSubjectIsolationTests.cs`](../V-Eval-Content_Service.Tests/Services/ContentGrpcServiceSubjectIsolationTests.cs); `dotnet test --no-restore` đạt **22/22 Passed (100%)**.

---

## [27/11/2026] - Chọn Ngẫu Nhiên Đề Đánh Giá Đầu Vào Đã Xuất Bản (`GetDiagnosticTestQuery`)

- **Phát Đề Đầu Vào Ngẫu Nhiên ([`GetDiagnosticTestQuery.cs`](../V-Eval-Content_Service.Application/Diagnostic/Queries/GetDiagnosticTest/GetDiagnosticTestQuery.cs))**:
  - Bổ sung lọc `e.ExamCategory == "DIAGNOSTIC" && e.IsPublished` và chọn ngẫu nhiên bằng `Random.Shared.Next(...)` trong tập các đề thí sinh chưa làm thay vì lấy cố định phần tử đầu tiên.
- **Chuẩn Hóa Ngân Hàng Đề Đầu Vào (Supabase `v_eval_content`)**:
  - Chuyển đúng 91 kỹ năng Ngôn ngữ về `DOM_LANG`, dựng lại 3 đề `DIAGNOSTIC` chuẩn (30 câu/đề, 90 câu không trùng lặp) và chuyển đổi 19/19 câu hỏi bảng số liệu dạng văn xuôi sang chuẩn Markdown Table.

---

## [25/11/2026] - Tối Ưu Supabase Egress (>95%): Cache gRPC, Chặn Cartesian Explosion & Tách Truy Vấn `GetCurriculumTree`

- **Cache gRPC & Danh Mục Tĩnh ([`ContentCacheKeys.cs`](../V-Eval-Content_Service.API/Caching/ContentCacheKeys.cs), [`ContentGrpcService.cs`](../V-Eval-Content_Service.API/Services/ContentGrpcService.cs))**:
  - Bổ sung `IMemoryCache` + `SemaphoreSlim` cho `GetSkillsTree` (TTL 30 phút), `GetExamAnswerKey` (TTL 15 phút) và `GetSkillsLookupAsync` (chỉ chiếu `SkillId`, `Name`, `ParentId`, TTL 30 phút), loại bỏ hàng chục nghìn lượt quét `SELECT * FROM Skills`.
  - Áp dụng `.Select()` projection cho `GetQuestionsByDifficulty` và `.AsSplitQuery()` cho các truy vấn nhiều `.Include()`.
- **Tối Ưu `GetCurriculumTree` ([`GetCurriculumTreeQuery.cs`](../V-Eval-Content_Service.Application/Curriculum/Queries/GetCurriculumTree/GetCurriculumTreeQuery.cs))**:
  - Tách 3 truy vấn độc lập và chỉ lấy tối đa 1 câu hỏi mẫu kèm `Count` theo từng `SkillId` thay vì kéo toàn bộ bảng `Questions`.
- **Tăng TTL & Vô Hiệu Hóa Cache Khi Ghi ([`CurriculumController.cs`](../V-Eval-Content_Service.API/Controllers/CurriculumController.cs), [`QuestionsController.cs`](../V-Eval-Content_Service.API/Controllers/QuestionsController.cs), [`MockExamsController.cs`](../V-Eval-Content_Service.API/Controllers/MockExamsController.cs))**:
  - Nâng TTL `GetCurriculumTree` lên 30 phút và tự động gọi `ContentCacheKeys.InvalidateCatalog` / xóa `ExamAnswerKey` khi dữ liệu thay đổi.

## [23/11/2026] - Chống Trùng Lặp Theo Nội Dung & Xáo Trộn Ngẫu Nhiên Trong `GetMilestoneQuiz`

- **Chống Trùng Nội Dung & Đa Dạng Hóa Câu Hỏi ([`ContentGrpcService.cs`](../V-Eval-Content_Service.API/Services/ContentGrpcService.cs))**:
  - Bổ sung tập lọc `seenContents` (chuẩn hóa khoảng trắng và không phân biệt hoa thường trên `ContentLatex`) trong `AppendUnique` để chặn tuyệt đối việc chọn 2 câu giống hệt nội dung nhưng khác `QuestionId`.
  - Bổ sung xáo trộn ngẫu nhiên (`Random.Shared.Next()`) trước khi rút câu hỏi thay vì lấy cố định theo thứ tự CSDL.

## [22/11/2026] - Chặn Câu Hỏi Tiếng Anh Gán Nhầm Môn & Siết Chặt Biên Giới Chương Trong `GetMilestoneQuiz` PLAR

- **Bộ Lọc Ngôn Ngữ Chống Lọt Câu Tiếng Anh ([`SubjectTaxonomyHelper.cs`](../V-Eval-Content_Service.Application/Common/Helpers/SubjectTaxonomyHelper.cs), [`ContentGrpcService.cs`](../V-Eval-Content_Service.API/Services/ContentGrpcService.cs))**:
  - Thêm hàm `IsContentLanguageMismatch(contentLatex, targetSubject)` để phát hiện và loại bỏ câu hỏi Tiếng Anh thuần bị gán nhầm vào `SkillId` môn khác trong CSDL (vd: câu ngữ pháp `"The weather today is ..."` nằm trong kỹ năng Hóa học 11).
- **Siết Chặt Mở Rộng Cùng Môn (`Step 1d`)**:
  - Chỉ mở rộng sang toàn môn học khi cả dạng bài (`directAndChildIds`) lẫn chương hiện tại (`chapterSkillIds`) có **0 câu hỏi**. Khi đã có câu hỏi đúng dạng bài/cùng chương, hệ thống không trộn câu hỏi từ chương khác (khắc phục lỗi *Tổ hợp - Xác suất* dính câu *Độ dài đường thẳng*).
- **Kiểm Thử**: `dotnet test --no-restore` đạt **18/18 Passed (100%)**.

---

## [23/11/2026]
- **Tích Hợp Continuous Deployment (Auto-CD) Lên Máy Chủ Ubuntu Docker Server (`veval.io.vn`)**:
  - Bổ sung file workflow [`.github/workflows/cd-main.yml`](../.github/workflows/cd-main.yml) kích hoạt tự động mỗi khi merge PR vào nhánh `main`.
  - Thiết lập 2 stage: `ci-verify` (GitHub Cloud Runner) và `deploy-ubuntu` (Self-Hosted Runner mang nhãn `[self-hosted, veval-prod]`) gọi `/data/Capstone/Scripts/deploy_service.sh content`.
  - Vận hành cơ chế rebuild độc lập (`--no-deps`), đảm bảo Zero-Downtime, bảo vệ `veval-tunnel` và tự động thu hồi tài nguyên với `docker image prune -f`.

## [21/11/2026] - Hotfix Phân Lập Biên Giới Môn Học (Subject Boundary Isolation), Tách `SubjectTaxonomyHelper` & Xóa Bỏ Hoàn Toàn Rò Rỉ Câu Hỏi Chéo Môn Trong Chu Trình PLAR

- **Khắc Phục Lỗi Rò Rỉ Chéo Môn Học (Cross-Subject Leakage)**:
  - Sửa dứt điểm tình trạng học sinh học chuyên đề Toán học (ví dụ: `Toán - Lớp 10`, `Chương 9: Phương pháp toạ độ trong mặt phẳng > Bài 2: Đường thẳng trong mặt phẳng toạ độ`) nhưng lại bị cấp phát câu hỏi môn Ngữ văn/Tục ngữ ("Trăng quầng thì hạn, trăng... thì mưa").
- **Đóng Gói Bộ Trợ Thủ Phân Loại Môn Học (`SubjectTaxonomyHelper.cs`)**:
  - Tách các hàm `ResolveDomainCode` và `InferSubjectName` ra lớp tiện ích dùng chung trong tầng Application (`V_Eval_Content_Service.Application.Common.Helpers.SubjectTaxonomyHelper`), hỗ trợ đầy đủ 9–10 môn GDPT 2018 (Toán học, Ngữ văn, Tiếng Anh, Vật lí, Hóa học, Sinh học, Lịch sử, Địa lí, GDKT & Pháp luật, Tư duy Logic & Số liệu).
- **Tái Cấu Trúc gRPC `GetMilestoneQuiz` ([`ContentGrpcService.cs`](../V-Eval-Content_Service.API/Services/ContentGrpcService.cs))**:
  - Áp dụng nguyên tắc **Subject Boundary Isolation**: Khi có `parsedSkillId`, xác định chính xác môn học mục tiêu `targetSubject` và tập hợp `sameSubjectSkillIds`.
  - Nếu có `parsedExamId`, bắt buộc lọc chỉ giữ lại những câu hỏi của đề thi đó **thuộc cùng môn học** (`sameSubjectSkillIds`), loại bỏ triệt để các câu hỏi khác môn trong đề thi tổng hợp.
  - Triển khai 3 tầng ưu tiên chuẩn: Tầng 1 (Đúng dạng bài `directAndChildIds`) -> Tầng 2 (Cùng Chương `chapterSkillIds` thuộc môn) -> Tầng 3 (Mở rộng trong cùng môn học `sameSubjectSkillIds`).
  - **Xóa bỏ hoàn toàn** bước fallback theo `DomainId` chung (dẫn đến lấy chéo giữa Ngữ văn và Tiếng Anh, hoặc giữa Lý, Hóa, Sinh) và bước fallback bừa bãi toàn bộ bảng `Questions`.
- **Kiểm Thử & Nghiệm Thu**:
  - Bổ sung file test `ContentGrpcServiceSubjectIsolationTests.cs` kiểm chứng phân lập môn học và miền năng lực.
  - `dotnet build --no-restore`: Thành công 100% (0 lỗi).
  - `dotnet test --no-restore`: **16/16 Passed 100%**.

---

## [20/11/2026] - Đồng Bộ `content.proto`, Trả Ngữ Cảnh Đọc Hiểu `Passage` Cho PLAR, Chuẩn Hóa 3 Bộ Đề Test Đầu Vào 30 Câu Khớp 9 Môn GDPT 2018 & Gắn Kết Cây Node 4 Tầng

- **Đồng Bộ `content.proto`, Trả Ngữ Cảnh `Passage` Cho PLAR & Nâng Cấp `ContentGrpcService` ([`content.proto`](../V-Eval-Content_Service.API/Protos/content.proto), [`ContentGrpcService.cs`](../V-Eval-Content_Service.API/Services/ContentGrpcService.cs))**:
  - Bổ sung trọn vẹn metadata phân cấp (`parent_id`, `level`, `chapter_name`, `lesson_name`, `subject_name`, `material_id`, `video_url`, `question_count`) cho `GetSkillsTree`, đồng bộ field `9..17` cho `GetExamAnswerKey`, bổ sung `domain_code`/`subject_name` cho `GetQuestionDetail`, triển khai `GetQuestionsByDifficulty`, hỗ trợ `read_only = true` cho `GetMilestoneQuiz` chống sinh `MockExam` rác vào DB, bổ sung `passage_title`/`passage_content`/`passage_image_url` (`8..10`) vào `QuizQuestionItem` kèm `.Include(q => q.Passage)` và lọc bỏ câu hỏi đọc hiểu mồ côi thiếu `Passage` (`IsBrokenOrphanPassageQuestion`).
- **3 Bộ Đề Diagnostic 30 Câu Cân Bằng Đủ 4 Miền / 9 Môn GDPT 2018 ([`DiagnosticExamSeeder.cs`](../V-Eval-Content_Service.Infrastructure/Persistence/Seeds/DiagnosticExamSeeder.cs), [`GetDiagnosticTestQuery.cs`](../V-Eval-Content_Service.Application/Diagnostic/Queries/GetDiagnosticTest/GetDiagnosticTestQuery.cs), [`DiagnosticController.cs`](../V-Eval-Content_Service.API/Controllers/DiagnosticController.cs))**:
  - Tự động gieo 3 bộ đề chẩn đoán 30 câu cân bằng đúng tỷ lệ V-ACT từ 337 dạng bài SGK thật (Ngữ văn 5, Tiếng Anh 5, Toán 8, Vật lí 2, Hóa học 2, Sinh học 2, Lịch sử 2, Địa lí 2, GDKT & PL 2), hỗ trợ loại trừ nhiều đề đã làm (`excludeExamIds`) và trả đủ `skillId`, `domainCode`, `subjectName`, `chapterName`, `lessonName`.
- **Gắn Trực Tiếp `SkillId` Của Cây Khung Chương Trình Khi Import Đề Thi ([`ImportMockExamCommand.cs`](../V-Eval-Content_Service.Application/MockExams/Commands/ImportMockExam/ImportMockExamCommand.cs), [`ImportMockExamCommandHandler.cs`](../V-Eval-Content_Service.Application/MockExams/Commands/ImportMockExam/ImportMockExamCommandHandler.cs))**:
  - Mở rộng `QuestionDto` bổ sung các trường liên kết cây Node: `SkillId` (`Guid?`), `DomainName`, `ChapterName`, `LessonName`.
  - Tối ưu hóa `ImportMockExamCommandHandler`: Nạp sẵn danh sách `Skills` và `CompetencyDomains` 1 lần (triệt tiêu N+1 query cho đề 120 câu); triển khai hàm `ResolveOrCreateSkillIdAsync` theo 3 tầng ưu tiên: (1) Gắn trực tiếp vào `SkillId` hợp lệ nếu đã tồn tại trên cây; (2) Ưu tiên khớp tên trên các nút thuộc cây phân cấp (`ParentId != null`: Dạng bài / Bài học / Chương) tránh tạo Skill mồ côi rác; (3) Chỉ khởi tạo Skill mới khi hoàn toàn chưa có nút phù hợp.
- **Trả Về Phả Hệ 4 Tầng Khung Năng Lực & Khung Chương Trình Khi Tải Đề ([`MockExamDetailDto.cs`](../V-Eval-Content_Service.Application/MockExams/Queries/GetMockExamById/MockExamDetailDto.cs), [`GetMockExamByIdQueryHandler.cs`](../V-Eval-Content_Service.Application/MockExams/Queries/GetMockExamById/GetMockExamByIdQueryHandler.cs))**:
  - Bổ sung `.Include(q => q.Skill).ThenInclude(s => s.Domain)` và `.ThenInclude(s => s.Parent).ThenInclude(p => p!.Parent)` để lần ngược chính xác 4 tầng phả hệ cho từng câu hỏi (`skill_id`, `domain_id`, `domain_name`, `chapter_id`, `chapter_name`, `lesson_id`, `lesson_name`, `pattern_id`, `pattern_name`).
- **Bảo Vệ Khóa Ngoại Khi Xóa Đề Thi ([`DeleteMockExamCommandHandler.cs`](../V-Eval-Content_Service.Application/MockExams/Commands/DeleteMockExam/DeleteMockExamCommandHandler.cs))**:
  - Nâng cấp `DeleteMockExamCommandHandler` kiểm tra danh sách `sharedQuestionIds` đang được đề thi khác tham chiếu trước khi xóa `Questions` và dọn dẹp `Passages` mồ côi, tránh hoàn toàn lỗi khóa ngoại PostgreSQL (`23503`) khi xóa đề thi.
- **Xác Thực Biên Dịch & Kiểm Thử**:
  - `dotnet build --no-restore`: Thành công 100% (`0 Error`).
  - `dotnet test --no-build`: Pass `3/3` unit tests.

---

## [19/11/2026] - Hỗ Trợ Đa Hình Định Danh Dạng Bài & Cơ Chế Upsert Tự Động Chống Lỗi 404 Khi Lưu Từ Studio Sư Phạm (`UpdatePatternCommand`)

- **Nâng Cấp Route Đa Hình Cho API Hiệu Đính Dạng Bài ([`CurriculumController.cs`](../V-Eval-Content_Service.API/Controllers/CurriculumController.cs))**:
  - Chuyển đổi route từ `[HttpPut("patterns/{id:guid}")]` sang `[HttpPut("patterns/{id}")]` với tham số `[FromRoute] string id`.
  - Loại bỏ tình trạng ASP.NET Core Router từ chối request và trả về HTTP 404 (`"Không tìm thấy dữ liệu hoặc đường dẫn yêu cầu."`) khi giảng viên lưu dạng bài từ SGK Studio có mã định danh chuỗi (ví dụ: `"SGK_CHEM_G10_C1_L2_P1"`).
- **Cơ Chế Ánh Xạ GUID Xác Định & Tự Động Upsert Thực Thể ([`UpdatePatternCommand.cs`](../V-Eval-Content_Service.Application/Curriculum/Commands/UpdatePattern/UpdatePatternCommand.cs))**:
  - Bổ sung hàm `ParseOrCreateDeterministicGuid`: Tự động giải mã GUID chuẩn hoặc băm MD5 xác định (`VEVAL_PATTERN::{rawId}`) đối với các mã định danh chuỗi từ SGK Studio.
  - Nếu `SkillId` chưa tồn tại trong bảng `v_eval_content."Skills"`, tự động đối chiếu theo tên dạng bài (`dto.Name`) hoặc tự động khởi tạo thực thể `Skill` mới gắn vào `CompetencyDomain` phù hợp cùng học liệu `Material` và câu hỏi mẫu `Question`, triệt tiêu hoàn toàn lỗi `Error.NotFound("Curriculum.PatternNotFound")`.
- **Xác Thực Biên Dịch**:
  - `dotnet build`: Biên dịch thành công 100% trên .NET 9 SDK (`0 Error`).

---

## [15/11/2026] - Nâng Cấp gRPC Contract GetExamAnswerKey Phục Vụ Làm Giàu Dữ Liệu Khảo Thí Server-to-Server

- **Mở Rộng Hợp Đồng gRPC `QuestionAnswerKey` ([`content.proto`](../V-Eval-Content_Service.API/Protos/content.proto))**:
  - Bổ sung các trường định danh và nội dung khảo thí: `content` (LaTeX), `options` (danh sách phương án A/B/C/D), `explanation` (lời giải chi tiết), `passage_content` (ngữ cảnh bài đọc) và `passage_title`.
  - Đồng bộ hợp đồng nhị phân gRPC tốc độ cao, hỗ trợ tải đồng thời toàn bộ nội dung đề thi 30 câu hỏi trong 1 lượt gọi server-to-server duy nhất (~3ms), loại bỏ hoàn toàn tải lặp N lần.
- **Triển Khai Mapping Chi Tiết Trong `ContentGrpcService` ([`ContentGrpcService.cs`](../V-Eval-Content_Service.API/Services/ContentGrpcService.cs))**:
  - Mở rộng truy vấn Entity Framework Core: Bổ sung `.Include(eq => eq.Question).ThenInclude(q => q.Passage)` để nạp trọn vẹn ngữ cảnh bài đọc đi kèm từng câu hỏi.
  - Ánh xạ trực tiếp `ContentLatex`, `OptionA`, `OptionB`, `OptionC`, `OptionD`, `Explanation`, và `Passage` vào `QuestionAnswerKey` của phản hồi gRPC `GetExamAnswerKeyResponse`.
- **Kiểm Thử & Vận Hành**:
  - Biên dịch toàn bộ solution `V-Eval-Content_Service.sln` đạt kết quả sạch: **0 Warning, 0 Error**.
  - Kiểm thử trực tiếp dịch vụ gRPC phản hồi trọn vẹn 30 câu hỏi khảo thí với đầy đủ nội dung LaTeX và các phương án lựa chọn.

---

## [11/11/2026] - Chuyển Toàn Bộ Nhánh Làm Việc Sang Main, Cấu Hình Kestrel ListenAnyIP & Đóng Gói Docker Container Cho Hệ Thống V-Eval
- **Thiết lập Nhánh Làm việc Chuẩn**:
  - Đồng bộ và hợp nhất toàn bộ commit đang có sang nhánh `main`.
- **Cấu hình Listen Kestrel (`Program.cs`)**:
  - Chuyển `UseUrls` sang `ConfigureKestrel`: mở cổng HTTP REST tại `5249` (`HttpProtocols.Http1`) và mở cổng gRPC Service tại `5250` (`HttpProtocols.Http2`).
- **Chuẩn hóa RESTful Controller Architecture**:
  - [`ApiControllerBase.cs`](../V-Eval-Content_Service.API/Controllers/Base/ApiControllerBase.cs): Kế thừa `ControllerBase`, tự động map `Result<T>` và `ErrorType` sang mã HTTP (400, 404, 409...) kèm format JSON báo lỗi chi tiết.
  - [`DiagnosticController.cs`](../V-Eval-Content_Service.API/Controllers/DiagnosticController.cs): Cung cấp endpoint `GET /api/v1/content/diagnostic-test`.
  - [`MockExamsController.cs`](../V-Eval-Content_Service.API/Controllers/MockExamsController.cs): Chuyển đổi toàn bộ Minimal APIs cũ sang Controller chuẩn RESTful.
  - [`GlobalExceptionHandlerMiddleware.cs`](../V-Eval-Content_Service.API/Middlewares/GlobalExceptionHandlerMiddleware.cs): Bắt ngoại lệ 500 toàn cục.
  - Tích hợp **Swagger UI**: Cài đặt `Swashbuckle.AspNetCore 7.3.1`, hiển thị Swagger UI chuyên nghiệp tại `http://localhost:5249/swagger`.
- **Liên Dịch Vụ gRPC (Chấm Điểm Bài Nộp Học Sinh)**:
  - Bổ sung RPC `GetExamAnswerKey` trong [`content.proto`](../V-Eval-Content_Service.API/Protos/content.proto).
  - Triển khai [`ContentGrpcService.cs`](../V-Eval-Content_Service.API/Services/ContentGrpcService.cs) cung cấp đáp án an toàn server-to-server cho `Practice_Service`.
- **Kiểm Thử**:
  - `dotnet build` Solution thành công: **0 Warning, 0 Error**.
  - Gọi test `GET /api/v1/content/diagnostic-test` thành công trả về 30 câu hỏi sạch, không lộ đáp án.
  - Gọi test `GET /api/v1/content/exams/{non_exist_id}` trả về 404 với JSON error chuẩn.

---

## [18/09/2026] - Phát Hành Công Cụ Push Độc Lập `Scripts/push.bat` & Chuẩn Hóa Bộ Docs
- **Khởi Tạo `Scripts/push.bat`**: Đóng gói công cụ push độc lập hỗ trợ 3 chế độ (nhánh hiện tại, danh sách số nhánh có sẵn, tạo nhánh mới).
- **Chuẩn Hóa Bộ Docs Service**: Đồng bộ hệ thống tài liệu theo 3 file chuẩn `daily.md`, `process.md` và `architecture_acceptance.md`.

---

## [15/09/2026] - Dockerize Content Service (Milestone 5)
- **Tạo `Dockerfile` Multi-stage**: Build và publish .NET 9 API image trên cổng `5249`.
- **Tích hợp Docker Compose**: Khai báo container `v_eval_content_service` tham gia mạng `veval_network`.

---

## [14/09/2026] - Production Config & Security (Milestone 4)
- **Khởi Tạo `appsettings.example.json`**: Tạo file mẫu chứa đầy đủ `ConnectionStrings` (Supabase Connection) và `JwtSettings` với label mẫu.
- **Bảo Mật Git Security**: Cập nhật `.gitignore` ẩn tất cả file `appsettings.json` chứa thông tin nhạy cảm.
- **Định Tuyến Gateway YARP**: Định tuyến `/api/content/{**catch-all}` tại Gateway V-Eval trỏ về cổng `:5249`.

---

## [06/09/2026 - 07/09/2026] - Tối Ưu Tiếp Nhận Công Thức & Bảng Số Liệu 2 Tầng (Milestone 3.2)
- **Bảo toàn Chuỗi Thoát Công thức LaTeX / Hóa - Lý**: Đồng bộ với bộ làm sạch `SanitizeJsonForLatex` của AI Engine: Đảm bảo chuỗi JSON gửi tới `POST /api/content/exams/import` chứa các ký tự thoát LaTeX đặc biệt (`\\frac`, `\\times`, `\\Delta`, `\\text`) và số mũ âm không bị nuốt ký tự, lưu trữ nguyên trạng vào cột `content_latex`.
- **Hỗ trợ Lưu trữ & Bảo toàn Bảng Số liệu HTML 2 Tầng**: Trường `content` của `Passages` và `Questions` tiếp nhận trọn vẹn cấu trúc bảng HTML `<table>` có `rowspan="2"` và `colspan="n"` (như chùm câu 109–111), đảm bảo khi tải lại đề từ CSDL hiển thị đúng chuẩn lưới hình học.
- **Đồng bộ Phân Tuyến Hình ảnh Minh Họa**: Tương thích với bộ lọc `isChartOrTable` của AI Engine: Chỉ nhúng cú pháp `![Hình minh họa](image_url)` cho các câu hỏi/chùm bài thực sự có ảnh cắt tĩnh.
- **Kiểm Thử Toàn Diện Liên Thông 2 Chiều với Supabase**: Xác nhận chu trình khép kín: AI Engine phân tích PDF 16 trang -> Web Viewer kiểm tra -> Nhấn "Lưu vào Database" (gọi Content Service) -> Dữ liệu ghi thành công vào PostgreSQL -> Tải lại từ CSDL qua `GET /api/content/exams/{id}` hiển thị sắc nét 100% cả 120 câu hỏi.

---

## [05/09/2026] - Mở Rộng Tiếp Nhận Hình Ảnh Câu Hỏi (Milestone 3.1)
- **Bổ sung ImageUrl vào QuestionDto**: Mở rộng DTO `ImportMockExamCommand.cs` với trường `ImageUrl` cho từng câu hỏi.
- **Tự động Định dạng Hình ảnh vào ContentLatex**: Xử lý trong `ImportMockExamCommandHandler`: chèn cú pháp Markdown Image `![Hình minh họa](image_url)` vào `ContentLatex` của câu hỏi khi lưu trữ vào PostgreSQL.

---

## [04/09/2026] - API Quản Lý Đề Thi & Tích Hợp CORS (Milestone 3)
- **API Lấy Danh sách Đề thi (`GET /api/content/exams`)**: Triển khai `GetMockExamsQuery` với MediatR, trả về danh sách tóm tắt (ID, tiêu đề, thời lượng, tổng số câu, ngày tạo).
- **API Lấy Chi tiết Đề thi (`GET /api/content/exams/{id}`)**: Triển khai `GetMockExamByIdQuery`, nạp toàn bộ cấu trúc phân cấp: `MockExam` -> `ExamQuestions` -> `Questions` -> `Passages` + `Skills`.
- **API Xóa Đề thi Cascade (`DELETE /api/content/exams/{id}`)**: Triển khai `DeleteMockExamCommand`, xóa sạch liên kết trong `exam_questions`, các câu hỏi `questions` và chùm bài `passages` liên quan.
- **Cấu hình CORS**: Mở quyền truy cập cho cổng `http://localhost:5104` (AI Engine Web Viewer) và các Web/Mobile Clients.

---

## [31/08/2026 - 03/09/2026] - Khởi Tạo Clean Architecture & Npgsql EF Core
- **Khởi tạo 4 Layer Clean Architecture**: Tách bạch `Domain`, `Application`, `Infrastructure`, `API`.
- **Xây dựng Domain Entities & EF Core Npgsql**: Tạo `ContentDbContext`, ánh xạ Fluent API vào schema `content` trên Supabase.
- **Thiết kế Command CQRS MediatR**: Triển khai `CreateMockExamCommand` và `CreateMockExamCommandHandler` tự động sinh `Skill`.

## [24/11/2026]
- Fixed intermittent HTTP 500 on `GET /api/content/curriculum` by enabling `QuerySplittingBehavior.SplitQuery` + `EnableRetryOnFailure` on `ContentDbContext` and adding 5-minute `IMemoryCache` with write invalidation in `CurriculumController`.
- Increased gRPC server message size limits (`MaxSendMessageSize` / `MaxReceiveMessageSize`) to 32 MB to support the full 1,877-skill tree.
- Bổ sung bộ lọc `HasBrokenOrMissingOptions` tại `ContentGrpcService.cs` (`GetMilestoneQuiz`) để tự động chặn không phát các câu hỏi thiếu đáp án hoặc có đáp án placeholder (`...`) cho học sinh.

### [24/11/2026 - Cập nhật chiều] Khóa & Mở khóa câu hỏi bị gắn cờ trực tiếp trên CSDL
- Bổ sung `IsFlagged`, `FlagReason`, `FlaggedAt` trong `Question.cs`, `ContentDbContext.cs` & auto `ALTER TABLE` tại `Program.cs`.
- Bổ sung API `/api/content/questions/flagged`, `/flag`, `/unflag` trong `QuestionsController.cs` và lọc `!q.IsFlagged` tại `ContentGrpcService.cs` & `GetQuestionsBySkillQueryHandler.cs`.


## [03/12/2026]
- Mở rộng `TextbookRevisionDraft` (`original_exercises_json`, `proposed_exercises_json`), `TextbookRevisionMapper` (`THEORY | METHOD | EXERCISES | BOTH | ALL`), `SaveTextbookDraftCommand`, `RollbackTextbookRevisionCommand`, `ContentDbContext` và `TextbookRevisionRepository` để hỗ trợ đầy đủ quy trình đề xuất chỉnh sửa 3 phần SGK (Lý thuyết, Ví dụ & Phương pháp, Câu hỏi & Bài tập).
- Đồng bộ schema `v_eval_content."TextbookRevisionDrafts"` lên Supabase (31 cột).

## [10/12/2026 - Bổ sung] Chặn Tái Seed 12 Kỹ Năng Mẫu Cũ Trong `SkillPrerequisiteSeeder`
- Bổ sung guard `if (await context.Skills.AnyAsync()) return;` trong [SkillPrerequisiteSeeder.cs](../V-Eval-Content_Service.Infrastructure/Persistence/Seeds/SkillPrerequisiteSeeder.cs) để không tự tạo lại 12 node phẳng cũ mỗi lần restart service khi DB2 đã có đủ 962 dạng bài SGK.
