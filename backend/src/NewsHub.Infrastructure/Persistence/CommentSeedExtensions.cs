namespace NewsHub.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;

/// <summary>
/// Seed dữ liệu bình luận độc giả tự nhiên (2 cấp cha - con) và hàng đợi kiểm duyệt
/// (PendingModeration + CommentReports) phục vụ kiểm thử NH-FEAT-13 & NH-UI-12.
/// </summary>
internal static class CommentSeedExtensions
{
    private sealed record SeedReply(int ReaderIdx, string Content, int MinutesAfterRoot);

    private sealed record SeedThread(
        string ArticleSlug,
        int ReaderIdx,
        string Content,
        int MinutesAgo,
        SeedReply[] Replies,
        CommentStatus Status = CommentStatus.Visible,
        string? ModerationReason = null,
        ReportReason? PendingReportReason = null,
        string? PendingReportDetails = null);

    private static readonly (string Email, string FullName, string AvatarUrl)[] ReaderSpecs =
    [
        ("minhhoang.reader@newshub.vn", "Nguyễn Minh Hoàng", "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?auto=format&fit=crop&w=256&q=80"),
        ("thanhthao.reader@newshub.vn", "Trần Thanh Thảo", "https://images.unsplash.com/photo-1494790108377-be9c29b29330?auto=format&fit=crop&w=256&q=80"),
        ("quocbao.reader@newshub.vn", "Lê Quốc Bảo", "https://images.unsplash.com/photo-1500648767791-00dcc994a43e?auto=format&fit=crop&w=256&q=80"),
        ("ngocmai.reader@newshub.vn", "Phạm Ngọc Mai", "https://images.unsplash.com/photo-1438761681033-6461ffad8d80?auto=format&fit=crop&w=256&q=80"),
        ("tuananh.reader@newshub.vn", "Đỗ Tuấn Anh", "https://images.unsplash.com/photo-1472099645785-5658abf4ff4e?auto=format&fit=crop&w=256&q=80"),
        ("khanhlinh.reader@newshub.vn", "Vũ Khánh Linh", "https://images.unsplash.com/photo-1544005313-94ddf0286df2?auto=format&fit=crop&w=256&q=80"),
    ];

