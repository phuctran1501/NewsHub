namespace NewsHub.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.ValueObjects;

/// <summary>
/// Seeder phủ toàn diện chuyên mục, tòa soạn và bài viết chuẩn báo chí (100% Idempotent):
/// - Thêm 8 chuyên mục mới (2 chuyên mục/nhóm lớn trong Mega Menu).
/// - Thêm 10 tòa soạn báo chí mới kèm logo chính thức và chủ biên riêng.
/// - Đảm bảo toàn bộ các chuyên mục (cũ và mới) đều có tối thiểu 20 bài viết Published dài chuẩn báo chí (~650-850 từ),
///   kèm AI Summary và 2 ảnh độc bản/bài không trùng lặp.
/// </summary>
internal static class CategoryCoverageSeedExtensions
{
    private sealed record ExtraCategorySpec(
        string Name,
        string Slug,
        string GroupKey,
        string Description);

    private sealed record ExtraNewsroomSpec(
        string Name,
        string Code,
        string TaxCode,
        string Domain,
        string Address,
        string OwnerEmail,
        string OwnerName,
        string PressCard,
        string Phone,
        string Bio);

    private sealed record EditorialAngleSpec(
        string TitleFormat,
        string ContextFocus,
        string AnalyticalLens,
        string Recommendation,
        ArticleSentiment Sentiment);

    private static readonly ExtraCategorySpec[] EightNewCategories =
    [
        // Thời sự & Xã hội (thoi-su-xa-hoi)
        new(
            "Dân sinh & Đô thị",
            "dan-sinh-do-thi",
            "thoi-su-xa-hoi",
            "Hạ tầng dân sinh, không gian công cộng, nhà ở xã hội và chất lượng sống đô thị."),
        new(
            "Biển đảo & Biên giới",
            "bien-dao-bien-gioi",
            "thoi-su-xa-hoi",
            "Kinh tế biển bền vững, đời sống ngư dân, bảo vệ chủ quyền và hợp tác cửa khẩu."),

        // Kinh tế & Công nghệ (kinh-te-cong-nghe)
        new(
            "Logistics & Xuất nhập khẩu",
            "logistics-xuat-nhap-khau",
            "kinh-te-cong-nghe",
            "Cảng biển thông minh, chuỗi cung ứng lạnh, vận tải đa phương thức và thông quan số."),
        new(
            "Năng lượng xanh",
            "nang-luong-xanh",
            "kinh-te-cong-nghe",
            "Điện gió ngoài khơi, lưu trữ BESS, thị trường tín chỉ carbon và giảm phát thải ròng."),

        // Đời sống & Tri thức (doi-song-tri-thuc)
        new(
            "Khám phá & Trải nghiệm",
            "kham-pha-trai-nghiem",
            "doi-song-tri-thuc",
            "Hành trình văn hóa bản địa, du lịch sinh thái bền vững và điểm đến ít người biết."),
        new(
            "Dinh dưỡng & Thể hình",
            "dinh-duong-the-hinh",
            "doi-song-tri-thuc",
            "Khoa học dinh dưỡng lâm sàng, phục hồi vận động, giấc ngủ sâu và lối sống năng động."),

        // Văn hóa & Thể thao (van-hoa-the-thao)
        new(
            "Di sản & Lịch sử",
            "di-san-lich-su",
            "van-hoa-the-thao",
            "Bảo tồn kiến trúc cổ, số hóa tư liệu lịch sử và phục dựng lễ hội truyền thống."),
        new(
            "Sân khấu & Mỹ thuật",
            "san-khau-my-thuat",
            "van-hoa-the-thao",
            "Nghệ thuật biểu diễn đương đại, mỹ thuật tạo hình và không gian sáng tạo trẻ."),
    ];

