# UPDATE LOG - V-EVAL CONTENT SERVICE

## [03/12/2026] Nâng cấp Quy trình Đề xuất Chỉnh sửa SGK 3 phần (Lý thuyết, Ví dụ & Câu hỏi Bài tập)
- **Domain & Persistence (`TextbookRevisionDraft`)**: Bổ sung 2 cột `original_exercises_json` và `proposed_exercises_json` (`text NOT NULL DEFAULT '[]'`) vào entity, `ContentDbContext`, `TextbookRevisionRepository.EnsureTableExistsAsync` (tự động `ADD COLUMN IF NOT EXISTS`) và đồng bộ trực tiếp lên Supabase `v_eval_content."TextbookRevisionDrafts"`.
- **Application & Commands**:
  - Mở rộng `TextbookRevisionMapper.NormalizeSection` hỗ trợ đầy đủ `THEORY`, `METHOD`, `EXERCISES`, `BOTH`, `ALL` và thêm `NormalizeExercisesJson`.
  - Cập nhật `SaveTextbookDraftCommand` và `RollbackTextbookRevisionCommand` để lưu trữ, cập nhật và khôi phục trọn vẹn ảnh chụp 3 phần (Lý thuyết, Ví dụ & Phương pháp, Câu hỏi & Bài tập) mà không ảnh hưởng bản SGK chính thức khi chưa được Giám đốc Học thuật duyệt.
