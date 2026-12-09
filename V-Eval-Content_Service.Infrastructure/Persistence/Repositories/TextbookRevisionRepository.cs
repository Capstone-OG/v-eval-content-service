using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using V_Eval_Content_Service.Application.Common.Interfaces;
using V_Eval_Content_Service.Domain.Entities;

namespace V_Eval_Content_Service.Infrastructure.Persistence.Repositories
{
    public class TextbookRevisionRepository : ITextbookRevisionRepository
    {
        private static readonly SemaphoreSlim TableInitLock = new(1, 1);
        private static volatile bool _tableInitialized;

        private readonly ContentDbContext _context;
        private readonly ILogger<TextbookRevisionRepository> _logger;

        public TextbookRevisionRepository(
            ContentDbContext context,
            ILogger<TextbookRevisionRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        private async Task EnsureTableExistsAsync(CancellationToken ct)
        {
            if (_tableInitialized) return;
            await TableInitLock.WaitAsync(ct);
            try
            {
                if (_tableInitialized) return;
                await _context.Database.ExecuteSqlRawAsync(@"
                    CREATE TABLE IF NOT EXISTS v_eval_content.""TextbookRevisionDrafts"" (
                        ""revision_id"" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                        ""source_id"" text NOT NULL,
                        ""file_name"" text NOT NULL DEFAULT '',
                        ""subject_code"" varchar(50) NOT NULL DEFAULT '',
                        ""grade"" integer NOT NULL DEFAULT 12,
                        ""chapter_title"" text NOT NULL DEFAULT '',
                        ""lesson_title"" text NOT NULL DEFAULT '',
                        ""pattern_name"" text NOT NULL DEFAULT '',
                        ""target_key"" text NOT NULL,
                        ""skill_id"" uuid,
                        ""target_section"" varchar(20) NOT NULL DEFAULT 'THEORY',
                        ""version_number"" integer NOT NULL DEFAULT 1,
                        ""baseline_version_id"" uuid,
                        ""original_theory"" text NOT NULL DEFAULT '',
                        ""original_method"" text NOT NULL DEFAULT '',
                        ""original_exercises_json"" text NOT NULL DEFAULT '[]',
                        ""proposed_theory"" text NOT NULL DEFAULT '',
                        ""proposed_method"" text NOT NULL DEFAULT '',
                        ""proposed_exercises_json"" text NOT NULL DEFAULT '[]',
                        ""change_summary"" text NOT NULL DEFAULT '',
                        ""status"" varchar(30) NOT NULL DEFAULT 'DRAFT',
                        ""is_active"" boolean NOT NULL DEFAULT false,
                        ""teacher_id"" uuid NOT NULL,
                        ""teacher_name"" text NOT NULL DEFAULT '',
                        ""reviewed_by_director_id"" uuid,
                        ""director_name"" text,
                        ""review_notes"" text,
                        ""created_at"" timestamptz NOT NULL DEFAULT now(),
                        ""updated_at"" timestamptz NOT NULL DEFAULT now(),
                        ""submitted_at"" timestamptz,
                        ""reviewed_at"" timestamptz
                    );
                    ALTER TABLE v_eval_content.""TextbookRevisionDrafts"" ADD COLUMN IF NOT EXISTS ""original_exercises_json"" text NOT NULL DEFAULT '[]';
                    ALTER TABLE v_eval_content.""TextbookRevisionDrafts"" ADD COLUMN IF NOT EXISTS ""proposed_exercises_json"" text NOT NULL DEFAULT '[]';
                    CREATE INDEX IF NOT EXISTS ""idx_textbook_revisions_source_target"" ON v_eval_content.""TextbookRevisionDrafts"" (""source_id"", ""target_key"");
                    CREATE INDEX IF NOT EXISTS ""idx_textbook_revisions_status"" ON v_eval_content.""TextbookRevisionDrafts"" (""status"");
                    CREATE INDEX IF NOT EXISTS ""idx_textbook_revisions_teacher"" ON v_eval_content.""TextbookRevisionDrafts"" (""teacher_id"");
                ", ct);
                _tableInitialized = true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Notice while verifying v_eval_content.TextbookRevisionDrafts table.");
                // Prevent repeated blocking if DB user lacks DDL privileges and table already exists
                _tableInitialized = true;
            }
            finally
            {
                TableInitLock.Release();
            }
        }

        public async Task<TextbookRevisionDraft?> GetByIdAsync(Guid revisionId, CancellationToken ct = default)
        {
            await EnsureTableExistsAsync(ct);
            return await _context.TextbookRevisionDrafts
                .FirstOrDefaultAsync(r => r.RevisionId == revisionId, ct);
        }

        public async Task<TextbookRevisionDraft?> GetTeacherDraftAsync(
            Guid teacherId,
            string sourceId,
            string targetKey,
            CancellationToken ct = default)
        {
            await EnsureTableExistsAsync(ct);
            return await _context.TextbookRevisionDrafts
                .Where(r => r.TeacherId == teacherId
                            && r.SourceId == sourceId
                            && r.TargetKey == targetKey
                            && r.Status == "DRAFT")
                .OrderByDescending(r => r.UpdatedAt)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<IReadOnlyList<TextbookRevisionDraft>> GetActiveApprovedBySourceAsync(
            string sourceId,
            CancellationToken ct = default)
        {
            await EnsureTableExistsAsync(ct);
            return await _context.TextbookRevisionDrafts
                .AsNoTracking()
                .Where(r => r.SourceId == sourceId && r.IsActive && r.Status == "APPROVED")
                .OrderBy(r => r.TargetKey)
                .ThenByDescending(r => r.VersionNumber)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<TextbookRevisionDraft>> GetByTargetKeyAsync(
            string sourceId,
            string targetKey,
            CancellationToken ct = default)
        {
            await EnsureTableExistsAsync(ct);
            return await _context.TextbookRevisionDrafts
                .Where(r => r.SourceId == sourceId && r.TargetKey == targetKey)
                .OrderByDescending(r => r.VersionNumber)
                .ThenByDescending(r => r.UpdatedAt)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<TextbookRevisionDraft>> GetByTeacherAsync(
            Guid teacherId,
            string? sourceId = null,
            CancellationToken ct = default)
        {
            await EnsureTableExistsAsync(ct);
            var query = _context.TextbookRevisionDrafts
                .AsNoTracking()
                .Where(r => r.TeacherId == teacherId);

            if (!string.IsNullOrWhiteSpace(sourceId))
            {
                query = query.Where(r => r.SourceId == sourceId);
            }

            return await query
                .OrderByDescending(r => r.UpdatedAt)
                .ToListAsync(ct);
        }

        public async Task<IReadOnlyList<TextbookRevisionDraft>> GetQueueAsync(
            string? sourceId = null,
            string? status = null,
            CancellationToken ct = default)
        {
            await EnsureTableExistsAsync(ct);
            var query = _context.TextbookRevisionDrafts.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(sourceId))
            {
                query = query.Where(r => r.SourceId == sourceId);
            }

            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                var normalizedStatus = status.Trim().ToUpperInvariant();
                query = query.Where(r => r.Status == normalizedStatus);
            }

            return await query
                .OrderByDescending(r => r.Status == "PENDING_REVIEW")
                .ThenByDescending(r => r.SubmittedAt ?? r.UpdatedAt)
                .ToListAsync(ct);
        }

        public async Task AddAsync(TextbookRevisionDraft draft, CancellationToken ct = default)
        {
            await EnsureTableExistsAsync(ct);
            await _context.TextbookRevisionDrafts.AddAsync(draft, ct);
        }

        public async Task SyncApprovedMaterialAsync(
            Guid skillId,
            string patternOrLessonTitle,
            string approvedTheory,
            string approvedMethod,
            CancellationToken ct = default)
        {
            if (skillId == Guid.Empty) return;

            var skill = await _context.Skills
                .Include(s => s.Materials)
                .FirstOrDefaultAsync(s => s.SkillId == skillId, ct);

            if (skill == null) return;

            string formattedContent = $"### 1. Kiến thức nền tảng SGK GDPT 2018\n{approvedTheory?.Trim()}\n\n### 2. Phương pháp giải chi tiết từng bước\n{approvedMethod?.Trim()}";
            var material = skill.Materials.FirstOrDefault();
            if (material == null)
            {
                await _context.Materials.AddAsync(new Material
                {
                    MaterialId = Guid.NewGuid(),
                    SkillId = skill.SkillId,
                    Title = !string.IsNullOrWhiteSpace(patternOrLessonTitle) ? patternOrLessonTitle.Trim() : skill.Name,
                    Content = formattedContent,
                    CreatedAt = DateTime.UtcNow
                }, ct);
            }
            else
            {
                material.Content = formattedContent;
            }
        }

        public async Task SaveChangesAsync(CancellationToken ct = default)
        {
            await EnsureTableExistsAsync(ct);
            await _context.SaveChangesAsync(ct);
        }
    }
}

