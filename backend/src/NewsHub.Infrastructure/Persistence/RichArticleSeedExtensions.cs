namespace NewsHub.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;

/// <summary>
/// Mở rộng DevelopmentDataSeeder: seed thêm 5 Tòa soạn có Avatar chuyên nghiệp và đảm bảo
/// mỗi danh mục trong hệ thống có tối thiểu 5 bài viết dài (tham khảo phong cách phóng sự/phân tích Tuổi Trẻ & kỹ thuật chuyên sâu Viblo).
/// </summary>
internal static class RichArticleSeedExtensions
{
    private sealed record CompanySeedSpec(
        string Name,
        string Code,
        string TaxCode,
        string AvatarUrl,
        string Address,
        string OwnerEmail,
        string OwnerName,
        string OwnerPressCard,
        string OwnerPhone,
        string OwnerBio);

    private sealed record CategoryThemeSeed(
        string[] Angles,
        string[] CoverUrls,
        string[] ExpertRoles,
        string[] Tags,
        bool IsTechVibloStyle);

    private static readonly CompanySeedSpec[] ExtraCompanySpecs =
    [
        new(
            Name: "Tạp Chí Kỹ Thuật & Phần Mềm VibloX",
            Code: "72840195",
            TaxCode: "0107284019",
            AvatarUrl: "https://images.unsplash.com/photo-1518770660439-4636190af475?auto=format&fit=crop&w=400&h=400&q=80",
            Address: "Tầng 12, Keangnam Landmark 72, Nam Từ Liêm, Hà Nội",
            OwnerEmail: "hoang.nam@newshub.vn",
            OwnerName: "Phạm Hoàng Nam",
            OwnerPressCard: "NB-2026-3001",
            OwnerPhone: "+84903330001",
            OwnerBio: "Chủ biên chuyên mục Kiến trúc Hệ thống, Cloud Native và Kỹ thuật Phần mềm."),
        new(
            Name: "Nhịp Cầu Kinh Tế & Tài Chính",
            Code: "51938462",
            TaxCode: "0305193846",
            AvatarUrl: "https://images.unsplash.com/photo-1486406146926-c627a92ad1ab?auto=format&fit=crop&w=400&h=400&q=80",
            Address: "Số 88 Đồng Khởi, Quận 1, TP. Hồ Chí Minh",
            OwnerEmail: "khanh.linh@newshub.vn",
            OwnerName: "Vũ Khánh Linh",
            OwnerPressCard: "NB-2026-3002",
            OwnerPhone: "+84903330002",
            OwnerBio: "Biên tập viên cao cấp phân tích kinh tế vĩ mô, thị trường chứng khoán và ngân hàng số."),
        new(
            Name: "Tuổi Trẻ & Đô Thị Xanh",
            Code: "48271639",
            TaxCode: "0314827163",
            AvatarUrl: "https://images.unsplash.com/photo-1449824913935-59a10b8d2000?auto=format&fit=crop&w=400&h=400&q=80",
            Address: "Số 60A Hoàng Văn Thụ, Quận Phú Nhuận, TP. Hồ Chí Minh",
            OwnerEmail: "gia.huy@newshub.vn",
            OwnerName: "Đặng Gia Huy",
            OwnerPressCard: "NB-2026-3003",
            OwnerPhone: "+84903330003",
            OwnerBio: "Phóng viên điều tra chuyên đề hạ tầng giao thông, quy hoạch đô thị và phát triển bền vững."),
        new(
            Name: "Khoa Học & Đời Sống Trẻ",
            Code: "93516284",
            TaxCode: "0109351628",
            AvatarUrl: "https://images.unsplash.com/photo-1532094349884-543bc11b234d?auto=format&fit=crop&w=400&h=400&q=80",
            Address: "Số 18 Hoàng Quốc Việt, Quận Cầu Giấy, Hà Nội",
            OwnerEmail: "thanh.tam@newshub.vn",
            OwnerName: "Ngô Thanh Tâm",
            OwnerPressCard: "NB-2026-3004",
            OwnerPhone: "+84903330004",
            OwnerBio: "Chủ tòa soạn mảng Khoa học ứng dụng, y tế cộng đồng và giáo dục đại học."),
        new(
            Name: "Thể Thao & Văn Hóa Đương Đại",
            Code: "64082917",
            TaxCode: "0406408291",
            AvatarUrl: "https://images.unsplash.com/photo-1461896836934-ffe607ba8211?auto=format&fit=crop&w=400&h=400&q=80",
            Address: "Số 152 Bạch Đằng, Quận Hải Châu, Đà Nẵng",
            OwnerEmail: "duc.manh@newshub.vn",
            OwnerName: "Bùi Đức Mạnh",
            OwnerPressCard: "NB-2026-3005",
            OwnerPhone: "+84903330005",
            OwnerBio: "Nhà báo thể thao, văn hóa nghệ thuật và du lịch trải nghiệm tại miền Trung."),
    ];

