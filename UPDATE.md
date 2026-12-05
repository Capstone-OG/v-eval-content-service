# CẬP NHẬT TIẾN ĐỘ (UPDATE) - V-EVAL CONTENT SERVICE

## [05/12/2026] - Trả Về `PassageContent` & `PassageImageUrl` Trong API Chi Tiết Câu Hỏi (`GetQuestionById`)

- **Bổ Sung Ngữ Liệu Đọc Hiểu & Ảnh Cắt ([`QuestionDtos.cs`](./V-Eval-Content_Service.Application/Questions/DTOs/QuestionDtos.cs), [`GetQuestionByIdQueryHandler.cs`](./V-Eval-Content_Service.Application/Questions/Queries/GetQuestionById/GetQuestionByIdQueryHandler.cs))**:
  - Thêm `PassageContent` và `PassageImageUrl` vào `QuestionDetailDto` và ánh xạ trực tiếp từ `question.Passage?.Content` / `question.Passage?.ImageUrl` trong `GetQuestionByIdQueryHandler`, giúp Sổ tay lỗi sai và Popup ôn tập SM-2 hiển thị đầy đủ đoạn văn đọc hiểu, bảng số liệu và hình ảnh ngữ liệu.
