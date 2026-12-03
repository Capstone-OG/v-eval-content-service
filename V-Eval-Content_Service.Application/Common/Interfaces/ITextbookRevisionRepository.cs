using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using V_Eval_Content_Service.Domain.Entities;

namespace V_Eval_Content_Service.Application.Common.Interfaces
{
    public interface ITextbookRevisionRepository
    {
        Task<TextbookRevisionDraft?> GetByIdAsync(Guid revisionId, CancellationToken ct = default);

        Task<TextbookRevisionDraft?> GetTeacherDraftAsync(
            Guid teacherId,
            string sourceId,
            string targetKey,
            CancellationToken ct = default);

        Task<IReadOnlyList<TextbookRevisionDraft>> GetActiveApprovedBySourceAsync(
            string sourceId,
            CancellationToken ct = default);

        Task<IReadOnlyList<TextbookRevisionDraft>> GetByTargetKeyAsync(
            string sourceId,
            string targetKey,
            CancellationToken ct = default);

        Task<IReadOnlyList<TextbookRevisionDraft>> GetByTeacherAsync(
            Guid teacherId,
            string? sourceId = null,
            CancellationToken ct = default);

        Task<IReadOnlyList<TextbookRevisionDraft>> GetQueueAsync(
            string? sourceId = null,
            string? status = null,
            CancellationToken ct = default);

        Task AddAsync(TextbookRevisionDraft draft, CancellationToken ct = default);

        Task SyncApprovedMaterialAsync(
            Guid skillId,
            string patternOrLessonTitle,
            string approvedTheory,
            string approvedMethod,
            CancellationToken ct = default);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}

