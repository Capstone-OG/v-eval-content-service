# CẬP NHẬT TIẾN ĐỘ - V-EVAL CONTENT SERVICE

## [05/12/2026] - Chống Nhận Nhầm `"tính chất vật lí"` Của Hóa Học Sang Vật Lí (`SubjectTaxonomyHelper`)

- **Phân Loại Môn Học Thực Tế Không Hardcode ([SubjectTaxonomyHelper.cs](./V-Eval-Content_Service.Application/Common/Helpers/SubjectTaxonomyHelper.cs))**:
  - Loại bỏ cụm `"tính chất vật lí"` / `"tính chất vật lý"` trước khi kiểm tra từ khóa môn `Vật lí` trong `InferSubjectName`, đồng thời ưu tiên nhận diện các chuyên đề Hóa học (`polymer`, `tơ tự nhiên`, `tơ tổng hợp`, `ester`) trước từ khóa trần `vật lí`.
  - Khắc phục triệt để tình trạng các câu hỏi Hóa học (`Khái niệm, phân loại, danh pháp và tính chất vật lí của polymer`) bị đếm nhầm sang môn `Vật lí` trên Bản đồ 7 môn kết quả đầu vào.
- **Kiểm Thử**: Bổ sung 2 test hồi quy trong [ContentGrpcServiceSubjectIsolationTests.cs](./V-Eval-Content_Service.Tests/Services/ContentGrpcServiceSubjectIsolationTests.cs); `dotnet test` đạt **40/40 Passed** (`0` Failed); `V-Eval-Content_Service.API` compile **0 Error(s)**.
