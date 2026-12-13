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
        private readonly ContentDbContext _context;

        public TextbookRevisionRepository(
            ContentDbContext context,
            ILogger<TextbookRevisionRepository> logger)
        {
            _context = context;
        }

        public async Task<TextbookRevisionDraft?> GetByIdAsync(Guid revisionId, CancellationToken ct = default)
        {
            return await _context.TextbookRevisionDrafts
                .FirstOrDefaultAsync(r => r.RevisionId == revisionId, ct);
        }

        public async Task<TextbookRevisionDraft?> GetTeacherDraftAsync(
            Guid teacherId,
            string sourceId,
            string targetKey,
            CancellationToken ct = default)
        {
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
            await _context.SaveChangesAsync(ct);
        }
    }
}