    private static readonly SeedThread[] SeedThreads =
    [
        // 1. AFF Cup 2026
        new(
            ArticleSlug: "affcup-2026-tuyen-viet-nam-but-toc-chien-thuat-pressing-tam-cao",
            ReaderIdx: 0,
            Content: "Hiệp 1 đá pressing gắt quá, xem mà sướng thật sự. Mong bán kết giữ được thể lực chứ cuối trận thấy mấy em hơi hụt hơi.",
            MinutesAgo: 14,
            Replies:
            [
                new(2, "Đúng rồi bác, tầm phút 75 trở đi thấy chạy chậm lại hẳn. Trận tới chắc HLV phải xoay tua tuyến giữa sớm hơn.", 5),
                new(4, "Mật độ 3 ngày/trận đá pressing liên tục thì đội nào cũng đuối thôi, quan trọng là mình ghi bàn sớm để chủ động giảm nhịp.", 9),
            ]),
        new(
            ArticleSlug: "affcup-2026-tuyen-viet-nam-but-toc-chien-thuat-pressing-tam-cao",
            ReaderIdx: 1,
            Content: "Năm nay mấy bạn trẻ cầm bóng tự tin hẳn, không còn phá bóng bừa lên trên như hồi trước nữa. Hi vọng vào chung kết gặp Thái Lan cho đã.",
            MinutesAgo: 35,
            Replies:
            [
                new(5, "Gặp ai cũng chiến hết, sân nhà mình đang có phong độ cao mà.", 12),
            ]),
        new(
            ArticleSlug: "affcup-2026-tuyen-viet-nam-but-toc-chien-thuat-pressing-tam-cao",
            ReaderIdx: 3,
            Content: "Mọi người cho hỏi vé bán kết mở bán online lúc mấy giờ vậy? Sợ vào trễ lại hết sạch như đợt vòng bảng.",
            MinutesAgo: 58,
            Replies:
            [
                new(0, "Thường mở lúc 9h sáng trước trận 4 ngày đó bạn, nhớ đăng nhập sẵn tài khoản trước 10 phút.", 15),
            ]),
        // Bình luận spam bị giữ lại chờ kiểm duyệt (test Moderation Tab)
        new(
            ArticleSlug: "affcup-2026-tuyen-viet-nam-but-toc-chien-thuat-pressing-tam-cao",
            ReaderIdx: 4,
            Content: "Anh em nào muốn soi kèo nhà cái uy tín nạp rút 30s thì nhắn tin mình gửi link nhé.",
            MinutesAgo: 22,
            Replies: [],
            Status: CommentStatus.PendingModeration,
            ModerationReason: "Hệ thống tự động phát hiện ngôn từ nhạy cảm hoặc nội dung spam cần kiểm duyệt."),

        // 2. Bão số 3
        new(
            ArticleSlug: "bao-so-3-kich-hoat-he-thong-canh-bao-som-va-so-tan-ven-bien",
            ReaderIdx: 2,
            Content: "Ngoài Quảng Ninh chiều nay gió bắt đầu giật mạnh rồi, nhà mình chằng chống mái tôn từ trưa. Bà con ven biển nhớ sạc đầy pin dự phòng với tích trữ nước sạch nhé.",
            MinutesAgo: 25,
            Replies:
            [
                new(1, "Cập nhật thêm là khu vực Hạ Long mưa trắng trời luôn rồi ạ, mọi người hạn chế ra đường buổi tối cho an toàn.", 8),
                new(3, "Cầu mong bão vào giảm cấp nhanh, năm ngoái gãy đổ cây cối nhiều quá rồi.", 14),
            ]),
        new(
            ArticleSlug: "bao-so-3-kich-hoat-he-thong-canh-bao-som-va-so-tan-ven-bien",
            ReaderIdx: 5,
            Content: "Đợt này thấy cảnh báo qua tin nhắn với app bản đồ ngập khá sát, đỡ phải lên mạng đọc mấy tin đồn thất thiệt câu view.",
            MinutesAgo: 62,
            Replies: []),
        // Bình luận bị độc giả báo cáo (test Moderation Tab)
        new(
            ArticleSlug: "bao-so-3-kich-hoat-he-thong-canh-bao-som-va-so-tan-ven-bien",
            ReaderIdx: 4,
            Content: "Nghe đồn tối nay vỡ đê lớn lắm, ai không chạy nhanh là không kịp đâu mọi người ơi!!",
            MinutesAgo: 40,
            Replies: [],
            Status: CommentStatus.Visible,
            PendingReportReason: ReportReason.Misinformation,
            PendingReportDetails: "Tung tin đồn thất thiệt gây hoang mang trong lúc đang phòng chống bão."),

        // 3. Trí tuệ nhân tạo trong tòa soạn
        new(
            ArticleSlug: "tri-tue-nhan-tao-tao-sinh-trong-toa-soan-so-chuan-muc-moi-2026",
            ReaderIdx: 4,
            Content: "Mình thích nhất cái hộp tóm tắt 3 gạch đầu dòng ở bên cạnh, sáng đi làm bận quá đọc lướt ý chính trước, bài nào cần mới đọc kỹ hết.",
            MinutesAgo: 48,
            Replies:
            [
                new(0, "Chuẩn, nhưng mà mấy bài phóng sự điều tra dài thì vẫn nên đọc hết nguyên văn mới thấy được cái hay của phóng viên.", 11),
            ]),
        new(
            ArticleSlug: "tri-tue-nhan-tao-tao-sinh-trong-toa-soan-so-chuan-muc-moi-2026",
            ReaderIdx: 1,
            Content: "Chỉ cần báo ghi rõ phần nào AI hỗ trợ, phần nào phóng viên viết là độc giả thấy yên tâm. Chứ mấy trang khác dùng AI viết tràn lan đọc nghe giả lắm.",
            MinutesAgo: 95,
            Replies: []),

        // 4. Bán dẫn Việt Nam
        new(
            ArticleSlug: "ban-dan-viet-nam-lan-song-dau-tu-trung-tam-thiet-ke-vi-mach",
            ReaderIdx: 2,
            Content: "Em trai mình năm nay học năm 3 điện tử viễn thông, thấy trường mới mở thêm lab thiết kế chip với có doanh nghiệp về tuyển thực tập luôn. Cơ hội cho tụi nhỏ tốt thật.",
            MinutesAgo: 70,
            Replies:
            [
                new(4, "Bảo em bạn cày chắc tiếng Anh với mấy môn mạch số, Verilog ngay từ bây giờ đi, phỏng vấn fresher hay hỏi kỹ mấy phần đó lắm.", 18),
            ]),
        new(
            ArticleSlug: "ban-dan-viet-nam-lan-song-dau-tu-trung-tam-thiet-ke-vi-mach",
            ReaderIdx: 3,
            Content: "Chọn đi vào thiết kế với đóng gói kiểm thử trước là hợp lý, chứ xây nhà máy đúc thì vốn hàng chục tỷ đô chạy không lại đâu.",
            MinutesAgo: 120,
            Replies: []),

        // 5. Giao thông xanh & trạm sạc
        new(
            ArticleSlug: "giao-thong-xanh-va-bai-toan-ha-tang-tram-sac-tai-do-thi-lon",
            ReaderIdx: 0,
            Content: "Nhà mình đang tính đổi sang xe điện mà còn lăn tăn mỗi chuyện sạc ở chung cư. Hầm gửi xe chỗ mình ban quản lý vẫn chưa cho lắp thêm ổ sạc vì sợ quá tải.",
            MinutesAgo: 85,
            Replies:
            [
                new(5, "Chung cư mình vừa họp cư dân thống nhất làm khu sạc riêng ngoài sân có mái che với cảm biến nhiệt, mất khoảng 2 tuần là xong, an tâm hơn hẳn.", 20),
            ]),
        new(
            ArticleSlug: "giao-thong-xanh-va-bai-toan-ha-tang-tram-sac-tai-do-thi-lon",
            ReaderIdx: 1,
            Content: "Từ hồi có mấy tuyến buýt điện chạy êm ru không khói bụi, sáng đi làm đỡ ngộp hơn bao nhiêu.",
            MinutesAgo: 140,
            Replies: []),

        // 6. An ninh mạng & Deepfake
        new(
            ArticleSlug: "an-ninh-mang-chong-lua-dao-deepfake-va-bao-ve-tai-khoan-so",
            ReaderIdx: 3,
            Content: "Hôm bữa mẹ mình suýt bị lừa kiểu gọi video giả giọng y hệt, may mà bà bình tĩnh cúp máy gọi lại số mình kiểm tra. Mọi người nhớ dặn kỹ ông bà ở nhà nhé.",
            MinutesAgo: 65,
            Replies:
            [
                new(2, "Giờ lừa đảo tinh vi thật, nhà mình quy ước luôn cứ dính tới chuyển tiền là phải gọi điện thoại thường xác nhận, không nghe qua app lạ.", 14),
            ]),
        // Bình luận ngôn từ xúc phạm bị giữ chờ duyệt
        new(
            ArticleSlug: "an-ninh-mang-chong-lua-dao-deepfake-va-bao-ve-tai-khoan-so",
            ReaderIdx: 5,
            Content: "Mấy thằng lừa đảo đó đúng là đồ ngu thất đức, bắt được phải phạt tù mọt gông.",
            MinutesAgo: 32,
            Replies: [],
            Status: CommentStatus.PendingModeration,
            ModerationReason: "Hệ thống tự động phát hiện ngôn từ nhạy cảm hoặc nội dung spam cần kiểm duyệt."),

        // 7. Chuyển đổi số hành chính công
        new(
            ArticleSlug: "chuyen-doi-so-hanh-chinh-cong-cat-giam-50-phan-tram-thoi-gian-ho-so",
            ReaderIdx: 1,
            Content: "Tháng trước mình làm giấy khai sinh với bảo hiểm y tế cho bé trên cổng dịch vụ công, ngồi ở nhà nộp mất 15 phút, 3 ngày sau có kết quả gửi tận nơi. Tiến bộ rõ rệt luôn.",
            MinutesAgo: 110,
            Replies:
            [
                new(0, "Đúng rồi, chỉ mong giờ cao điểm cổng đừng bị lag lúc tải file đính kèm là hoàn hảo.", 25),
            ]),

        // 8. Metro số 1 TP.HCM (bài cũ nổi bật)
        new(
            ArticleSlug: "metro-so-1-tphcm-thay-doi-thoi-quen-di-lai-do-thi",
            ReaderIdx: 0,
            Content: "Mình đi làm từ Thủ Đức vô quận 1 bằng metro cả tháng nay, đỡ kẹt xe cầu Sài Gòn hẳn. Chỉ mong mấy bãi gửi xe quanh ga mở rộng thêm chứ tầm 7h30 là hết chỗ.",
            MinutesAgo: 180,
            Replies:
            [
                new(3, "Bãi bên ga Thảo Điền đỡ đông hơn đó bạn, mình hay gửi bên đó rồi đi bộ qua tầm 3 phút.", 30),
            ]),
        // Bình luận bị báo cáo spam trên bài tòa soạn (để Owner thấy trong tab Kiểm duyệt bình luận)
        new(
            ArticleSlug: "metro-so-1-tphcm-thay-doi-thoi-quen-di-lai-do-thi",
            ReaderIdx: 4,
            Content: "Mình có căn hộ gần ga Thủ Đức giá cắt lỗ 30% cần bán gấp trong tuần, ai quan tâm inbox mình gửi sổ nhé.",
            MinutesAgo: 90,
            Replies: [],
            Status: CommentStatus.Visible,
            PendingReportReason: ReportReason.Spam,
            PendingReportDetails: "Quảng cáo rao bán bất động sản không liên quan nội dung bài viết."),
    ];