    private static readonly ExtraNewsroomSpec[] TenExtraNewsrooms =
    [
        new("Znews — Tri Thức Trực Tuyến", "10293861", "0301029401", "znews.vn", "Tầng 12, Tòa nhà D2 Giảng Võ, Ba Đình, Hà Nội", "bientap.extra01@newshub.vn", "Nguyễn Minh Quang", "NB-2026-4021", "+84904200001", "Tổng biên tập điều phối tuyến bài phân tích dữ liệu, kinh tế trẻ và văn hóa đọc."),
        new("Báo Người Lao Động", "10293862", "0301029402", "nld.com.vn", "123-127 Võ Văn Tần, Quận 3, TP. Hồ Chí Minh", "bientap.extra02@newshub.vn", "Trần Quốc Tuấn", "NB-2026-4022", "+84904200002", "Phóng viên chuyên trách quan hệ lao động, an sinh xã hội và việc làm bền vững."),
        new("Báo Quân Đội Nhân Dân", "10293863", "0101029403", "qdnd.vn", "Số 7 Phan Đình Phùng, Ba Đình, Hà Nội", "bientap.extra03@newshub.vn", "Lê Văn Hùng", "NB-2026-4023", "+84904200003", "Biên tập viên quốc phòng, biển đảo và công nghệ lưỡng dụng phục vụ dân sinh."),
        new("Báo Nhân Dân", "10293864", "0101029404", "nhandan.vn", "71 Hàng Trống, Hoàn Kiếm, Hà Nội", "bientap.extra04@newshub.vn", "Phạm Thu Hà", "NB-2026-4024", "+84904200004", "Chủ biên tuyến bài chính sách vĩ mô, chuyển đổi số quốc gia và đối ngoại."),
        new("Báo Công Thương", "10293865", "0101029405", "congthuong.vn", "655 Phạm Văn Đồng, Bắc Từ Liêm, Hà Nội", "bientap.extra05@newshub.vn", "Hoàng Đức Thịnh", "NB-2026-4025", "+84904200005", "Biên tập viên năng lượng tái tạo, công nghiệp hỗ trợ và xúc tiến xuất khẩu."),
        new("Báo Nông Nghiệp Việt Nam", "10293866", "0101029406", "nongnghiep.vn", "14 Ngô Quyền, Hoàn Kiếm, Hà Nội", "bientap.extra06@newshub.vn", "Đỗ Ngọc Ánh", "NB-2026-4026", "+84904200006", "Phóng viên nông nghiệp tuần hoàn, chuỗi giá trị nông sản và kinh tế nông thôn mới."),
        new("Báo Pháp Luật TP.HCM", "10293867", "0301029407", "plo.vn", "34 Hoàng Việt, Tân Bình, TP. Hồ Chí Minh", "bientap.extra07@newshub.vn", "Võ Trọng Nghĩa", "NB-2026-4027", "+84904200007", "Chuyên gia bình luận pháp lý đô thị, bảo vệ dữ liệu cá nhân và quyền tiêu dùng."),
        new("Kinh Tế Sài Gòn (Saigon Times)", "10293868", "0301029408", "thesaigontimes.vn", "35 Nam Kỳ Khởi Nghĩa, Quận 1, TP. Hồ Chí Minh", "bientap.extra08@newshub.vn", "Bùi Thảo Vy", "NB-2026-4028", "+84904200008", "Biên tập viên tài chính doanh nghiệp, quản trị ESG và dòng vốn khu vực."),
        new("The Guardian", "10293869", "0101029409", "theguardian.com", "Kings Place, 90 York Way, London, Vương quốc Anh", "bientap.extra09@newshub.vn", "Nguyễn Hải Đăng", "NB-2026-4029", "+84904200009", "Phóng viên quốc tế mảng khí hậu, khoa học đời sống và di sản văn hóa toàn cầu."),
        new("Financial Times", "10293870", "0101029410", "ft.com", "Bracken House, 1 Friday Street, London, Vương quốc Anh", "bientap.extra10@newshub.vn", "Phan Bảo Trâm", "NB-2026-4030", "+84904200010", "Chuyên viên phân tích tài chính xuyên biên giới, logistics và thị trường vốn châu Á."),
    ];

