using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using V_Eval_Content_Service.Application.Common.Interfaces;
using V_Eval_Content_Service.Application.TextbookRevisions.Commands.ReviewTextbookRevision;
using V_Eval_Content_Service.Application.TextbookRevisions.Commands.RollbackTextbookRevision;
using V_Eval_Content_Service.Application.TextbookRevisions.Commands.SaveTextbookDraft;
using V_Eval_Content_Service.Application.TextbookRevisions.Commands.SubmitTextbookRevision;
using V_Eval_Content_Service.Application.TextbookRevisions.DTOs;
using V_Eval_Content_Service.Application.TextbookRevisions.Queries;
using V_Eval_Content_Service.Domain.Entities;
using Xunit;

namespace V_Eval_Content_Service.Tests.TextbookRevisions
{
    public class TextbookRevisionWorkflowTests
    {
        private readonly List<TextbookRevisionDraft> _store = new();
        private readonly Mock<ITextbookRevisionRepository> _repoMock = new();

        public TextbookRevisionWorkflowTests()
        {
            _repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid id, CancellationToken _) => _store.FirstOrDefault(x => x.RevisionId == id));

            _repoMock.Setup(r => r.GetTeacherDraftAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Guid teacherId, string sourceId, string targetKey, CancellationToken _) =>
                    _store.FirstOrDefault(x =>
                        x.TeacherId == teacherId &&
                        x.SourceId == sourceId &&
                        x.TargetKey == targetKey &&
                        x.Status == "DRAFT"));

            _repoMock.Setup(r => r.GetByTargetKeyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string sourceId, string targetKey, CancellationToken _) =>
                    _store.Where(x => x.SourceId == sourceId && x.TargetKey == targetKey)
                          .OrderByDescending(x => x.VersionNumber)
                          .ToList());

            _repoMock.Setup(r => r.GetActiveApprovedBySourceAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string sourceId, CancellationToken _) =>
                    _store.Where(x => x.SourceId == sourceId && x.IsActive && x.Status == "APPROVED").ToList());

            _repoMock.Setup(r => r.GetQueueAsync(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((string? sourceId, string? status, CancellationToken _) =>
                    _store.Where(x =>
                        (string.IsNullOrWhiteSpace(sourceId) || x.SourceId == sourceId) &&
                        (string.IsNullOrWhiteSpace(status) || status == "ALL" || x.Status == status))
                        .ToList());

            _repoMock.Setup(r => r.AddAsync(It.IsAny<TextbookRevisionDraft>(), It.IsAny<CancellationToken>()))
                .Callback((TextbookRevisionDraft draft, CancellationToken _) => _store.Add(draft))
                .Returns(Task.CompletedTask);
        }

        [Fact]
        public async Task SaveDraft_ByTeacher_StaysDraftWithoutActivatingOfficialContent()
        {
            var teacherId = Guid.NewGuid();
            var handler = new SaveTextbookDraftCommandHandler(_repoMock.Object);

            var result = await handler.Handle(new SaveTextbookDraftCommand(
                new SaveTextbookDraftRequestDto(
                    SourceId: "src-phys-12",
                    FileName: "SGK Vat li 12.pdf",
                    SubjectCode: "PHYS",
                    Grade: 12,
                    ChapterTitle: "Chuong 1",
                    LessonTitle: "Bai 1",
                    PatternName: "Dang 1",
                    TargetKey: null,
                    SkillId: null,
                    TargetSection: "THEORY",
                    OriginalTheory: "Ban goc",
                    OriginalMethod: "Phuong phap goc",
                    ProposedTheory: "Ban nhap Test",
                    ProposedMethod: "Phuong phap goc",
                    ChangeSummary: "Bo sung vi du",
                    SubmitForReview: false),
                TeacherId: teacherId,
                TeacherNameFromAuth: "ThS. Nguyen"),
                CancellationToken.None);

            result.IsSuccess.Should().BeTrue();
            result.Value!.Status.Should().Be("DRAFT");
            result.Value.IsActive.Should().BeFalse();
            result.Value.OriginalTheory.Should().Be("Ban goc");
            result.Value.ProposedTheory.Should().Be("Ban nhap Test");

            var activeQuery = new GetActiveTextbookRevisionsQueryHandler(_repoMock.Object);
            var activeList = await activeQuery.Handle(new GetActiveTextbookRevisionsQuery("src-phys-12"), CancellationToken.None);
            activeList.Value.Should().BeEmpty();
        }

        [Fact]
        public async Task SaveDraft_ByStudent_ReturnsForbidden()
        {
            var handler = new SaveTextbookDraftCommandHandler(_repoMock.Object);
            var result = await handler.Handle(new SaveTextbookDraftCommand(
                new SaveTextbookDraftRequestDto("src-1", null, "PHYS", 12, "C1", "L1", "P1", null, null, "THEORY", "", "", "abc", "", ""),
                TeacherId: Guid.NewGuid(),
                IsStudentOnly: true),
                CancellationToken.None);

            result.IsFailure.Should().BeTrue();
            result.Error.Code.Should().Be("TextbookRevision.Forbidden");
        }

        [Fact]
        public async Task ReviewRevision_WhenDirectorApprovesV2_ArchivesV1WithoutDeletingHistoryAndSyncsMaterial()
        {
            var teacherId = Guid.NewGuid();
            var directorId = Guid.NewGuid();
            var skillId = Guid.NewGuid();

            var saveHandler = new SaveTextbookDraftCommandHandler(_repoMock.Object);
            var submitHandler = new SubmitTextbookRevisionCommandHandler(_repoMock.Object);
            var reviewHandler = new ReviewTextbookRevisionCommandHandler(_repoMock.Object);

            // 1. Teacher creates v1 draft -> submits -> Director approves v1
            var v1Draft = (await saveHandler.Handle(new SaveTextbookDraftCommand(
                new SaveTextbookDraftRequestDto("src-1", "phys.pdf", "PHYS", 12, "C1", "B1", "D1", null, skillId, "THEORY", "Original 0", "Method 0", "Approved V1", "Method 0", "Update 1"),
                teacherId), CancellationToken.None)).Value!;
            await submitHandler.Handle(new SubmitTextbookRevisionCommand(v1Draft.RevisionId, teacherId), CancellationToken.None);
            var v1Approved = (await reviewHandler.Handle(new ReviewTextbookRevisionCommand(
                v1Draft.RevisionId,
                new ReviewTextbookRevisionRequestDto("APPROVED", "Duyet v1"),
                directorId,
                IsDirector: true), CancellationToken.None)).Value!;

            v1Approved.Status.Should().Be("APPROVED");
            v1Approved.IsActive.Should().BeTrue();
            v1Approved.VersionNumber.Should().Be(1);

            // 2. Teacher creates v2 draft based on v1 -> submits -> Director approves v2
            var v2Draft = (await saveHandler.Handle(new SaveTextbookDraftCommand(
                new SaveTextbookDraftRequestDto("src-1", "phys.pdf", "PHYS", 12, "C1", "B1", "D1", null, skillId, "THEORY", "Approved V1", "Method 0", "Approved V2", "Method 0", "Update 2", SubmitForReview: true),
                teacherId), CancellationToken.None)).Value!;
            var v2Approved = (await reviewHandler.Handle(new ReviewTextbookRevisionCommand(
                v2Draft.RevisionId,
                new ReviewTextbookRevisionRequestDto("APPROVED", "Duyet v2"),
                directorId,
                IsDirector: true), CancellationToken.None)).Value!;

            v2Approved.Status.Should().Be("APPROVED");
            v2Approved.IsActive.Should().BeTrue();
            v2Approved.VersionNumber.Should().Be(2);

            // Verify v1 is NOT deleted — it is ARCHIVED with original & v1 snapshots intact
            var v1Stored = _store.Single(x => x.RevisionId == v1Draft.RevisionId);
            v1Stored.Status.Should().Be("ARCHIVED");
            v1Stored.IsActive.Should().BeFalse();
            v1Stored.OriginalTheory.Should().Be("Original 0");
            v1Stored.ProposedTheory.Should().Be("Approved V1");

            _repoMock.Verify(r => r.SyncApprovedMaterialAsync(skillId, It.IsAny<string>(), "Approved V2", "Method 0", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ReviewRevision_WhenCalledByNonDirectorTeacher_ReturnsForbidden()
        {
            var reviewHandler = new ReviewTextbookRevisionCommandHandler(_repoMock.Object);
            var result = await reviewHandler.Handle(new ReviewTextbookRevisionCommand(
                Guid.NewGuid(),
                new ReviewTextbookRevisionRequestDto("APPROVED", "Tu duyet"),
                Guid.NewGuid(),
                IsDirector: false), CancellationToken.None);

            result.IsFailure.Should().BeTrue();
            result.Error.Code.Should().Be("TextbookRevision.DirectorOnly");
        }

        [Fact]
        public async Task RollbackRevision_RestoresArchivedVersionAsNewActiveAuditEntryAndArchivesV2()
        {
            var teacherId = Guid.NewGuid();
            var directorId = Guid.NewGuid();
            var v1 = new TextbookRevisionDraft
            {
                RevisionId = Guid.NewGuid(),
                SourceId = "src-1",
                TargetKey = "c1||b1||d1",
                VersionNumber = 1,
                OriginalTheory = "Original 0",
                ProposedTheory = "V1 Content",
                Status = "ARCHIVED",
                IsActive = false,
                TeacherId = teacherId
            };
            var v2 = new TextbookRevisionDraft
            {
                RevisionId = Guid.NewGuid(),
                SourceId = "src-1",
                TargetKey = "c1||b1||d1",
                VersionNumber = 2,
                OriginalTheory = "V1 Content",
                ProposedTheory = "V2 Content",
                Status = "APPROVED",
                IsActive = true,
                TeacherId = teacherId
            };
            _store.AddRange(new[] { v1, v2 });

            var rollbackHandler = new RollbackTextbookRevisionCommandHandler(_repoMock.Object);
            var rollbackResult = await rollbackHandler.Handle(new RollbackTextbookRevisionCommand(
                v1.RevisionId,
                new RollbackTextbookRevisionRequestDto("Quay ve v1 chuan hon", UseOriginalSnapshot: false),
                directorId,
                "PGS.TS. Tran Quoc Hung",
                IsDirector: true), CancellationToken.None);

            rollbackResult.IsSuccess.Should().BeTrue();
            rollbackResult.Value!.VersionNumber.Should().Be(3);
            rollbackResult.Value.Status.Should().Be("APPROVED");
            rollbackResult.Value.IsActive.Should().BeTrue();
            rollbackResult.Value.ProposedTheory.Should().Be("V1 Content");

            v2.Status.Should().Be("ARCHIVED");
            v2.IsActive.Should().BeFalse();
            v1.ProposedTheory.Should().Be("V1 Content");
            _store.Should().HaveCount(3);
        }
    }
}

