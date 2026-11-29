# UPDATE - V-EVAL CONTENT SERVICE

## [29/11/2026] - Sửa Phân Loại Miền Động (Loại Bỏ Fallback Cứng `DOM_MATH` Cho `GENERAL`)

- **Sửa phân loại miền theo dữ liệu thực tế ([SubjectTaxonomyHelper.cs](./V-Eval-Content_Service.Application/Common/Helpers/SubjectTaxonomyHelper.cs), [ContentGrpcService.cs](./V-Eval-Content_Service.API/Services/ContentGrpcService.cs), [GetDiagnosticTestQuery.cs](./V-Eval-Content_Service.Application/Diagnostic/Queries/GetDiagnosticTest/GetDiagnosticTestQuery.cs))**:
  - Loại bỏ dòng fallback cứng `return "DOM_MATH"` cho các domain `GENERAL` / chưa gắn nhãn; tự động suy luận miền chuẩn (`DOM_LANG`, `DOM_MATH`, `DOM_NAT_SCI`, `DOM_SOC_SCI`) từ tên môn/chương/kỹ năng (`MapSubjectToDomainCode`) hoặc trả `"GENERAL"` nếu chưa xác định.
  - Truyền đầy đủ `chapterName` và `skillName` tại `GetSkillsTree`, `GetExamAnswerKey`, `GetQuestionDetail`, `GetMilestoneQuiz` và hợp nhất `GetDiagnosticTestQuery` dùng chung `SubjectTaxonomyHelper`.
- **Kiểm thử**: Bổ sung unit test tại [ContentGrpcServiceSubjectIsolationTests.cs](./V-Eval-Content_Service.Tests/Services/ContentGrpcServiceSubjectIsolationTests.cs); `dotnet test --no-restore` đạt **22/22 Passed (100%)**.