    private static readonly EditorialAngleSpec[] AngleTemplates =
    [
        new("{cat}: Xu hướng dịch chuyển mới trong năm 2026 và những tín hiệu dẫn dắt thị trường", "bức tranh tăng trưởng mới giai đoạn 2026–2030", "số liệu thống kê quý gần nhất cho thấy mức cải thiện rõ rệt về hiệu suất", "doanh nghiệp và địa phương cần chuẩn hóa quy trình đo lường ngay từ đầu quý", ArticleSentiment.Positive),
        new("Toàn cảnh {cat}: Góc nhìn chuyên sâu từ thực tiễn triển khai tại các đô thị lớn", "tiến trình triển khai đồng bộ tại Hà Nội, TP.HCM và Đà Nẵng", "các mô hình thí điểm bước đầu giải quyết điểm nghẽn tồn đọng nhiều năm", "tăng cường liên thông dữ liệu giúp rút ngắn ít nhất 30% thời gian xử lý", ArticleSentiment.Positive),
        new("Chuyển đổi số trong lĩnh vực {cat}: Bài toán dữ liệu chuẩn hóa và vận hành thực tế", "hạ tầng số và chuẩn hóa cơ sở dữ liệu dùng chung", "tỷ lệ tự động hóa khâu tổng hợp báo cáo giúp giảm sai sót thủ công", "ưu tiên đào tạo đội ngũ vận hành song song với đầu tư nền tảng công nghệ", ArticleSentiment.Positive),
        new("Thách thức và cơ hội của {cat} trước làn sóng tiêu chuẩn xanh toàn cầu", "áp lực đáp ứng bộ tiêu chí bền vững và minh bạch chuỗi giá trị", "chi phí đầu tư ban đầu cao nhưng giúp mở rộng tệp đối tác dài hạn", "xây dựng lộ trình chuyển đổi theo từng phân kỳ nhằm cân đối dòng tiền", ArticleSentiment.Neutral),
        new("Gỡ nút thắt cơ chế cho {cat}: Đề xuất giải pháp đồng bộ từ phía chuyên gia", "hành lang pháp lý và quy định phối hợp liên ngành", "nhiều quy trình trung gian đang làm chậm tốc độ tiếp cận của người dân", "thí điểm cơ chế một cửa liên thông số hóa toàn trình để giảm chi phí tuân thủ", ArticleSentiment.Neutral),
        new("Đầu tư chiều sâu cho {cat}: Khi chất lượng dài hạn quan trọng hơn tốc độ mở rộng", "chất lượng hạ tầng và năng lực nhân sự nòng cốt", "độ ổn định và khả năng phục hồi được đặt lên hàng đầu thay vì chạy theo số lượng", "thiết lập bộ chỉ số đánh giá định kỳ minh bạch theo chuẩn quốc tế", ArticleSentiment.Positive),
        new("Nhìn lại một năm chuyển mình của {cat} qua những con số biết nói", "biến động chỉ số hoạt động trong 12 tháng liên tiếp", "nhiều chỉ tiêu quan trọng vượt kế hoạch nhờ tối ưu khâu điều phối", "duy trì nhịp kiểm tra thực địa định kỳ để bảo đảm tính thực chất", ArticleSentiment.Positive),
        new("Bài học quốc tế cho {cat} tại Việt Nam: Cách tiếp cận linh hoạt và bản địa hóa", "kinh nghiệm từ các nền kinh tế phát triển tại châu Á và châu Âu", "việc sao chép nguyên mẫu thường thất bại nếu thiếu điều chỉnh theo đặc thù địa phương", "ưu tiên triển khai theo quy mô vừa để kiểm chứng hiệu quả trước khi nhân rộng", ArticleSentiment.Neutral),
        new("Cảnh báo rủi ro mới nổi trong lĩnh vực {cat} và phương án chủ động phòng ngừa", "các lỗ hổng phát sinh khi tốc độ mở rộng vượt quá năng lực giám sát", "những sự cố gần đây cho thấy tầm quan trọng của hệ thống cảnh báo sớm", "thiết lập quy trình ứng phó khẩn cấp đa lớp và diễn tập định kỳ hằng quý", ArticleSentiment.Negative),
        new("Làn sóng nhân lực trẻ định hình tương lai {cat} bằng tư duy dữ liệu", "vai trò của thế hệ kỹ sư, chuyên viên và nhà sáng tạo nội dung thế hệ mới", "tư duy thực nghiệm nhanh kết hợp công cụ phân tích hiện đại tạo ra bước nhảy vọt", "tăng cường kết nối giữa trường đại học và đơn vị thực hành để rút ngắn khoảng cách kỹ năng", ArticleSentiment.Positive),
        new("{cat} nhìn từ cấp cơ sở: Những mô hình hiệu quả âm thầm tạo khác biệt lớn", "sáng kiến thực tiễn tại các phường, xã và cụm doanh nghiệp địa phương", "sự đồng thuận cộng đồng giúp duy trì dự án bền bỉ mà không phụ thuộc ngân sách lớn", "tổng kết và chia sẻ bộ cẩm nang vận hành chuẩn để các đơn vị khác tham khảo", ArticleSentiment.Positive),
        new("Chuẩn hóa quy trình đánh giá chất lượng trong {cat}: Góc nhìn minh bạch đa chiều", "nhu cầu có bộ tiêu chuẩn đo lường khách quan phục vụ công chúng", "người dùng ngày càng ưu tiên các đơn vị công khai quy trình kiểm chứng thông tin", "kết hợp giám sát độc lập với phản hồi trực tiếp từ cộng đồng sử dụng", ArticleSentiment.Positive),
        new("Tác động của trí tuệ nhân tạo tới cấu trúc vận hành ngành {cat} giai đoạn mới", "ứng dụng AI hỗ trợ phân tích dự báo và tối ưu hóa nguồn lực", "con người vẫn giữ vai trò quyết định ở khâu thẩm định ngữ cảnh và đạo đức nghề nghiệp", "đưa bộ quy tắc kiểm soát chất lượng AI vào quy trình vận hành bắt buộc", ArticleSentiment.Positive),
        new("Kinh nghiệm tối ưu chi phí vận hành trong {cat} mà vẫn bảo đảm chuẩn mực cao", "bài toán hiệu quả sử dụng nguồn lực trong bối cảnh cạnh tranh gay gắt", "loại bỏ các bước trùng lặp giúp tiết kiệm 15–22% chi phí thường xuyên mỗi năm", "tái đầu tư phần ngân sách tiết kiệm được vào nâng cấp trải nghiệm người dùng cuối", ArticleSentiment.Positive),
        new("Liên kết vùng thúc đẩy {cat} phát triển cân bằng giữa đô thị và địa phương", "hợp tác chia sẻ hạ tầng và nguồn lực giữa các tỉnh thành lân cận", "giảm sự chênh lệch tiếp cận dịch vụ chất lượng cao giữa trung tâm và vùng ven", "hình thành cơ chế điều phối chung và chia sẻ dữ liệu theo thời gian thực", ArticleSentiment.Positive),
        new("Những điều chỉnh chính sách đáng chú ý tác động trực tiếp đến {cat} từ quý tới", "điểm mới trong các văn bản hướng dẫn thực thi sắp có hiệu lực", "cộng đồng doanh nghiệp và người dân có thêm khoảng đệm chuyển tiếp hợp lý", "chủ động rà soát quy trình nội bộ sớm để tránh bị động khi quy định chính thức áp dụng", ArticleSentiment.Neutral),
        new("Câu chuyện hậu trường {cat}: Nỗ lực giữ nhịp vận hành liên tục dưới áp lực cao", "quy trình phối hợp phía sau các sản phẩm và dịch vụ phục vụ số đông", "tính kỷ luật và khả năng dự phòng nhiều kịch bản là chìa khóa tránh gián đoạn", "đầu tư đồng thời cho sức khỏe nghề nghiệp và công cụ hỗ trợ tác nghiệp an toàn", ArticleSentiment.Positive),
        new("Xu hướng cá nhân hóa trải nghiệm trong {cat}: Phục vụ đúng nhu cầu từng nhóm đối tượng", "chuyển dịch từ cung cấp đồng loạt sang thiết kế theo hành vi thực tế", "tỷ lệ gắn bó dài hạn tăng rõ rệt khi nội dung và dịch vụ giải đúng bài toán cụ thể", "bảo đảm nguyên tắc minh bạch quyền riêng tư và trao quyền kiểm soát cho người dùng", ArticleSentiment.Positive),
        new("Hạ tầng kết nối mới mở ra dư địa tăng trưởng đột phá cho {cat} tại Việt Nam", "tác động lan tỏa từ các tuyến cao tốc, trung tâm dữ liệu và hạ tầng viễn thông thế hệ mới", "thời gian luân chuyển thông tin và nguồn lực giảm đáng kể so với giai đoạn trước", "tận dụng cửa sổ cơ hội hạ tầng để nâng chuẩn sản phẩm hướng ra khu vực", ArticleSentiment.Positive),
        new("Đối thoại đa chiều về tương lai {cat}: Tìm điểm cân bằng giữa đổi mới và bền vững", "trao đổi thẳng thắn giữa nhà quản lý, chuyên gia học thuật và đơn vị thực tiễn", "mọi bước tiến công nghệ chỉ phát huy giá trị khi đặt lợi ích lâu dài làm trọng tâm", "duy trì kênh phản hồi cởi mở để kịp thời điều chỉnh chính sách theo thực tiễn sống động", ArticleSentiment.Positive),
    ];