    public static async Task<(int InsertedComments, int InsertedReports)> SeedNaturalCommentsAsync(
        NewsHubDbContext dbContext,
        IPasswordHasher passwordHasher,
        string syntheticPasswordHash,
        bool syntheticMode,
        CancellationToken cancellationToken)
    {
        // Idempotent: nếu đã có bình luận trong DB thì không seed trùng
        var alreadyHasComments = await dbContext.Comments.AnyAsync(cancellationToken);
        if (alreadyHasComments)
        {
            return (0, 0);
        }

        var now = DateTimeOffset.UtcNow;

        // 1. Đảm bảo các tài khoản độc giả mẫu tồn tại
        var readers = new List<User>();
        foreach (var spec in ReaderSpecs)
        {
            var emailVo = DevelopmentDataSeeder.GetSampleEmail(spec.Email, syntheticMode);
            var existing = await dbContext.Users
                .FirstOrDefaultAsync(u => u.Email == emailVo, cancellationToken);

            if (existing is null)
            {
                existing = new User
                {
                    Id = Guid.CreateVersion7(),
                    Email = emailVo,
                    PasswordHash = syntheticMode ? syntheticPasswordHash : passwordHasher.HashPassword("Reader@123"),
                    FullName = spec.FullName,
                    AvatarUrl = spec.AvatarUrl,
                    Role = UserRole.User,
                    IsActive = !syntheticMode,
                    CreatedAt = now.AddDays(-20),
                };
                dbContext.Users.Add(existing);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            readers.Add(existing);
        }

        // 2. Nạp các bài viết mục tiêu theo slug
        var targetSlugs = SeedThreads.Select(t => t.ArticleSlug).Distinct().ToList();
        var articlesBySlug = await dbContext.Articles
            .AsNoTracking()
            .Where(a => targetSlugs.Contains(a.Slug) && a.Status == ArticleStatus.Published)
            .ToDictionaryAsync(a => a.Slug, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var insertedComments = 0;
        var insertedReports = 0;

        foreach (var thread in SeedThreads)
        {
            if (!articlesBySlug.TryGetValue(thread.ArticleSlug, out var article))
            {
                continue;
            }

            var rootAuthor = readers[thread.ReaderIdx % readers.Count];
            var rootCreatedAt = now.AddMinutes(-thread.MinutesAgo);

            var rootComment = new Comment
            {
                Id = Guid.CreateVersion7(),
                ArticleId = article.Id,
                UserId = rootAuthor.Id,
                ParentCommentId = null,
                Content = thread.Content,
                Status = thread.Status,
                ModerationReason = thread.ModerationReason,
                ReportCount = thread.PendingReportReason.HasValue ? 1 : 0,
                CreatedAt = rootCreatedAt,
            };

            dbContext.Comments.Add(rootComment);
            insertedComments++;

            foreach (var replySpec in thread.Replies)
            {
                var replyAuthor = readers[replySpec.ReaderIdx % readers.Count];
                var replyCreatedAt = rootCreatedAt.AddMinutes(replySpec.MinutesAfterRoot);
                if (replyCreatedAt > now)
                {
                    replyCreatedAt = now.AddMinutes(-1);
                }

                dbContext.Comments.Add(new Comment
                {
                    Id = Guid.CreateVersion7(),
                    ArticleId = article.Id,
                    UserId = replyAuthor.Id,
                    ParentCommentId = rootComment.Id,
                    Content = replySpec.Content,
                    Status = CommentStatus.Visible,
                    ReportCount = 0,
                    CreatedAt = replyCreatedAt,
                });
                insertedComments++;
            }

            if (thread.PendingReportReason.HasValue)
            {
                var reporter = readers[(thread.ReaderIdx + 1) % readers.Count];
                dbContext.CommentReports.Add(new CommentReport
                {
                    Id = Guid.CreateVersion7(),
                    CommentId = rootComment.Id,
                    ReporterId = reporter.Id,
                    Reason = thread.PendingReportReason.Value,
                    Details = thread.PendingReportDetails,
                    Status = ReportStatus.Pending,
                    CreatedAt = rootCreatedAt.AddMinutes(4),
                });
                insertedReports++;
            }
        }

        if (insertedComments > 0 || insertedReports > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return (insertedComments, insertedReports);
    }
}
