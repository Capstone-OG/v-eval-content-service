# NHẬT KÝ KIỂM TRA TIẾN ĐỘ VẬN HÀNH (DAILY CHECK LOG) - CONTENT SERVICE

## [20/11/2026] - Liên Kết Trực Tiếp Câu Hỏi Đề Thi Vào Cây Node Khung Chương Trình (`SkillId` Binding) & Truy Xuất Phả Hệ 4 Tầng (`Domain -> Chapter -> Lesson -> Pattern`)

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