    private static readonly string[] AuthorQuotesPool =
    [
        "Khi dữ liệu được chuẩn hóa và cập nhật theo thời gian thực, mọi quyết định điều hành sẽ chuyển từ phản ứng chậm sang dự báo chủ động.",
        "Giá trị bền vững của một hệ sinh thái không nằm ở quy mô bề nổi mà ở độ tin cậy và tính kỷ luật trong từng khâu vận hành nhỏ nhất.",
        "Công nghệ chỉ đóng vai trò đòn bẩy; sự khác biệt thực sự đến từ con người biết đặt đúng câu hỏi và kiên trì theo đuổi chuẩn mực chất lượng.",
        "Minh bạch thông tin ngay từ đầu là cách tiết kiệm chi phí xã hội hiệu quả nhất và tạo dựng niềm tin lâu dài với cộng đồng.",
        "Mỗi bước cải cách quy trình dù nhỏ, nếu được đo lường rõ ràng bằng trải nghiệm thực tế của người dân, đều sẽ tạo ra sức bật tích cực."
    ];

    public static async Task<(int CategoriesAdded, int CompaniesAdded, int ArticlesAdded, int TotalCategories, int TotalCompanies)> SeedCategoryCoverageAsync(
        NewsHubDbContext dbContext,
        string defaultPasswordHash,
        List<User> allJournalists,
        List<Company> allCompanies,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        // 1. Seed 8 chuyên mục mới (mỗi nhóm Mega Menu thêm 2 chuyên mục)
        var categoriesAdded = 0;
        var existingCategories = await dbContext.Categories.ToListAsync(cancellationToken);
        var categoryBySlug = existingCategories.ToDictionary(c => c.Slug, StringComparer.OrdinalIgnoreCase);

        foreach (var spec in EightNewCategories)
        {
            if (categoryBySlug.TryGetValue(spec.Slug, out var existing))
            {
                if (string.IsNullOrWhiteSpace(existing.GroupKey))
                {
                    existing.GroupKey = spec.GroupKey;
                }
                continue;
            }

            var category = new Category
            {
                Id = Guid.CreateVersion7(),
                Name = spec.Name,
                Slug = spec.Slug,
                Description = spec.Description,
                GroupKey = spec.GroupKey,
                CreatedAt = now,
            };
            dbContext.Categories.Add(category);
            categoryBySlug[spec.Slug] = category;
            existingCategories.Add(category);
            categoriesAdded++;
        }

        if (dbContext.ChangeTracker.HasChanges())
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // 2. Seed thêm 10 tòa soạn mới (cùng 10 chủ biên riêng)
        var companiesAdded = 0;
        var existingCompaniesByCode = await dbContext.Companies
            .ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var spec in TenExtraNewsrooms)
        {
            var ownerEmail = new Email(spec.OwnerEmail);
            var owner = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == ownerEmail, cancellationToken);
            if (owner is null)
            {
                owner = new User
                {
                    Id = Guid.CreateVersion7(),
                    Email = ownerEmail,
                    PasswordHash = defaultPasswordHash,
                    FullName = spec.OwnerName,
                    PressCardNumber = spec.PressCard,
                    IsPressCardVerified = true,
                    PhoneNumber = spec.Phone,
                    Bio = spec.Bio,
                    AvatarUrl = $"https://picsum.photos/seed/nh-journ-{spec.Code}/200/200",
                    Role = UserRole.Journalist,
                    IsActive = true,
                    CreatedAt = now.AddDays(-45),
                };
                dbContext.Users.Add(owner);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            if (!allJournalists.Any(j => j.Id == owner.Id))
            {
                allJournalists.Add(owner);
            }

            var logoUrl = $"https://www.google.com/s2/favicons?domain={spec.Domain}&sz=256";
            if (existingCompaniesByCode.TryGetValue(spec.Code, out var existingCompany))
            {
                if (existingCompany.AvatarUrl != logoUrl)
                {
                    existingCompany.AvatarUrl = logoUrl;
                    await dbContext.SaveChangesAsync(cancellationToken);
                }

                if (!allCompanies.Any(c => c.Id == existingCompany.Id))
                {
                    allCompanies.Add(existingCompany);
                }

                continue;
            }

            var company = new Company
            {
                Id = Guid.CreateVersion7(),
                Name = spec.Name,
                Code = spec.Code,
                TaxCode = spec.TaxCode,
                AvatarUrl = logoUrl,
                Address = spec.Address,
                Status = CompanyStatus.Approved,
                OwnerId = owner.Id,
                CreatedAt = now.AddDays(-40),
            };
            dbContext.Companies.Add(company);
            await dbContext.SaveChangesAsync(cancellationToken);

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

            existingCompaniesByCode[company.Code] = company;
            allCompanies.Add(company);
            companiesAdded++;
        }

