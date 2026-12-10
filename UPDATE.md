# CẬP NHẬT TIẾN ĐỘ (UPDATE) - V-EVAL CONTENT SERVICE

## [10/12/2026] - Xóa Bỏ Seeder 12 Kỹ Năng Mẫu Cũ (`SkillPrerequisiteSeeder`) & Dọn Sạch Ma Trận 962 Dạng Bài SGK

- **Xóa hẳn `SkillPrerequisiteSeeder.cs` và gỡ lời gọi tại [Program.cs](./V-Eval-Content_Service.API/Program.cs)**:
  - Loại bỏ hoàn toàn seeder cũ chuyên tự tạo lại 12 kỹ năng phẳng mẫu (`a0000001-...-0001..0012`) mỗi lần khởi động service (0 còn file nào khác tham chiếu).
- **Đồng bộ dữ liệu DB2**: Đã ánh xạ 304 câu hỏi từ 448 skill phẳng cũ về đúng Chương–Bài–Dạng SGK và xóa sạch 448 + 12 skill mồ côi (`SGK leaf skills = 962`, `orphan_leaves = 0`).
