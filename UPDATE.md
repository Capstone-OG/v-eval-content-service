# CẬP NHẬT TIẾN ĐỘ - V-EVAL CONTENT SERVICE

## [01/12/2026] - Gỡ Khối `ALTER TABLE` Startup DDL Dư Thừa Trong `Program.cs`

- **Làm sạch startup ([Program.cs](./V-Eval-Content_Service.API/Program.cs))**:
  - Loại bỏ khối `ExecuteSqlRawAsync` chạy `ALTER TABLE v_eval_content."Materials"/"Questions"` dư thừa mỗi lần khởi động vì toàn bộ 58 bảng & cột đã đồng bộ chuẩn 1:1 trên Supabase và [SQL.sql](../../docs/SQL/SQL.sql).
  - Giữ nguyên `DiagnosticExamSeeder` và `SkillPrerequisiteSeeder`.
