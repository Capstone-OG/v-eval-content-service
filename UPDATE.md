# NHẬT KÝ CẬP NHẬT (UPDATE LOG) - CONTENT SERVICE

## [15/11/2026] - Nâng Cấp gRPC Contract GetExamAnswerKey Phục Vụ Làm Giàu Dữ Liệu Khảo Thí Server-to-Server

- **Mở Rộng Hợp Đồng gRPC `QuestionAnswerKey` ([`content.proto`](./V-Eval-Content_Service.API/Protos/content.proto))**:
  - Bổ sung các trường định danh và nội dung khảo thí: `content` (LaTeX), `options` (danh sách phương án A/B/C/D), `explanation` (lời giải chi tiết), `passage_content` (ngữ cảnh bài đọc) và `passage_title`.
  - Đồng bộ hợp đồng nhị phân gRPC tốc độ cao, hỗ trợ tải đồng thời toàn bộ nội dung đề thi 30 câu hỏi trong 1 lượt gọi server-to-server duy nhất (~3ms), loại bỏ hoàn toàn tải lặp N lần.
- **Triển Khai Mapping Chi Tiết Trong `ContentGrpcService` ([`ContentGrpcService.cs`](./V-Eval-Content_Service.API/Services/ContentGrpcService.cs))**:
  - Mở rộng truy vấn Entity Framework Core: Bổ sung `.Include(eq => eq.Question).ThenInclude(q => q.Passage)` để nạp trọn vẹn ngữ cảnh bài đọc đi kèm từng câu hỏi.
  - Ánh xạ trực tiếp `ContentLatex`, `OptionA`, `OptionB`, `OptionC`, `OptionD`, `Explanation`, và `Passage` vào `QuestionAnswerKey` của phản hồi gRPC `GetExamAnswerKeyResponse`.
- **Kiểm Thử & Vận Hành**:
  - Biên dịch toàn bộ solution `V-Eval-Content_Service.sln` đạt kết quả sạch: **0 Warning, 0 Error**.
  - Kiểm thử trực tiếp dịch vụ gRPC phản hồi trọn vẹn 30 câu hỏi khảo thí với đầy đủ nội dung LaTeX và các phương án lựa chọn.