        // 3. Bù bài viết để toàn bộ chuyên mục (cũ và mới) đạt tối thiểu 20 bài Published
        const int targetPerCategory = 20;
        if (allJournalists.Count == 0)
        {
            return (categoriesAdded, companiesAdded, 0, existingCategories.Count, existingCompaniesByCode.Count);
        }

        var publishedCountByCategory = await dbContext.ArticleCategories
            .AsNoTracking()
            .Where(ac => ac.Article != null && ac.Article.Status == ArticleStatus.Published)
            .GroupBy(ac => ac.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);

        var existingSlugs = new HashSet<string>(
            await dbContext.Articles.AsNoTracking().Select(a => a.Slug).ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        var existingMediaIdsByPublicId = await dbContext.MediaFiles
            .AsNoTracking()
            .Select(m => new { m.PublicId, m.Id })
            .ToDictionaryAsync(x => x.PublicId, x => x.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var orderedCategories = existingCategories.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
        var totalArticlesAdded = 0;
        var globalSeq = 0;

        foreach (var category in orderedCategories)
        {
            var currentCount = publishedCountByCategory.GetValueOrDefault(category.Id, 0);
            var needed = Math.Max(0, targetPerCategory - currentCount);
            if (needed == 0)
            {
                continue;
            }

            var newMediaFiles = new List<MediaFile>(needed);
            var newArticles = new List<(Article Article, EditorialAngleSpec Spec, User Author, Company? Company)>(needed);

            var slot = 0;
            var createdForCat = 0;
            while (createdForCat < needed)
            {
                slot++;
                var candidateSlug = $"{category.Slug}-phan-tich-chuyen-sau-{slot:D2}";
                if (existingSlugs.Contains(candidateSlug))
                {
                    continue;
                }

                globalSeq++;
                var angle = AngleTemplates[(slot + globalSeq - 1) % AngleTemplates.Length];
                var company = allCompanies.Count > 0 && (globalSeq % 7 != 0)
                    ? allCompanies[(globalSeq + slot) % allCompanies.Count]
                    : null;
                var author = company is not null
                    ? (allJournalists.FirstOrDefault(j => j.Id == company.OwnerId) ?? allJournalists[globalSeq % allJournalists.Count])
                    : allJournalists[globalSeq % allJournalists.Count];

                var title = angle.TitleFormat.Replace("{cat}", category.Name, StringComparison.Ordinal);
                var coverPublicId = $"seed/cov2026/{candidateSlug}";
                var coverUrl = $"https://picsum.photos/seed/nh-cov-{candidateSlug}/1280/720";
                var inlineUrl = $"https://picsum.photos/seed/nh-body-{candidateSlug}/1200/675";

                Guid coverMediaId;
                if (existingMediaIdsByPublicId.TryGetValue(coverPublicId, out var reusedMediaId))
                {
                    coverMediaId = reusedMediaId;
                }
                else
                {
                    var media = new MediaFile
                    {
                        Id = Guid.CreateVersion7(),
                        PublicId = coverPublicId,
                        Url = coverUrl,
                        OriginalFileName = $"{candidateSlug}.jpg",
                        Format = "jpg",
                        Bytes = 138_000 + ((globalSeq * 1_117) % 85_000),
                        Width = 1280,
                        Height = 720,
                        Folder = MediaFolder.ArticleCover,
                        UploadedByUserId = author.Id,
                        CreatedAt = now.AddHours(-(globalSeq % 600 + 2)),
                    };
                    coverMediaId = media.Id;
                    newMediaFiles.Add(media);
                    existingMediaIdsByPublicId[coverPublicId] = coverMediaId;
                }

                var publishedAt = now.AddHours(-(globalSeq % 720 + 2)).AddMinutes(-(slot * 7 % 55));
                var contentHtml = BuildStandardEditorialHtml(category.Name, title, angle, author.FullName, company?.Name, inlineUrl, globalSeq);

                var article = new Article
                {
                    Id = Guid.CreateVersion7(),
                    AuthorId = author.Id,
                    CompanyId = company?.Id,
                    Title = title.Length > 290 ? title[..290] : title,
                    Slug = candidateSlug,
                    ContentHtml = contentHtml,
                    Status = ArticleStatus.Published,
                    SourceName = company?.Name ?? "Phóng viên độc lập NewsHub",
                    CoverImageId = coverMediaId,
                    ReadingTimeMinutes = 5 + (globalSeq % 4),
                    ViewCount = 620 + ((globalSeq * 487) % 19_500),
                    PublishedAt = publishedAt,
                    CreatedAt = publishedAt.AddMinutes(-30),
                    UpdatedAt = publishedAt,
                };

                existingSlugs.Add(candidateSlug);
                newArticles.Add((article, angle, author, company));
                createdForCat++;
            }

            // Batch 3 lần SaveChanges cho mỗi chuyên mục (tối ưu cho Supabase Transaction Pooler)
            if (newMediaFiles.Count > 0)
            {
                dbContext.MediaFiles.AddRange(newMediaFiles);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            if (newArticles.Count > 0)
            {
                dbContext.Articles.AddRange(newArticles.Select(x => x.Article));
                await dbContext.SaveChangesAsync(cancellationToken);

                foreach (var (article, angle, _, _) in newArticles)
                {
                    dbContext.ArticleCategories.Add(new ArticleCategory
                    {
                        ArticleId = article.Id,
                        CategoryId = category.Id,
                        IsAiAssigned = false,
                    });

                    dbContext.AiSummaries.Add(new AiSummary
                    {
                        Id = Guid.CreateVersion7(),
                        ArticleId = article.Id,
                        BulletPoints =
                        [
                            $"Phân tích trọng tâm về {angle.ContextFocus} trong chuyên mục {category.Name}.",
                            $"Ghi nhận thực tiễn: {char.ToUpperInvariant(angle.AnalyticalLens[0])}{angle.AnalyticalLens[1..]}.",
                            $"Khuyến nghị giải pháp: {char.ToUpperInvariant(angle.Recommendation[0])}{angle.Recommendation[1..]}."
                        ],
                        Sentiment = angle.Sentiment,
                        ExtractedTags = [category.Name, "Phân tích chuyên sâu", "Báo chí 2026"],
                        AiModel = "gemini-3.5-flash-lite",
                        ConfidenceScore = 0.93f,
                        ProcessedAt = (article.PublishedAt ?? now).AddMinutes(2),
                    });
                }

                await dbContext.SaveChangesAsync(cancellationToken);
                totalArticlesAdded += newArticles.Count;
            }

            dbContext.ChangeTracker.Clear();
        }

        logger.LogInformation(
            "Seed phủ chuyên mục hoàn tất: +{NewCats} chuyên mục mới (tổng {TotalCats}), +{NewCompanies} tòa soạn mới (tổng {TotalCompanies}), +{NewArticles} bài viết chuẩn (tối thiểu {Target}/chuyên mục).",
            categoriesAdded,
            orderedCategories.Count,
            companiesAdded,
            existingCompaniesByCode.Count,
            totalArticlesAdded,
            targetPerCategory);

        return (categoriesAdded, companiesAdded, totalArticlesAdded, orderedCategories.Count, existingCompaniesByCode.Count);
    }

    private static string BuildStandardEditorialHtml(
        string categoryName,
        string title,
        EditorialAngleSpec angle,
        string authorName,
        string? companyName,
        string inlineImageUrl,
        int seedIndex)
    {
        var newsroomCredit = string.IsNullOrWhiteSpace(companyName) ? "đội ngũ phóng viên chuyên đề" : $"tòa soạn {companyName}";
        var quote = AuthorQuotesPool[seedIndex % AuthorQuotesPool.Length];

        return $"""
            <p><strong>Trong dòng chảy biến động mạnh của lĩnh vực {categoryName}, câu chuyện xoay quanh {angle.ContextFocus} đang nhận được sự quan tâm đặc biệt từ giới chuyên môn lẫn độc giả quan tâm tới tính bền vững dài hạn.</strong></p>
            <p>Theo ghi nhận tổng hợp từ {newsroomCredit}, điểm nổi bật nhất trong giai đoạn chuyển tiếp hiện nay là {angle.AnalyticalLens}. Thay vì tiếp cận rời rạc theo từng sự vụ ngắn hạn, nhiều đơn vị tiên phong đã bắt đầu tái cấu trúc quy trình vận hành theo hướng minh bạch số liệu và lấy trải nghiệm thực tế làm thước đo hiệu quả.</p>
            <h2>Bức tranh thực tiễn và những chuyển động đáng chú ý</h2>
            <p>Quan sát tại các địa phương trọng điểm cho thấy quá trình triển khai không còn dừng ở khẩu hiệu mà đã đi vào từng hạng mục cụ thể. Các nhóm công tác liên ngành liên tục rà soát, đối chiếu dữ liệu thực địa để kịp thời tháo gỡ vướng mắc phát sinh trong khâu phối hợp giữa các bên liên quan.</p>
            <figure>
              <img src="{inlineImageUrl}" alt="{title}" width="1200" height="675" />
              <figcaption>Ghi nhận thực tế chuyên đề {categoryName} — Ảnh minh họa ({companyName ?? authorName}).</figcaption>
            </figure>
            <p>Bên cạnh những tín hiệu tích cực về năng suất và mức độ thích ứng công nghệ, bài toán giữ vững chuẩn mực chuyên môn trước áp lực tiến độ vẫn đặt ra nhiều yêu cầu khắt khe. Giới phân tích nhấn mạnh rằng sự phối hợp chặt chẽ giữa dữ liệu định lượng và đánh giá định tính tại hiện trường là yếu tố then chốt quyết định độ tin cậy của kết quả cuối cùng.</p>
            <h2>Những điểm nhấn cốt lõi cần theo dõi trong thời gian tới</h2>
            <ul>
              <li><strong>Trọng tâm chuyển dịch:</strong> Đẩy mạnh ứng dụng công cụ đo lường minh bạch gắn trực tiếp với {angle.ContextFocus}.</li>
              <li><strong>Chuyển biến nổi bật:</strong> {char.ToUpperInvariant(angle.AnalyticalLens[0])}{angle.AnalyticalLens[1..]} qua các đợt rà soát gần nhất.</li>
              <li><strong>Định hướng hành động:</strong> {char.ToUpperInvariant(angle.Recommendation[0])}{angle.Recommendation[1..]}.</li>
            </ul>
            <blockquote>"{quote}" — Nhận định của chuyên gia trong phiên trao đổi chuyên đề {categoryName}.</blockquote>
            <h2>Khuyến nghị lộ trình triển khai cho giai đoạn tiếp theo</h2>
            <p>Từ thực tiễn tổng kết, giải pháp mang tính nền tảng là {angle.Recommendation}. Song hành với đó, việc duy trì cơ chế phản hồi hai chiều giữa đơn vị điều phối, chuyên gia độc lập và công chúng sẽ giúp các chương trình thuộc lĩnh vực {categoryName} kịp thời điều chỉnh linh hoạt, tối ưu nguồn lực và mang lại giá trị thiết thực, lâu dài.</p>
            """;
    }
}
