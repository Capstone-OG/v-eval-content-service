# UPDATE - V-EVAL CONTENT SERVICE

## [29/11/2026] - Sửa Tải Đề Thi Thử V-ACT 120 Câu Qua gRPC & Phân Loại Miền Động `GENERAL`

- **Sửa lỗi gRPC `GetMilestoneQuiz` nhận nhầm `Guid.Empty` làm `SkillId` khiến trả rỗng đề 120 câu ([MilestoneQuizHelper.cs](./V-Eval-Content_Service.Application/Common/Helpers/MilestoneQuizHelper.cs), [ContentGrpcService.cs](./V-Eval-Content_Service.API/Services/ContentGrpcService.cs))**:
  - Bổ sung `MilestoneQuizHelper.ParseNonEmptyGuid` để `Guid.Empty` từ `StartMockExam` đi đúng nhánh tải `ExamQuestions` theo `ExamId`.
  - Dùng `SelectOrderedExamQuestions` giữ nguyên thứ tự `QuestionOrder` (`1..120`) không xáo trộn ngẫu nhiên hay thay thế câu ngoài đề, kèm `ResolveDurationMinutes` lấy thời lượng thực tế (`150` phút) từ `MockExams`.
- **Sửa phân loại miền động `GENERAL` ([SubjectTaxonomyHelper.cs](./V-Eval-Content_Service.Application/Common/Helpers/SubjectTaxonomyHelper.cs), [ContentGrpcService.cs](./V-Eval-Content_Service.API/Services/ContentGrpcService.cs), [GetDiagnosticTestQuery.cs](./V-Eval-Content_Service.Application/Diagnostic/Queries/GetDiagnosticTest/GetDiagnosticTestQuery.cs))**:
  - Loại bỏ fallback cứng `return "DOM_MATH"`; tự suy luận miền từ tên môn/chương/kỹ năng thực tế.
- **Kiểm thử mới nhất**: Bổ sung [MilestoneQuizHelperTests.cs](./V-Eval-Content_Service.Tests/Helpers/MilestoneQuizHelperTests.cs); `dotnet test --no-restore` đạt **33/33 Passed** (`0` lỗi); `V-Eval-Content_Service.API` build **0 lỗi**.