    private static readonly Dictionary<string, string> DefaultAvatarsForExistingCompanies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["84920174"] = "https://images.unsplash.com/photo-1504711434969-e33886168f5c?auto=format&fit=crop&w=400&h=400&q=80",
        ["39104822"] = "https://images.unsplash.com/photo-1551288049-bebda4e38f71?auto=format&fit=crop&w=400&h=400&q=80",
        ["61749035"] = "https://images.unsplash.com/photo-1550751827-4bd374c3f58b?auto=format&fit=crop&w=400&h=400&q=80",
        ["66202601"] = "https://images.unsplash.com/photo-1519389950473-47ba0277781c?auto=format&fit=crop&w=400&h=400&q=80",
        ["66202602"] = "https://images.unsplash.com/photo-1522071820081-009f0129c71c?auto=format&fit=crop&w=400&h=400&q=80",
        ["66202603"] = "https://images.unsplash.com/photo-1495020689067-958852a7765e?auto=format&fit=crop&w=400&h=400&q=80",
    };

    private static readonly string[] FallbackCoverPool =
    [
        "https://images.unsplash.com/photo-1504711434969-e33886168f5c?auto=format&fit=crop&w=1200&q=80",
        "https://images.unsplash.com/photo-1486406146926-c627a92ad1ab?auto=format&fit=crop&w=1200&q=80",
        "https://images.unsplash.com/photo-1518770660439-4636190af475?auto=format&fit=crop&w=1200&q=80",
        "https://images.unsplash.com/photo-1449824913935-59a10b8d2000?auto=format&fit=crop&w=1200&q=80",
        "https://images.unsplash.com/photo-1526374965328-7f61d4dc18c5?auto=format&fit=crop&w=1200&q=80",
    ];

    private static readonly HashSet<string> VibloStyleSlugs = new(StringComparer.OrdinalIgnoreCase)
    {
        "cong-nghe",
        "chuyen-doi-so",
        "khoa-hoc",
        "khoi-nghiep",
    };

    public static async Task<(List<Company> AllCompanies, List<User> AllJournalists)> SeedAdditionalCompaniesWithAvatarsAsync(
        NewsHubDbContext dbContext,
        string defaultPasswordHash,
        List<Company> existingCompanies,
        List<User> existingJournalists,
        bool syntheticMode,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var allCompanies = new List<Company>(existingCompanies);
        var allJournalists = new List<User>(existingJournalists);

        // Cập nhật Avatar cho các tòa soạn seed cũ nếu đang để trống
        var updatedExistingAvatars = 0;
        foreach (var (code, avatarUrl) in DefaultAvatarsForExistingCompanies)
        {
            var comp = await dbContext.Companies.FirstOrDefaultAsync(c => c.Code == code, cancellationToken);
            if (comp is not null && string.IsNullOrWhiteSpace(comp.AvatarUrl))
            {
                comp.AvatarUrl = avatarUrl;
                comp.UpdatedAt = DateTimeOffset.UtcNow;
                updatedExistingAvatars++;
            }
        }
        if (updatedExistingAvatars > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // Seed 5 tòa soạn mới có Avatar và chủ sở hữu riêng
        var addedCompanies = 0;
        foreach (var spec in ExtraCompanySpecs)
        {
            var ownerEmail = DevelopmentDataSeeder.GetSampleEmail(spec.OwnerEmail, syntheticMode);
            var owner = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == ownerEmail, cancellationToken);
            if (owner is null)
            {
                owner = new User
                {
                    Email = ownerEmail,
                    PasswordHash = defaultPasswordHash,
                    FullName = spec.OwnerName,
                    PressCardNumber = spec.OwnerPressCard,
                    PhoneNumber = spec.OwnerPhone,
                    Bio = spec.OwnerBio,
                    Role = UserRole.Journalist,
                    IsActive = !syntheticMode,
                };
                dbContext.Users.Add(owner);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            if (allJournalists.All(j => j.Id != owner.Id))
            {
                allJournalists.Add(owner);
            }

            var company = await dbContext.Companies.FirstOrDefaultAsync(c => c.Code == spec.Code, cancellationToken);
            if (company is null)
            {
                company = new Company
                {
                    Name = spec.Name,
                    Code = spec.Code,
                    TaxCode = spec.TaxCode,
                    AvatarUrl = spec.AvatarUrl,
                    Address = spec.Address,
                    Status = CompanyStatus.Approved,
                    OwnerId = owner.Id,
                };
                dbContext.Companies.Add(company);
                await dbContext.SaveChangesAsync(cancellationToken);
                addedCompanies++;
            }
            else if (string.IsNullOrWhiteSpace(company.AvatarUrl))
            {
                company.AvatarUrl = spec.AvatarUrl;
                company.Address ??= spec.Address;
                company.UpdatedAt = DateTimeOffset.UtcNow;
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            var hasOwnerMember = await dbContext.CompanyMembers.AnyAsync(
                m => m.CompanyId == company.Id && (m.UserId == owner.Id || m.Role == CompanyMemberRole.Owner),
                cancellationToken);
            if (!hasOwnerMember)
            {
                dbContext.CompanyMembers.Add(new CompanyMember
                {
                    CompanyId = company.Id,
                    UserId = owner.Id,
                    Role = CompanyMemberRole.Owner,
                });
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            if (allCompanies.All(c => c.Id != company.Id))
            {
                allCompanies.Add(company);
            }
        }

        logger.LogInformation(
            "Đã đồng bộ tòa soạn có Avatar: +{Added} tòa soạn mới (tổng {Total} tòa soạn active trong seeder).",
            addedCompanies,
            allCompanies.Count);

        return (allCompanies, allJournalists);
    }

    public static async Task<int> SeedRichArticlesPerCategoryAsync(
        NewsHubDbContext dbContext,
        List<Company> companies,
        List<User> journalists,
        int targetPerCategory,
        bool syntheticMode,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (journalists.Count == 0)
        {
            return 0;
        }

        var excludedSlugs = ExtraCategorySpecs
            .Select(s => s.Slug)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var allCategories = (await dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken))
            .Where(c => !excludedSlugs.Contains(c.Slug))
            .ToList();

        var now = DateTimeOffset.UtcNow;
        var totalInserted = 0;
        var globalIndex = 0;

        foreach (var category in allCategories)
        {
            var existingPublishedCount = await dbContext.ArticleCategories
                .AsNoTracking()
                .CountAsync(ac =>
                    ac.CategoryId == category.Id &&
                    ac.Article != null &&
                    ac.Article.Status == ArticleStatus.Published,
                    cancellationToken);

            var needed = Math.Max(0, targetPerCategory - existingPublishedCount);
            if (needed == 0)
            {
                continue;
            }

            var theme = ResolveTheme(category.Slug);
            var batchArticles = new List<(Article Article, List<string> Bullets, ArticleSentiment Sentiment)>();

            for (var slot = 0; slot < needed; slot++)
            {
                globalIndex++;
                var issueIndex = existingPublishedCount + slot + 1;
                var slug = $"{category.Slug}-chuyen-de-sau-{issueIndex:D2}";

                if (await dbContext.Articles.AnyAsync(a => a.Slug == slug, cancellationToken))
                {
                    continue;
                }

                var author = journalists[(globalIndex + slot) % journalists.Count];
                var assignedCompany = companies.Count > 0 && (globalIndex % 5 != 0)
                    ? companies[globalIndex % companies.Count]
                    : null;

                var angle = theme.Angles[slot % theme.Angles.Length];
                var coverUrl = theme.CoverUrls[slot % theme.CoverUrls.Length];
                var expertRole = theme.ExpertRoles[slot % theme.ExpertRoles.Length];

                var (title, html, bullets, sentiment) = theme.IsTechVibloStyle
                    ? BuildVibloDeepDiveArticle(category.Name, angle, expertRole, issueIndex, assignedCompany?.Name)
                    : BuildTuoiTreFeatureArticle(category.Name, angle, expertRole, issueIndex, assignedCompany?.Name);

                var coverPublicId = $"newshub/seed/rich/{slug}";
                var cover = await dbContext.MediaFiles.FirstOrDefaultAsync(m => m.PublicId == coverPublicId, cancellationToken);
                if (cover is null)
                {
                    cover = new MediaFile
                    {
                        PublicId = coverPublicId,
                        Url = coverUrl,
                        OriginalFileName = $"{slug}.webp",
                        Format = "webp",
                        Bytes = 148_000,
                        Width = 1200,
                        Height = 675,
                        Folder = MediaFolder.ArticleCover,
                        UploadedByUserId = author.Id,
                    };
                    dbContext.MediaFiles.Add(cover);
                }

                var publishedAt = now.AddHours(-(globalIndex * 2 + slot * 3));
                var article = new Article
                {
                    AuthorId = author.Id,
                    CompanyId = assignedCompany?.Id,
                    Title = DevelopmentDataSeeder.GetSampleTitle(title, syntheticMode),
                    Slug = slug,
                    ContentHtml = html,
                    Status = ArticleStatus.Published,
                    SourceName = assignedCompany?.Name ?? "Phóng viên độc lập NewsHub",
                    CoverImage = cover,
                    ReadingTimeMinutes = theme.IsTechVibloStyle ? 8 : 7,
                    ViewCount = 320 + (globalIndex * 47 % 4200),
                    PublishedAt = publishedAt,
                    CreatedAt = publishedAt.AddMinutes(-40),
                    UpdatedAt = publishedAt,
                };

                dbContext.Articles.Add(article);
                batchArticles.Add((article, bullets, sentiment));
            }

            if (batchArticles.Count > 0)
            {
                await dbContext.SaveChangesAsync(cancellationToken);

                foreach (var (article, bullets, sentiment) in batchArticles)
                {
                    dbContext.ArticleCategories.Add(new ArticleCategory
                    {
                        ArticleId = article.Id,
                        CategoryId = category.Id,
                    });

                    dbContext.AiSummaries.Add(new AiSummary
                    {
                        Id = Guid.CreateVersion7(),
                        ArticleId = article.Id,
                        BulletPoints = bullets,
                        Sentiment = sentiment,
                        ExtractedTags = theme.Tags.ToList(),
                        ConfidenceScore = 0.93f,
                        AiModel = "gemini-2.5-flash",
                        ProcessedAt = (article.PublishedAt ?? now).AddMinutes(1),
                    });
                }

                await dbContext.SaveChangesAsync(cancellationToken);
                totalInserted += batchArticles.Count;
            }
        }

        logger.LogInformation(
            "Đã seed bổ sung +{Count} bài viết chuyên sâu (mục tiêu tối thiểu {Target} bài/danh mục trên {Categories} danh mục).",
            totalInserted,
            targetPerCategory,
            allCategories.Count);

        return totalInserted;
    }

    private sealed record ExtraCategorySeedSpec(
        string Name,
        string Slug,
        string GroupKey,
        string Description,
        bool IsTechVibloStyle,
        string[] Angles,
        string[] UniqueCoverUrls,
        string[] Tags);

    private static readonly ExtraCategorySeedSpec[] ExtraCategorySpecs =
    [
        // === 1. Thời sự & Xã hội (thoi-su-xa-hoi) ===
        new(
            Name: "Đô thị thông minh",
            Slug: "do-thi-thong-minh",
            GroupKey: "thoi-su-xa-hoi",
            Description: "Quy hoạch đô thị số, giao thông thông minh, trung tâm điều hành IOC và hạ tầng xanh.",
            IsTechVibloStyle: false,
            Angles:
            [
                "Trung tâm điều hành đô thị thông minh IOC rút ngắn thời gian xử lý sự cố hạ tầng xuống dưới 2 giờ",
                "Hệ thống đèn tín hiệu thích ứng AI giảm 22% ùn tắc tại các nút giao trọng điểm giờ cao điểm",
                "Bản sao số (Digital Twin) hỗ trợ dự báo ngập úng và quy hoạch không gian ngầm đô thị lớn",
            ],
            UniqueCoverUrls:
            [
                "https://images.unsplash.com/photo-1477959858617-67f85cf4f1df?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1519501025264-65ba15a82390?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1480714378408-67cf0d13bc1b?auto=format&fit=crop&w=1200&q=80",
            ],
            Tags: ["đô thị thông minh", "hạ tầng số", "quy hoạch"]),
        new(
            Name: "Cải cách hành chính",
            Slug: "cai-cach-hanh-chinh",
            GroupKey: "thoi-su-xa-hoi",
            Description: "Dịch vụ công trực tuyến toàn trình, liên thông dữ liệu dân cư và tinh gọn thủ tục.",
            IsTechVibloStyle: false,
            Angles:
            [
                "Liên thông dữ liệu hộ tịch giúp người dân hoàn tất 3 thủ tục thiết yếu chỉ trong một lần nộp hồ sơ",
                "Đo lường mức độ hài lòng trực tuyến theo thời gian thực tại bộ phận một cửa cấp phường xã",
                "Cắt giảm giấy tờ bản cứng nhờ chữ ký số công cộng và định danh điện tử mức độ 2",
            ],
            UniqueCoverUrls:
            [
                "https://images.unsplash.com/photo-1554224155-8d04cb21cd6c?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1450101499163-c8848c66ca85?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1521791136064-7986c2920216?auto=format&fit=crop&w=1200&q=80",
            ],
            Tags: ["cải cách hành chính", "dịch vụ công", "chính phủ số"]),
        new(
            Name: "An sinh xã hội",
            Slug: "an-sinh-xa-hoi",
            GroupKey: "thoi-su-xa-hoi",
            Description: "Chính sách bảo hiểm xã hội, nhà ở xã hội, phúc lợi người lao động và hỗ trợ cộng đồng.",
            IsTechVibloStyle: false,
            Angles:
            [
                "Mở rộng gói tín dụng ưu đãi nhà ở xã hội giúp công nhân khu công nghiệp sớm an cư",
                "Chi trả trợ cấp an sinh không dùng tiền mặt đạt tỷ lệ trên 85% tại nhiều tỉnh thành",
                "Chương trình đào tạo chuyển đổi nghề nghiệp miễn phí cho lao động lớn tuổi trong kỷ nguyên tự động hóa",
            ],
            UniqueCoverUrls:
            [
                "https://images.unsplash.com/photo-1559027615-cd4628902d4a?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1582213782179-e0d53f98f2ca?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1469571486292-0ba58a3f068b?auto=format&fit=crop&w=1200&q=80",
            ],
            Tags: ["an sinh xã hội", "nhà ở xã hội", "phúc lợi"]),

        // === 2. Kinh tế & Công nghệ (kinh-te-cong-nghe) ===
        new(
            Name: "Trí tuệ nhân tạo",
            Slug: "tri-tue-nhan-tao",
            GroupKey: "kinh-te-cong-nghe",
            Description: "Mô hình ngôn ngữ lớn LLM, RAG, Agentic AI và ứng dụng trí tuệ nhân tạo thực chiến.",
            IsTechVibloStyle: true,
            Angles:
            [
                "Thiết kế hệ thống Hybrid RAG kết hợp pgvector và Reranker giảm ảo giác LLM xuống dưới 3%",
                "Đánh giá chi phí vận hành suy luận (Inference) giữa mô hình đa phương thức Cloud và Local GPU",
                "Kiến trúc Agentic Workflow có kiểm soát Human-in-the-Loop cho quy trình biên tập tin tức",
            ],
            UniqueCoverUrls:
            [
                "https://images.unsplash.com/photo-1677442136019-21780ecad995?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1620712943543-bcc4688e7485?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1655720828018-edd2daec9349?auto=format&fit=crop&w=1200&q=80",
            ],
            Tags: ["trí tuệ nhân tạo", "LLM", "RAG", "AI"]),
        new(
            Name: "An ninh mạng",
            Slug: "an-ninh-mang",
            GroupKey: "kinh-te-cong-nghe",
            Description: "Bảo mật ứng dụng web, phòng chống tấn công chuỗi cung ứng, Zero Trust và phân tích mã độc.",
            IsTechVibloStyle: true,
            Angles:
            [
                "Phòng thủ đa tầng chống Stored XSS, Prototype Pollution và tấn công chuỗi cung ứng NPM/NuGet",
                "Triển khai kiến trúc Zero Trust và xác thực không mật khẩu Passkey cho hệ thống doanh nghiệp",
                "Xây dựng bẫy phát hiện chiếm đoạt phiên (Token Reuse Detection) và tự động thu hồi đa thiết bị",
            ],
            UniqueCoverUrls:
            [
                "https://images.unsplash.com/photo-1563986768609-322da13575f3?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1614064641938-3bbee52942c7?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1510511459019-5dda7724fd87?auto=format&fit=crop&w=1200&q=80",
            ],
            Tags: ["an ninh mạng", "bảo mật", "Zero Trust", "OWASP"]),
        new(
            Name: "Bán dẫn & Vi mạch",
            Slug: "ban-dan-vi-mach",
            GroupKey: "kinh-te-cong-nghe",
            Description: "Thiết kế vi mạch IC, đóng gói kiểm thử chip, chuỗi cung ứng bán dẫn và nhân lực kỹ sư.",
            IsTechVibloStyle: true,
            Angles:
            [
                "Việt Nam tăng tốc đào tạo 50.000 kỹ sư thiết kế vi mạch và công nghệ đóng gói tiên tiến ATP",
                "Kiến trúc RISC-V mã nguồn mở mở ra cơ hội tự chủ chip biên (Edge AI) cho startup Đông Nam Á",
                "Toàn cảnh cuộc đua tiến trình 2nm và chuỗi cung ứng vật liệu quang khắc toàn cầu",
            ],
            UniqueCoverUrls:
            [
                "https://images.unsplash.com/photo-1591799264318-7e6ef8ddb7ea?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1562408590-e32931084e23?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1581091226825-a6a2a5aee158?auto=format&fit=crop&w=1200&q=80",
            ],
            Tags: ["bán dẫn", "vi mạch", "chip AI", "công nghệ cao"]),

        // === 3. Đời sống & Tri thức (doi-song-tri-thuc) ===
        new(
            Name: "Kiến trúc & Nội thất",
            Slug: "kien-truc-noi-that",
            GroupKey: "doi-song-tri-thuc",
            Description: "Không gian sống tối giản, kiến trúc nhiệt đới bền vững, vật liệu tự nhiên và thiết kế nhà phố.",
            IsTechVibloStyle: false,
            Angles:
            [
                "Giải pháp giếng trời và gạch thông gió giúp nhà ống nhiệt đới giảm 4 độ C không cần điều hòa",
                "Xu hướng nội thất tối giản Bắc Âu kết hợp vật liệu mây tre bản địa lên ngôi tại căn hộ trẻ",
                "Cải tạo không gian làm việc tại nhà đạt chuẩn công thái học trong diện tích dưới 10 mét vuông",
            ],
            UniqueCoverUrls:
            [
                "https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1618221195710-dd6b41faaea6?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1505693416388-ac5ce068fe85?auto=format&fit=crop&w=1200&q=80",
            ],
            Tags: ["kiến trúc", "nội thất", "không gian sống"]),
        new(
            Name: "Y học hiện đại",
            Slug: "y-hoc-hien-dai",
            GroupKey: "doi-song-tri-thuc",
            Description: "Công nghệ chẩn đoán hình ảnh AI, phẫu thuật robot, y học chính xác và chăm sóc dự phòng.",
            IsTechVibloStyle: false,
            Angles:
            [
                "Ứng dụng trí tuệ nhân tạo đọc phim CT giúp phát hiện sớm tổn thương phổi nhỏ dưới 4mm",
                "Phẫu thuật nội soi hỗ trợ robot rút ngắn thời gian nằm viện xuống chỉ còn 48 giờ",
                "Giải mã hệ gen cá thể hóa mở ra phác đồ điều trị trúng đích ít tác dụng phụ hơn",
            ],
            UniqueCoverUrls:
            [
                "https://images.unsplash.com/photo-1579154204601-01588f351e67?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1530497610245-94d3c16cda28?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1584308666744-24d5c474f2ae?auto=format&fit=crop&w=1200&q=80",
            ],
            Tags: ["y học hiện đại", "y tế số", "chăm sóc sức khỏe"]),
        new(
            Name: "Lối sống xanh",
            Slug: "loi-song-xanh",
            GroupKey: "doi-song-tri-thuc",
            Description: "Tiêu dùng bền vững, giảm rác thải nhựa, điện mặt trời áp mái và tuần hoàn tài nguyên.",
            IsTechVibloStyle: false,
            Angles:
            [
                "Trào lưu cửa hàng nạp đầy (Refill Station) giúp hàng nghìn hộ gia đình giảm 70% bao bì nhựa dùng một lần",
                "Kinh tế tuần hoàn trong thời trang: từ sợi vải tái chế vỏ cà phê đến chợ đổi đồ cuối tuần",
                "Hiệu quả thực tế sau 1 năm lắp đặt điện mặt trời áp mái kết hợp pin lưu trữ tại nhà phố",
            ],
            UniqueCoverUrls:
            [
                "https://images.unsplash.com/photo-1542601906990-b4d3fb778b09?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1473341304170-971dccb5ac1e?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1509391366360-2e959784a276?auto=format&fit=crop&w=1200&q=80",
            ],
            Tags: ["lối sống xanh", "bền vững", "môi trường"]),

        // === 4. Văn hóa & Thể thao (van-hoa-the-thao) ===
        new(
            Name: "Thể thao điện tử",
            Slug: "the-thao-dien-tu",
            GroupKey: "van-hoa-the-thao",
            Description: "Giải đấu Esports quốc tế, huấn luyện chuyên nghiệp, chiến thuật thi đấu và công nghiệp game.",
            IsTechVibloStyle: false,
            Angles:
            [
                "Đội tuyển Esports Việt Nam đầu tư phòng phân tích dữ liệu trận đấu và huấn luyện viên tâm lý",
                "Sự bùng nổ của các đấu trường thi đấu trực tiếp thu hút hơn 15.000 khán giả trẻ mỗi sự kiện",
                "Con đường chuyên nghiệp hóa ngành thể thao điện tử: từ học viện đào tạo đến bản quyền phát sóng",
            ],
            UniqueCoverUrls:
            [
                "https://images.unsplash.com/photo-1542751371-adc38448a05e?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1511512578047-dfb367046420?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1598550476439-6847785fcea6?auto=format&fit=crop&w=1200&q=80",
            ],
            Tags: ["thể thao điện tử", "Esports", "giải đấu"]),
        new(
            Name: "Nghệ thuật & Triển lãm",
            Slug: "nghe-thuat-trien-lam",
            GroupKey: "van-hoa-the-thao",
            Description: "Hội họa đương đại, điêu khắc, không gian bảo tàng tương tác số và nghệ thuật sắp đặt.",
            IsTechVibloStyle: false,
            Angles:
            [
                "Triển lãm tương tác ánh sáng 3D Mapping thổi luồng gió mới vào di sản mỹ thuật Đông Dương",
                "Thế hệ họa sĩ trẻ đưa chất liệu sơn mài truyền thống đối thoại với không gian kiến trúc đương đại",
                "Bảo tàng số hóa hiện vật 360 độ giúp công chúng quốc tế khám phá di sản Việt từ xa",
            ],
            UniqueCoverUrls:
            [
                "https://images.unsplash.com/photo-1518998053901-5348d3961a04?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1536924940846-227afb31e2a5?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1513364776144-60967b0f800f?auto=format&fit=crop&w=1200&q=80",
            ],
            Tags: ["nghệ thuật", "triển lãm", "văn hóa đương đại"]),
        new(
            Name: "Nhiếp ảnh & Sáng tạo",
            Slug: "nhiep-anh-sang-tao",
            GroupKey: "van-hoa-the-thao",
            Description: "Ảnh báo chí, phóng sự ảnh đường phố, kỹ thuật ánh sáng và kể chuyện bằng hình ảnh.",
            IsTechVibloStyle: false,
            Angles:
            [
                "Nghệ thuật kể chuyện qua phóng sự ảnh đường phố: bắt trọn nhịp thở đô thị lúc bình minh",
                "Cuộc đối thoại giữa nhiếp ảnh film thủ công và cảm biến kỹ thuật số độ phân giải cao",
                "Những nguyên tắc đạo đức cốt lõi của ảnh báo chí trong thời đại hình ảnh tạo sinh AI",
            ],
            UniqueCoverUrls:
            [
                "https://images.unsplash.com/photo-1452587925148-ce544e77e70d?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1516035069371-29a1b244cc32?auto=format&fit=crop&w=1200&q=80",
                "https://images.unsplash.com/photo-1492691527719-9d1e07e534b4?auto=format&fit=crop&w=1200&q=80",
            ],
            Tags: ["nhiếp ảnh", "ảnh báo chí", "sáng tạo"]),
    ];

    public static async Task<(int AddedCategories, int AddedArticles)> SeedExtraCategoriesAndArticlesAsync(
        NewsHubDbContext dbContext,
        List<Company> companies,
        List<User> journalists,
        bool syntheticMode,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (journalists.Count == 0)
        {
            return (0, 0);
        }

        var addedCategories = 0;
        var addedArticles = 0;
        var now = DateTimeOffset.UtcNow;
        var sequence = 0;

        foreach (var spec in ExtraCategorySpecs)
        {
            var category = await dbContext.Categories.FirstOrDefaultAsync(c => c.Slug == spec.Slug, cancellationToken);
            if (category is null)
            {
                category = new Category
                {
                    Name = spec.Name,
                    Slug = spec.Slug,
                    GroupKey = spec.GroupKey,
                    Description = spec.Description,
                };
                dbContext.Categories.Add(category);
                await dbContext.SaveChangesAsync(cancellationToken);
                addedCategories++;
            }
            else if (string.IsNullOrWhiteSpace(category.GroupKey))
            {
                category.GroupKey = spec.GroupKey;
                category.UpdatedAt = now;
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            var batchArticles = new List<(Article Article, List<string> Bullets, ArticleSentiment Sentiment)>();

            for (var i = 0; i < 3; i++)
            {
                sequence++;
                var slug = $"{spec.Slug}-bai-viet-{i + 1:D2}";
                if (await dbContext.Articles.AnyAsync(a => a.Slug == slug, cancellationToken))
                {
                    continue;
                }

                var author = journalists[(sequence + i) % journalists.Count];
                var assignedCompany = companies.Count > 0 ? companies[sequence % companies.Count] : null;
                var angle = spec.Angles[i];
                var coverUrl = spec.UniqueCoverUrls[i];
                var expertRole = spec.IsTechVibloStyle ? "Kiến trúc sư trưởng hệ thống" : "Chuyên gia phân tích đầu ngành";

                var (title, html, bullets, sentiment) = spec.IsTechVibloStyle
                    ? BuildVibloDeepDiveArticle(spec.Name, angle, expertRole, i + 1, assignedCompany?.Name)
                    : BuildTuoiTreFeatureArticle(spec.Name, angle, expertRole, i + 1, assignedCompany?.Name);

                var coverPublicId = $"newshub/seed/extra-cat/{slug}";
                var cover = await dbContext.MediaFiles.FirstOrDefaultAsync(m => m.PublicId == coverPublicId, cancellationToken);
                if (cover is null)
                {
                    cover = new MediaFile
                    {
                        PublicId = coverPublicId,
                        Url = coverUrl,
                        OriginalFileName = $"{slug}.webp",
                        Format = "webp",
                        Bytes = 154_000,
                        Width = 1200,
                        Height = 675,
                        Folder = MediaFolder.ArticleCover,
                        UploadedByUserId = author.Id,
                    };
                    dbContext.MediaFiles.Add(cover);
                }

                var publishedAt = now.AddMinutes(-(sequence * 35));
                var article = new Article
                {
                    AuthorId = author.Id,
                    CompanyId = assignedCompany?.Id,
                    Title = DevelopmentDataSeeder.GetSampleTitle(title, syntheticMode),
                    Slug = slug,
                    ContentHtml = html,
                    Status = ArticleStatus.Published,
                    SourceName = assignedCompany?.Name ?? "Phóng viên độc lập NewsHub",
                    CoverImage = cover,
                    ReadingTimeMinutes = spec.IsTechVibloStyle ? 8 : 7,
                    ViewCount = 410 + (sequence * 61 % 3900),
                    PublishedAt = publishedAt,
                    CreatedAt = publishedAt.AddMinutes(-30),
                    UpdatedAt = publishedAt,
                };

                dbContext.Articles.Add(article);
                batchArticles.Add((article, bullets, sentiment));
            }

            if (batchArticles.Count > 0)
            {
                await dbContext.SaveChangesAsync(cancellationToken);

                foreach (var (article, bullets, sentiment) in batchArticles)
                {
                    dbContext.ArticleCategories.Add(new ArticleCategory
                    {
                        ArticleId = article.Id,
                        CategoryId = category.Id,
                    });

                    dbContext.AiSummaries.Add(new AiSummary
                    {
                        Id = Guid.CreateVersion7(),
                        ArticleId = article.Id,
                        BulletPoints = bullets,
                        Sentiment = sentiment,
                        ExtractedTags = spec.Tags.ToList(),
                        ConfidenceScore = 0.94f,
                        AiModel = "gemini-2.5-flash",
                        ProcessedAt = article.PublishedAt ?? now,
                    });
                }

                await dbContext.SaveChangesAsync(cancellationToken);
                addedArticles += batchArticles.Count;
            }
        }

        logger.LogInformation(
            "Đã seed thêm +{Categories} danh mục nhỏ (3 danh mục/nhóm lớn) và +{Articles} bài viết với hình ảnh đa dạng.",
            addedCategories,
            addedArticles);

        return (addedCategories, addedArticles);
    }

    private static CategoryThemeSeed ResolveTheme(string slug)
    {
        var isTech = VibloStyleSlugs.Contains(slug);

        return slug.ToLowerInvariant() switch
        {
            "cong-nghe" or "chuyen-doi-so" => new(
                Angles:
                [
                    "Kiến trúc Event-Driven & Outbox Pattern cho hệ thống chịu tải cao",
                    "Tối ưu truy vấn PostgreSQL pgvector và Hybrid Search ở quy mô triệu bản ghi",
                    "Chiến lược Caching đa tầng Redis + In-Memory giảm độ trễ p95 xuống dưới 30ms",
                    "Bảo mật JWT Rotation, HttpOnly Cookie và phòng chống Token Reuse Attack",
                    "Tự động hóa CI/CD Shift-Left với Quality Gate và quét lỗ hổng SCA",
                ],
                CoverUrls:
                [
                    "https://images.unsplash.com/photo-1518770660439-4636190af475?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1555066931-4365d14bab8c?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1526374965328-7f61d4dc18c5?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1550751827-4bd374c3f58b?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1451187580459-43490279c0fa?auto=format&fit=crop&w=1200&q=80",
                ],
                ExpertRoles: ["Kiến trúc sư trưởng hệ thống", "Kỹ sư hạ tầng Cloud Native", "Chuyên gia bảo mật ứng dụng"],
                Tags: ["kiến trúc hệ thống", "hiệu năng", "backend", "thực chiến"],
                IsTechVibloStyle: true),

            "kinh-te" or "kinh-doanh" or "chung-khoan" or "tai-chinh-ngan-hang" => new(
                Angles:
                [
                    "Dịch chuyển dòng vốn FDI chất lượng cao vào chuỗi cung ứng xanh giai đoạn 2026–2030",
                    "Tín hiệu phục hồi lợi nhuận doanh nghiệp niêm yết và chiến lược quản trị dòng tiền",
                    "Ngân hàng mở (Open Banking) tái định hình trải nghiệm thanh toán doanh nghiệp vừa và nhỏ",
                    "Áp lực tỷ giá, lãi suất điều hành và bài toán cân bằng tăng trưởng xuất khẩu",
                    "Chuyển đổi mô hình quản trị ESG để vượt rào cản thương mại carbon tại thị trường châu Âu",
                ],
                CoverUrls:
                [
                    "https://images.unsplash.com/photo-1486406146926-c627a92ad1ab?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1551288049-bebda4e38f71?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1460925895917-afdab827c52f?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1590283603385-17ffb3a7f29f?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1454165804606-c3d57bc86b40?auto=format&fit=crop&w=1200&q=80",
                ],
                ExpertRoles: ["Chuyên gia kinh tế vĩ mô", "Giám đốc phân tích thị trường vốn", "Đại diện Hiệp hội Doanh nghiệp"],
                Tags: ["kinh tế vĩ mô", "tài chính", "đầu tư", "doanh nghiệp"],
                IsTechVibloStyle: false),

            "the-thao" or "bong-da" => new(
                Angles:
                [
                    "Phân tích chiến thuật pressing tầm cao và bài toán thể lực trong lịch thi đấu dày đặc",
                    "Lò đào tạo trẻ áp dụng dữ liệu GPS và khoa học thể thao để nâng chuẩn cầu thủ nội",
                    "Cuộc đua vô địch bước vào giai đoạn bản lề: bản lĩnh sân khách quyết định ngôi vương",
                    "Chuyển nhượng giữa mùa và tác động từ các ngoại binh chất lượng đến nhịp độ giải đấu",
                    "Hành trình phục hồi chấn thương dây chằng hiện đại giúp vận động viên sớm trở lại đỉnh cao",
                ],
                CoverUrls:
                [
                    "https://images.unsplash.com/photo-1461896836934-ffe607ba8211?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1574629810360-7efbbe195018?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1517649763962-0c623066013b?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1508098682722-e99c43a406b2?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1522778119026-d647f0596c20?auto=format&fit=crop&w=1200&q=80",
                ],
                ExpertRoles: ["Chuyên gia phân tích chiến thuật", "Huấn luyện viên thể lực", "Cựu tuyển thủ quốc gia"],
                Tags: ["chiến thuật", "bóng đá", "thể thao", "giải đấu"],
                IsTechVibloStyle: false),

            "suc-khoe" or "giao-duc" or "doi-song" or "gia-dinh" or "tam-ly-ky-nang" => new(
                Angles:
                [
                    "Ghi nhận thực tế chuyển đổi phương pháp tiếp cận lấy người dân và người học làm trung tâm",
                    "Cân bằng nhịp sinh học và phòng ngừa kiệt sức nghề nghiệp trong kỷ nguyên làm việc số",
                    "Mô hình kết hợp công nghệ dữ liệu lớn nâng cao chất lượng dịch vụ thiết yếu tại địa phương",
                    "Thay đổi thói quen sống bền vững từ những điều chỉnh nhỏ trong sinh hoạt gia đình mỗi ngày",
                    "Khuyến nghị từ các chuyên gia đầu ngành giúp chủ động bảo vệ sức khỏe tinh thần và thể chất",
                ],
                CoverUrls:
                [
                    "https://images.unsplash.com/photo-1576091160399-112ba8d25d1d?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1523240795612-9a054b0db644?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1506126613408-eca07ce68773?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1498837167922-ddd27525d352?auto=format&fit=crop&w=1200&q=80",
                    "https://images.unsplash.com/photo-1517245386807-bb43f82c33c4?auto=format&fit=crop&w=1200&q=80",
                ],
                ExpertRoles: ["Bác sĩ chuyên khoa II", "Chuyên gia giáo dục & tâm lý", "Nghiên cứu viên chính sách xã hội"],
                Tags: ["đời sống", "cộng đồng", "sức khỏe", "chuyên đề"],
                IsTechVibloStyle: false),

            _ => new(
                Angles:
                [
                    "Toàn cảnh chuyển động mới và những nút thắt cần tháo gỡ trong giai đoạn tăng tốc 2026",
                    "Ghi nhận từ thực địa: các địa phương chủ động đổi mới cơ chế phối hợp liên ngành",
                    "Phân tích chuyên sâu tác động dài hạn đến người dân, doanh nghiệp và hạ tầng vùng",
                    "Bài học kinh nghiệm quốc tế và lộ trình áp dụng phù hợp với điều kiện thực tế Việt Nam",
                    "Kỳ vọng bước ngoặt mới khi khung chính sách và nguồn lực xã hội hóa cùng vào cuộc",
                ],
                CoverUrls: FallbackCoverPool,
                ExpertRoles: ["Chuyên gia nghiên cứu chính sách", "Đại diện cơ quan quản lý", "Nhà phân tích độc lập"],
                Tags: ["chuyên sâu", "phân tích", "thời sự", "góc nhìn"],
                IsTechVibloStyle: isTech),
        };
    }

    private static (string Title, string Html, List<string> Bullets, ArticleSentiment Sentiment) BuildTuoiTreFeatureArticle(
        string categoryName,
        string angle,
        string expertRole,
        int issueIndex,
        string? companyName)
    {
        var sourceLabel = companyName ?? "NewsHub";
        var title = $"{categoryName}: {angle} (Kỳ {issueIndex})";

        var html = $"""
            <p><strong>Trong bối cảnh yêu cầu phát triển bền vững ngày càng rõ nét, lĩnh vực {categoryName.ToLowerInvariant()} đang ghi nhận nhiều chuyển động thực chất từ cả cơ quan quản lý, cộng đồng doanh nghiệp lẫn người dân trực tiếp thụ hưởng.</strong></p>

            <p>Ghi nhận của phóng viên {sourceLabel} trong những tuần đầu quý này cho thấy, thay vì triển khai dàn trải theo phong trào, nhiều địa phương và đơn vị tiên phong đã bắt đầu đặt ra các bộ chỉ tiêu định lượng cụ thể. Trọng tâm của giai đoạn mới xoay quanh {angle.ToLowerInvariant()}, qua đó giải quyết trực tiếp những điểm nghẽn tồn tại suốt nhiều năm qua.</p>

            <h2>1. Bức tranh thực tế và những áp lực đặt ra</h2>
            <p>Theo số liệu tổng hợp từ các hội thảo chuyên ngành gần đây, tốc độ thay đổi nhu cầu thực tế đang nhanh hơn đáng kể so với chu kỳ điều chỉnh chính sách truyền thống. Tại các đô thị lớn cũng như khu vực vệ tinh, người dân kỳ vọng sự minh bạch thông tin, thời gian xử lý rút ngắn và chất lượng dịch vụ đồng đều hơn giữa các khu vực.</p>
            <p>Tuy nhiên, quá trình chuyển đổi không hề bằng phẳng. Khảo sát tại hơn 40 đơn vị cơ sở chỉ ra ba thách thức lớn nhất hiện nay gồm: sự thiếu đồng bộ giữa hạ tầng cũ và tiêu chuẩn mới, nguồn nhân lực có kỹ năng chuyên sâu còn mỏng, và tâm lý e ngại khi thay đổi quy trình vận hành vốn đã quen thuộc.</p>

            <blockquote>"Muốn tạo ra chuyển biến bền vững trong lĩnh vực {categoryName.ToLowerInvariant()}, điều cốt lõi không chỉ nằm ở nguồn vốn đầu tư ban đầu mà ở khả năng đo lường hiệu quả liên tục và lắng nghe phản hồi thực tế từ cơ sở." — {expertRole} nhận định.</blockquote>

            <h2>2. Những mô hình tiên phong cho thấy tín hiệu tích cực</h2>
            <p>Điểm sáng đáng chú ý là nhiều tổ chức đã mạnh dạn thử nghiệm cơ chế điều hành dựa trên dữ liệu thời gian thực. Thay vì chờ báo cáo tổng kết cuối quý, ban điều hành có thể theo dõi biến động theo ngày, phát hiện sớm điểm nghẽn và phân bổ lại nguồn lực kịp thời.</p>

            <ul data-list-style="dash">
              <li><strong>Chuẩn hóa quy trình đầu vào:</strong> Cắt giảm từ 30% đến 45% các khâu trung gian lặp lại nhờ liên thông dữ liệu số.</li>
              <li><strong>Tăng cường giám sát minh bạch:</strong> Công khai tiến độ và chỉ số chất lượng để cộng đồng cùng theo dõi, phản biện.</li>
              <li><strong>Đào tạo lại đội ngũ nòng cốt:</strong> Kết hợp hướng dẫn thực hành tại chỗ với các khóa cập nhật kiến thức định kỳ.</li>
            </ul>

            <h2>3. Lộ trình và khuyến nghị cho giai đoạn tiếp theo</h2>
            <p>Các chuyên gia thống nhất rằng giai đoạn 2026–2028 sẽ là thời điểm bản lề để phân hóa chất lượng giữa những đơn vị đầu tư bài bản và nhóm chậm thích nghi. Để duy trì đà tăng trưởng ổn định trong mảng {categoryName.ToLowerInvariant()}, ba nhóm giải pháp ưu tiên được đề xuất gồm: hoàn thiện hành lang pháp lý thử nghiệm có kiểm soát (sandbox), khuyến khích hợp tác công – tư minh bạch, và xây dựng hệ thống dữ liệu mở dùng chung.</p>
            <p>Về lâu dài, khi niềm tin của người dân và nhà đầu tư được củng cố bằng những kết quả kiểm chứng được, {angle.ToLowerInvariant()} sẽ không còn là khẩu hiệu trên giấy mà trở thành động lực thiết thực nâng cao chất lượng sống và năng lực cạnh tranh quốc gia.</p>
            """;

        var bullets = new List<string>
        {
            $"Lĩnh vực {categoryName} bước vào giai đoạn triển khai theo chỉ tiêu định lượng, tập trung vào {angle.ToLowerInvariant()}.",
            "Ba nút thắt chính được chỉ ra gồm đồng bộ hạ tầng, nhân lực chuyên sâu và quán tính quy trình cũ.",
            "Các mô hình tiên phong ứng dụng dữ liệu thời gian thực giúp giảm 30–45% khâu trung gian và tăng tính minh bạch.",
        };

        return (title, html, bullets, ArticleSentiment.Positive);
    }

    private static (string Title, string Html, List<string> Bullets, ArticleSentiment Sentiment) BuildVibloDeepDiveArticle(
        string categoryName,
        string angle,
        string expertRole,
        int issueIndex,
        string? companyName)
    {
        var sourceLabel = companyName ?? "VibloX Engineering";
        var title = $"[{categoryName} Chuyên Sâu] {angle} (Phần {issueIndex})";

        var html = $"""
            <p><strong>Khi hệ thống phần mềm vượt qua ngưỡng vài nghìn request mỗi giây, những thiết kế tưởng chừng đơn giản ở giai đoạn MVP rất dễ trở thành điểm nghẽn chí mạng. Bài viết kỹ thuật này phân tích chi tiết cách đội ngũ kỹ sư {sourceLabel} giải quyết bài toán {angle.ToLowerInvariant()} trong môi trường Production thực tế.</strong></p>

            <h2>1. Đặt vấn đề: Tại sao cách làm truyền thống dễ gãy ở tải cao?</h2>
            <p>Trong đa số dự án ban đầu, luồng xử lý thường được viết đồng bộ (synchronous) trực tiếp trong HTTP Request Lifecycle: ghi cơ sở dữ liệu, gọi dịch vụ bên thứ ba, xóa cache và gửi thông báo ngay trong cùng một thread. Khi lưu lượng tăng đột biến gấp 10 lần vào giờ cao điểm, connection pool cạn kiệt, độ trễ đuôi (p99 latency) tăng vọt và phát sinh hàng loạt lỗi <em>Lost Update</em> hoặc timeout dây chuyền.</p>

            <h2>2. Thiết kế kiến trúc mục tiêu &amp; Nguyên tắc phân tách trách nhiệm</h2>
            <p>Để xử lý triệt để, chúng ta cần tách bạch rõ ràng <strong>Critical Path</strong> (đường găng trả phản hồi tức thì cho người dùng) với <strong>Background Pipeline</strong> (xử lý bất đồng bộ có retry và idempotency). Các thành phần cốt lõi bao gồm:</p>

            <ul>
              <li><strong>Atomic Operations tại tầng Cache:</strong> Sử dụng Redis Lua Script hoặc lệnh <code>SET ... NX EX</code> để triệt tiêu Race Condition thay vì đọc-sửa-ghi rời rạc qua nhiều round-trip.</li>
              <li><strong>Cache-Aside có kiểm soát:</strong> Đặt TTL hợp lý kết hợp cơ chế Single-Flight hoặc Distributed Lock để tránh hiệu ứng Cache Stampede (Thundering Herd) khi key hết hạn đồng loạt.</li>
              <li><strong>Idempotency &amp; Compensation:</strong> Mọi background job phải chịu được việc chạy lại nhiều lần (at-least-once delivery) mà không gây sai lệch dữ liệu nghiệp vụ.</li>
              <li><strong>Observability ngay từ ngày đầu:</strong> Gắn Correlation ID xuyên suốt từ Gateway đến Worker để truy vết nguyên nhân lỗi chỉ trong vài giây.</li>
            </ul>

            <blockquote>"Hiệu năng bền vững không đến từ việc tối ưu vi mô từng dòng code, mà đến từ việc chọn đúng ranh giới bất đồng bộ và loại bỏ các trạng thái tranh chấp dữ liệu." — {expertRole}.</blockquote>

            <h2>3. Kết quả đo kiểm (Benchmark) và Bài học thực chiến</h2>
            <p>Sau khi áp dụng mô hình mới trên cụm staging mô phỏng tải thực tế (500 concurrent users, tỷ lệ đọc/ghi 85/15), hệ thống ghi nhận độ trễ p95 giảm từ <strong>420ms xuống còn 28ms</strong>, tỷ lệ lỗi 5xx giảm về 0%, và mức tiêu thụ CPU của PostgreSQL giảm hơn 60% nhờ giảm đáng kể các truy vấn lặp lại.</p>
            <p>Một bài học quan trọng khác là luôn thiết kế <em>Graceful Fallback</em>: ngay cả khi tầng Redis tạm gián đoạn kết nối, ứng dụng vẫn phải tự chuyển mượt sang truy vấn nguồn dữ liệu gốc hoặc bộ nhớ đệm cục bộ thay vì ném lỗi 500 ra giao diện người dùng.</p>

            <h2>4. Tổng kết</h2>
            <p>Việc làm chủ {angle.ToLowerInvariant()} giúp đội ngũ kỹ thuật tự tin mở rộng quy mô hệ thống mà không phải viết lại từ đầu. Trong phần tiếp theo của loạt bài {categoryName.ToLowerInvariant()}, chúng tôi sẽ tiếp tục đi sâu vào chiến lược kiểm thử tải tự động và giám sát SLA trên môi trường Cloud.</p>
            """;

        var bullets = new List<string>
        {
            $"Phân tích nguyên nhân nghẽn cổ chai và lỗi tranh chấp dữ liệu khi triển khai {angle.ToLowerInvariant()} ở tải cao.",
            "Đề xuất tách Critical Path và Background Pipeline, kết hợp Redis Lua Script nguyên tử và Graceful Fallback.",
            "Benchmark thực tế cho thấy độ trễ p95 giảm từ 420ms xuống 28ms và tải CPU database giảm trên 60%.",
        };

        return (title, html, bullets, ArticleSentiment.Positive);
    }
}
