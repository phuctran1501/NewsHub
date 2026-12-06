namespace NewsHub.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using NewsHub.Application.Common.Helpers;
using NewsHub.Domain.Common;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;

/// <summary>
/// Seed bổ sung 16 bài viết tiêu điểm nội dung dài (có ảnh bìa + ảnh minh họa trực quan trong thân bài,
/// 32 ảnh Unsplash hoàn toàn khác nhau không trùng lặp), 14 thẻ dòng sự kiện nổi bật và đồng bộ AI Summary
/// phục vụ kiểm thử trọn bộ tính năng Tags (NH-FEAT-12 & NH-UI-11).
/// </summary>
internal static class EventTagSpotlightSeedExtensions
{
    private sealed record SpotlightTagArticleSpec(
        string Slug,
        string Title,
        string CategorySlug,
        int AuthorIdx,
        int? CompanyIdx,
        long Views,
        int MinutesAgo,
        string CoverUrl,
        string InlineImageUrl,
        string InlineCaption,
        string[] ManualTags,
        string[] AiExtractedTags,
        ArticleSentiment Sentiment,
        string[] AiBulletPoints,
        string LeadParagraph,
        string Section1Heading,
        string Section1Body,
        string QuoteText,
        string QuoteAuthor,
        string Section2Heading,
        string Section2Body,
        string[] KeyDataPoints,
        string ClosingParagraph);

    // 32 URL Unsplash hoàn toàn mới (16 Cover + 16 Inline), không trùng nhau và không trùng với ảnh đã seed trước đó.
    private static readonly SpotlightTagArticleSpec[] SpotlightSpecs =
    [
        new(
            Slug: "affcup-2026-tuyen-viet-nam-but-toc-chien-thuat-pressing-tam-cao",
            Title: "AFF Cup 2026: Tuyển Việt Nam bứt tốc với sơ đồ pressing tầm cao trước thềm bán kết",
            CategorySlug: "the-thao",
            AuthorIdx: 0,
            CompanyIdx: 4,
            Views: 14820,
            MinutesAgo: 18,
            CoverUrl: "https://images.unsplash.com/photo-1579952363873-27f3bade9f55?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1518091043644-c1d4457512c6?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Khán đài phủ kín sắc đỏ trong buổi tập mở trước lượt trận quyết định tại giải vô địch Đông Nam Á.",
            ManualTags: ["AFFCup 2026", "Bóng đá Việt Nam", "Thể thao khu vực"],
            AiExtractedTags: ["AFFCup 2026", "Chiến thuật bóng đá"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Đội tuyển Việt Nam nâng cường độ pressing tầm cao lên trung bình 11,4 pha đoạt bóng/trận ở 1/3 sân đối phương.",
                "Tuyến giữa trẻ hóa với bộ ba tiền vệ cơ động giúp chuyển trạng thái tấn công chỉ trong 4,8 giây.",
                "Ban huấn luyện triển khai phân tích dữ liệu GPS theo thời gian thực để kiểm soát tải vận động cầu thủ."
            ],
            LeadParagraph: "Trước thềm vòng bán kết AFF Cup 2026, đội tuyển Việt Nam đang cho thấy diện mạo hoàn toàn mới với lối chơi pressing tầm cao giàu tốc độ, kỷ luật cự ly đội hình chặt chẽ và khả năng chuyển trạng thái sắc bén chỉ sau ba nhịp chạm bóng.",
            Section1Heading: "Tái cấu trúc tuyến giữa và bài toán kiểm soát nhịp độ",
            Section1Body: "Khác với cách tiếp cận phòng ngự phản công lùi sâu ở các kỳ giải trước, ban huấn luyện năm nay mạnh dạn đẩy cao khối đội hình thêm trung bình 12 mét. Các tiền vệ trung tâm được yêu cầu giữ trục dọc linh hoạt, sẵn sàng áp sát ngay khi đối phương nhận bóng quay lưng ở hành lang biên. Nhờ nền tảng thể lực được tích lũy kỹ qua hai đợt tập huấn chuyên sâu, các cầu thủ duy trì được nhịp độ cao suốt 75 phút thi đấu mà không suy giảm độ chính xác trong các đường chuyền xuyên tuyến.",
            QuoteText: "Pressing tầm cao không có nghĩa là chạy theo bóng một cách cảm tính. Điều quan trọng nhất là toàn bộ 11 vị trí cùng đọc một tín hiệu kích hoạt để bịt kín mọi góc chuyền thoát áp lực của đối thủ.",
            QuoteAuthor: "HLV trưởng đội tuyển chia sẻ trong buổi họp báo trước trận",
            Section2Heading: "Dữ liệu thể thao hiện đại hỗ trợ từng quyết định thay người",
            Section2Body: "Một điểm sáng ít được chú ý nhưng mang tính nền tảng tại giải đấu năm nay là việc đội ngũ phân tích kỹ thuật ứng dụng hệ thống cảm biến GPS gắn áo tập kết hợp camera đa góc. Mọi chỉ số về quãng đường bứt tốc cường độ cao (sprint distance), nhịp tim phục hồi và bản đồ nhiệt di chuyển đều được cập nhật trực tiếp xuống khu vực kỹ thuật, giúp ban huấn luyện xoay tua nhân sự hợp lý giữa mật độ thi đấu dày đặc 3 ngày một trận.",
            KeyDataPoints:
            [
                "Tỷ lệ thu hồi bóng thành công ở phần sân đối phương tăng 28% so với vòng bảng hai năm trước.",
                "Trung bình mỗi trận tạo ra 6,2 cơ hội dứt điểm rõ rệt trong vòng cấm (xG đạt 2,15/trận).",
                "Số pha phạm lỗi chiến thuật không cần thiết quanh khu vực 16m50 giảm xuống mức thấp nhất giải."
            ],
            ClosingParagraph: "Với tinh thần hưng phấn, lực lượng đồng đều ở cả ba tuyến cùng sự cổ vũ cuồng nhiệt của hàng vạn khán giả nhà, tuyển Việt Nam đang nắm trong tay lợi thế lớn để hướng tới mục tiêu tái lập đỉnh cao Đông Nam Á tại AFF Cup 2026."
        ),
        new(
            Slug: "bao-so-3-kich-hoat-he-thong-canh-bao-som-va-so-tan-ven-bien",
            Title: "Bão số 3 áp sát Biển Đông: Kích hoạt kịch bản cảnh báo sớm đa tầng và sơ tán dân ven biển",
            CategorySlug: "thoi-su",
            AuthorIdx: 2,
            CompanyIdx: 0,
            Views: 13240,
            MinutesAgo: 42,
            CoverUrl: "https://images.unsplash.com/photo-1527482797697-8795b05a13fe?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1504608524841-42fe6f032b4b?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Hệ thống radar khí tượng theo dõi sát hoàn lưu bão và dải mây đối lưu mạnh trên khu vực ven biển.",
            ManualTags: ["Bão số 3", "An sinh xã hội", "Đô thị thông minh"],
            AiExtractedTags: ["Bão số 3", "Phòng chống thiên tai"],
            Sentiment: ArticleSentiment.Negative,
            AiBulletPoints:
            [
                "Các tỉnh ven biển Bắc Bộ và Bắc Trung Bộ kích hoạt lệnh cấm biển, đưa hơn 42.000 tàu thuyền vào nơi neo đậu an toàn.",
                "Bản đồ ngập lụt theo thời gian thực được phát qua ứng dụng cảnh báo thiên tai và tin nhắn SMS tới từng hộ dân vùng trũng.",
                "Lực lượng xung kích cơ sở chuẩn bị đầy đủ nhu yếu phẩm, máy phát điện dự phòng và trạm y tế dã chiến."
            ],
            LeadParagraph: "Trước diễn biến phức tạp của bão số 3 với hoàn lưu rộng và nguy cơ gây mưa lớn kéo dài, Ban Chỉ đạo Quốc gia về Phòng chống thiên tai đã yêu cầu các địa phương ven biển kích hoạt kịch bản ứng phó cấp độ cao nhất, đặt an toàn tính mạng người dân lên hàng đầu.",
            Section1Heading: "Cảnh báo sớm dựa trên dữ liệu vệ tinh và radar thời gian thực",
            Section1Body: "Khác với quy trình thông báo một chiều trước đây, đợt ứng phó bão số 3 năm nay ghi nhận sự phối hợp chặt chẽ giữa trung tâm dự báo khí tượng, mạng lưới trạm đo mưa tự động và nền tảng bản đồ số cấp xã. Cứ mỗi 30 phút, dữ liệu hướng di chuyển, áp suất tâm bão và nguy cơ sạt lở đất ở các huyện miền núi phía Bắc được cập nhật trực quan theo từng tọa độ dân cư, giúp chính quyền cơ sở khoanh vùng chính xác những điểm xung yếu cần di dời ngay trước khi gió mạnh đổ bộ.",
            QuoteText: "Chúng tôi không chờ nước dâng mới sơ tán. Mọi hộ dân sống tại khu vực ven đê xung yếu, lồng bè nuôi trồng thủy sản và vùng có vết nứt sườn đồi đều được vận động di chuyển đến trường học kiên cố từ chiều nay.",
            QuoteAuthor: "Đại diện Ban Chỉ huy Phòng chống thiên tai tỉnh ven biển khẳng định",
            Section2Heading: "Bảo vệ hạ tầng điện lực, viễn thông và chuỗi cung ứng thiết yếu",
            Section2Body: "Song song với công tác di dời dân, các doanh nghiệp điện lực và nhà mạng viễn thông đã huy động hàng nghìn kỹ sư túc trực 24/24, gia cố cột ăng-ten, điều động xe phát sóng lưu động và máy phát điện dự phòng cho các bệnh viện tuyến huyện. Hệ thống siêu thị và chợ đầu mối cũng tăng lượng dự trữ thực phẩm khô, nước uống đóng chai thêm 40% nhằm giữ ổn định giá cả trong và sau bão.",
            KeyDataPoints:
            [
                "100% tàu cá hoạt động xa bờ đã nhận tín hiệu hướng dẫn thoát khỏi vùng nguy hiểm trong 12 giờ qua.",
                "Hơn 180 điểm trường học và nhà văn hóa được trưng dụng làm nơi tránh trú an toàn có điện và nước sạch.",
                "Đường dây nóng cứu hộ hoạt động song song qua tổng đài 112 và ứng dụng bản đồ cộng đồng."
            ],
            ClosingParagraph: "Cơ quan khí tượng khuyến cáo người dân tuyệt đối không chủ quan sau khi tâm bão đi qua, bởi hoàn lưu sau bão thường kéo theo mưa cực đoan gây lũ quét cục bộ tại các khu vực trung du và miền núi."
        ),
        new(
            Slug: "tri-tue-nhan-tao-tao-sinh-trong-toa-soan-so-chuan-muc-moi-2026",
            Title: "Trí tuệ nhân tạo tạo sinh trong tòa soạn số: Ranh giới minh bạch giữa công cụ hỗ trợ và đạo đức báo chí",
            CategorySlug: "tri-tue-nhan-tao",
            AuthorIdx: 0,
            CompanyIdx: 3,
            Views: 11950,
            MinutesAgo: 75,
            CoverUrl: "https://images.unsplash.com/photo-1676299081847-824916de030a?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1531746790731-6c087fecd65a?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "AI đóng vai trò trợ lý tổng hợp dữ liệu, tóm tắt ý chính và kiểm tra ngữ nghĩa dưới sự kiểm duyệt của biên tập viên.",
            ManualTags: ["Trí tuệ nhân tạo", "Chuyển đổi số", "Kinh tế số"],
            AiExtractedTags: ["Trí tuệ nhân tạo", "Báo chí số"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Hơn 65% tòa soạn lớn tại châu Á đã ban hành bộ quy tắc đạo đức sử dụng AI theo nguyên tắc Human-in-the-loop.",
                "AI giúp giảm 45% thời gian gỡ băng phỏng vấn, tóm tắt hồ sơ dài và gắn thẻ sự kiện tự động.",
                "Tính minh bạch — gắn nhãn rõ ràng phần nội dung do AI hỗ trợ — là chìa khóa giữ niềm tin độc giả."
            ],
            LeadParagraph: "Sự bùng nổ của các mô hình ngôn ngữ lớn đang tái định hình quy trình sản xuất tin tức toàn cầu. Tuy nhiên, bài học lớn nhất của năm 2026 không nằm ở việc tự động hóa viết bài, mà ở cách các tòa soạn xây dựng rào chắn kiểm chứng để bảo vệ uy tín báo chí.",
            Section1Heading: "Nguyên tắc Human-in-the-loop: Con người luôn chịu trách nhiệm cuối cùng",
            Section1Body: "Tại các cơ quan báo chí tiên phong chuyển đổi số, trí tuệ nhân tạo không bao giờ được phép tự xuất bản bài viết khi chưa qua khâu thẩm định của biên tập viên. Thay vào đó, AI phát huy giá trị cao nhất ở những tác vụ nặng về dữ liệu: bóc tách hàng trăm trang báo cáo tài chính, gợi ý chuyên mục và thẻ dòng sự kiện, tạo bản tóm tắt 3 gạch đầu dòng cho độc giả bận rộn và xây dựng chỉ mục tìm kiếm ngữ nghĩa bằng vector.",
            QuoteText: "Công nghệ có thể tổng hợp dữ liệu trong ba giây, nhưng chỉ phóng viên hiện trường mới kiểm chứng được bối cảnh, lắng nghe cảm xúc nhân vật và chịu trách nhiệm đạo đức trước xã hội.",
            QuoteAuthor: "Tổng biên tập một tòa soạn điện tử hàng đầu nhấn mạnh tại diễn đàn báo chí số",
            Section2Heading: "Minh bạch hóa trải nghiệm độc giả bằng giao diện tách bạch",
            Section2Body: "Nghiên cứu hành vi đọc báo cho thấy độc giả hoàn toàn đón nhận các tiện ích như tóm tắt AI hay tìm kiếm theo câu hỏi tự nhiên, miễn là sản phẩm công khai rõ ràng đâu là văn bản nguyên gốc của phóng viên và đâu là phần do hệ thống AI tổng hợp. Việc gắn nhãn sắc thái cảm xúc, trích xuất thẻ chủ đề liên quan và cung cấp nút phản hồi sai sót đang trở thành tiêu chuẩn UX mới của báo chí hiện đại.",
            KeyDataPoints:
            [
                "Thời gian xử lý hậu kỳ tin bài giảm trung bình 38% nhờ hệ thống gợi ý thẻ và tóm tắt bất đồng bộ.",
                "Tỷ lệ độc giả ở lại đọc thêm bài liên quan tăng 24% khi áp dụng tìm kiếm ngữ nghĩa pgvector.",
                "100% quy trình biên tập yêu cầu lưu vết lịch sử chỉnh sửa và xác thực nguồn tin gốc."
            ],
            ClosingParagraph: "Trong cuộc đua giữ chân độc giả giữa biển thông tin nhiễu loạn, AI không thay thế nhà báo — chính những nhà báo biết làm chủ công cụ AI một cách kỷ luật và minh bạch sẽ định nghĩa chuẩn mực báo chí thập kỷ mới."
        ),
        new(
            Slug: "ban-dan-viet-nam-lan-song-dau-tu-trung-tam-thiet-ke-vi-mach",
            Title: "Bán dẫn Việt Nam bước vào chu kỳ mới: Cuộc đua xây dựng trung tâm thiết kế vi mạch và đóng gói tiên tiến",
            CategorySlug: "ban-dan-vi-mach",
            AuthorIdx: 1,
            CompanyIdx: 1,
            Views: 10840,
            MinutesAgo: 130,
            CoverUrl: "https://images.unsplash.com/photo-1555664424-778a1e5e1b48?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1581092160607-ee22621dd758?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Kỹ sư kiểm thử vi mạch tại phòng sạch đạt chuẩn quốc tế trong khu công nghệ cao.",
            ManualTags: ["Bán dẫn Việt Nam", "Kinh tế số", "Giáo dục đại học"],
            AiExtractedTags: ["Bán dẫn Việt Nam", "Công nghiệp công nghệ cao"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Nhiều tập đoàn thiết kế chip toàn cầu mở rộng văn phòng R&D tại Hà Nội, Đà Nẵng và TP.HCM.",
                "Liên minh 20 trường đại học kỹ thuật cập nhật giáo trình thiết kế vi mạch EDA và phòng lab mô phỏng chuẩn công nghiệp.",
                "Phân khúc kiểm thử và đóng gói tiên tiến (ATP) đang là cửa ngõ thực tế nhất để doanh nghiệp nội tham gia chuỗi cung ứng."
            ],
            LeadParagraph: "Không còn dừng lại ở những bản ghi nhớ hợp tác, hệ sinh thái bán dẫn Việt Nam đang chuyển mạnh sang giai đoạn thực thi với hàng loạt trung tâm thiết kế vi mạch (IC Design), dây chuyền đóng gói kiểm thử tiên tiến và chương trình đào tạo 50.000 kỹ sư đến năm 2030.",
            Section1Heading: "Chọn đúng mắt xích giá trị cao thay vì chạy theo nhà máy đúc trăm tỷ USD",
            Section1Body: "Các chuyên gia công nghiệp đánh giá chiến lược tập trung vào khâu thiết kế vi mạch (Front-end/Back-end) và đóng gói kiểm thử tiên tiến (ATP) là bước đi tỉnh táo, phù hợp với nguồn lực tài chính và lợi thế đội ngũ kỹ sư toán – tin đông đảo của Việt Nam. Chỉ riêng trong 12 tháng qua, số lượng kỹ sư thiết kế chip làm việc tại Đà Nẵng và TP.HCM đã tăng hơn 35%, tham gia trực tiếp vào các dự án chip nguồn, vi điều khiển ô tô và chip AI biên (Edge AI).",
            QuoteText: "Nút thắt lớn nhất của ngành bán dẫn không phải là đất đai hay ưu đãi thuế, mà là đội ngũ kỹ sư có thể đọc hiểu chuẩn thiết kế quốc tế và vận hành thành thạo bộ công cụ EDA ngay khi ra trường.",
            QuoteAuthor: "Giám đốc Trung tâm Nghiên cứu Vi mạch chia sẻ",
            Section2Heading: "Mô hình phòng lab dùng chung giữa Nhà nước – Đại học – Doanh nghiệp",
            Section2Body: "Chi phí bản quyền phần mềm thiết kế vi mạch và thiết bị đo kiểm chuyên dụng lên tới hàng triệu USD là rào cản quá lớn với từng trường đại học đơn lẻ. Việc triển khai các phòng thí nghiệm bán dẫn dùng chung đặt tại khu công nghệ cao, kết hợp học bổng thực tập có lương từ doanh nghiệp FDI đang rút ngắn khoảng cách đào tạo từ 2 năm xuống còn 6 tháng.",
            KeyDataPoints:
            [
                "Mục tiêu đào tạo tối thiểu 50.000 kỹ sư và chuyên gia bán dẫn trên toàn chuỗi giá trị.",
                "Kim ngạch xuất khẩu linh kiện điện tử và vi mạch tiếp tục duy trì đà tăng trưởng hai chữ số.",
                "Chính sách ưu đãi điện sạch và cơ chế một cửa hải quan giúp giảm 18% chi phí vận hành phòng sạch."
            ],
            ClosingParagraph: "Nếu duy trì được tốc độ hoàn thiện hạ tầng năng lượng ổn định cùng chất lượng nhân lực thực chiến, Việt Nam hoàn toàn có cơ hội trở thành mắt xích chiến lược không thể thiếu trên bản đồ bán dẫn châu Á."
        ),
        new(
            Slug: "giao-thong-xanh-va-bai-toan-ha-tang-tram-sac-tai-do-thi-lon",
            Title: "Giao thông xanh bùng nổ: Giải bài toán quy hoạch trạm sạc nhanh và lưới điện đô thị thông minh",
            CategorySlug: "do-thi-thong-minh",
            AuthorIdx: 2,
            CompanyIdx: 2,
            Views: 9640,
            MinutesAgo: 210,
            CoverUrl: "https://images.unsplash.com/photo-1593941707874-ef25b8b4a92b?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1558981806-ec527fa84c39?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Trạm sạc nhanh kết hợp năng lượng mặt trời mái che giúp giảm tải áp lực lưới điện giờ cao điểm.",
            ManualTags: ["Giao thông xanh", "Đô thị thông minh", "Năng lượng tái tạo"],
            AiExtractedTags: ["Giao thông xanh", "Xe điện đô thị"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Tỷ lệ xe buýt điện và taxi điện tại Hà Nội, TP.HCM tăng gấp đôi chỉ trong vòng 18 tháng.",
                "Mô hình trạm sạc tích hợp pin lưu trữ (BESS) và điện mặt trời giúp cân bằng phụ tải lưới điện giờ cao điểm.",
                "Chuẩn hóa cổng sạc dùng chung và tiêu chuẩn phòng cháy chữa cháy tầng hầm chung cư đang được đẩy nhanh."
            ],
            LeadParagraph: "Sự phổ biến nhanh chóng của xe máy điện, ô tô điện và hệ thống xe buýt không phát thải đang thay đổi rõ rệt bức tranh không khí đô thị. Đi kèm với đà tăng trưởng này là yêu cầu cấp bách về quy hoạch hạ tầng trạm sạc an toàn, thông minh và dùng chung.",
            Section1Heading: "Từ nỗi lo thiếu trụ sạc đến giải pháp pin lưu trữ thông minh",
            Section1Body: "Tại các quận trung tâm có mật độ dân cư cao, việc lắp đặt hàng loạt trụ sạc siêu nhanh công suất 150–300 kW đặt ra thách thức không nhỏ cho trạm biến áp hiện hữu. Để giải quyết tận gốc, nhiều nhà đầu tư hạ tầng đã triển khai mô hình trạm sạc tích hợp hệ thống pin lưu trữ năng lượng (BESS): sạc tích điện vào khung giờ thấp điểm ban đêm và xả bổ trợ cho xe điện vào giờ cao điểm ban ngày, vừa giảm chi phí điện vừa tránh quá tải lưới cục bộ.",
            QuoteText: "Hạ tầng sạc cần đi trước tốc độ tăng trưởng phương tiện ít nhất một bước. Khi người dân có thể sạc đầy pin trong thời gian uống một ly cà phê tại bất kỳ bãi đỗ công cộng nào, quá trình chuyển đổi xanh sẽ diễn ra tự nhiên.",
            QuoteAuthor: "Chuyên gia quy hoạch giao thông đô thị nhận định",
            Section2Heading: "Tiêu chuẩn an toàn tầng hầm và dữ liệu mở tìm trụ sạc trống",
            Section2Body: "Bên cạnh trạm sạc công cộng ngoài trời, các khu chung cư mới đang áp dụng bộ tiêu chuẩn kỹ thuật riêng về cảm biến nhiệt hồng ngoại, vách ngăn chống cháy lan và hệ thống ngắt điện tự động cho khu vực sạc xe điện. Đồng thời, việc mở API chia sẻ trạng thái trụ sạc trống theo thời gian thực lên bản đồ giao thông thành phố giúp tài xế tiết kiệm đáng kể thời gian tìm kiếm.",
            KeyDataPoints:
            [
                "Mỗi tuyến xe buýt điện vận hành giúp cắt giảm trung bình 58 tấn CO2 phát thải mỗi năm.",
                "Hơn 70% bãi đỗ xe công cộng mới quy hoạch bắt buộc dành tối thiểu 15% vị trí lắp trụ sạc điện.",
                "Ứng dụng thanh toán liên thông cho phép quét mã QR sạc xe không cần cài nhiều app riêng lẻ."
            ],
            ClosingParagraph: "Khi hạ tầng năng lượng, tiêu chuẩn an toàn và chính sách khuyến khích người dân đồng bộ, giao thông xanh sẽ không còn là khẩu hiệu mà trở thành chuẩn mực sống bền vững của các đô thị Việt Nam."
        ),
        new(
            Slug: "an-ninh-mang-chong-lua-dao-deepfake-va-bao-ve-tai-khoan-so",
            Title: "An ninh mạng trước làn sóng lừa đảo Deepfake: Làm thế nào để bảo vệ tài khoản ngân hàng và định danh số?",
            CategorySlug: "an-ninh-mang",
            AuthorIdx: 0,
            CompanyIdx: 3,
            Views: 11210,
            MinutesAgo: 310,
            CoverUrl: "https://images.unsplash.com/photo-1563206767-5b18f218e8de?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1526374870839-e155464bb9b2?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Trung tâm điều hành an ninh mạng (SOC) giám sát các mẫu tấn công giả mạo giọng nói và video thời gian thực.",
            ManualTags: ["An ninh mạng", "Trí tuệ nhân tạo", "Kinh tế số"],
            AiExtractedTags: ["An ninh mạng", "Phòng chống lừa đảo"],
            Sentiment: ArticleSentiment.Mixed,
            AiBulletPoints:
            [
                "Các nhóm tội phạm mạng sử dụng AI sao chép giọng nói chỉ từ 5 giây ghi âm và gọi video Deepfake mạo danh người thân.",
                "Xác thực sinh trắc học chống giả mạo (Liveness Detection) kết hợp Passkey đang trở thành lớp khiên bắt buộc của ngân hàng.",
                "Người dùng cần duy trì thói quen xác nhận chéo qua kênh độc lập trước mọi giao dịch chuyển tiền khẩn cấp."
            ],
            LeadParagraph: "Cùng với sự phổ cập của trí tuệ nhân tạo tạo sinh, các kịch bản lừa đảo trực tuyến đã nâng cấp lên mức độ tinh vi chưa từng có: giả mạo giọng nói, khuôn mặt theo thời gian thực qua cuộc gọi video khiến ngay cả những người am hiểu công nghệ cũng có thể sập bẫy.",
            Section1Heading: "Giải mã cơ chế tấn công Deepfake thời gian thực",
            Section1Body: "Chỉ cần thu thập vài đoạn video công khai trên mạng xã hội hoặc một cuộc gọi thăm dò ngắn kéo dài 5–10 giây, kẻ gian có thể tạo ra mô hình giọng nói giống hệt nạn nhân. Chúng kết hợp kịch bản tạo áp lực tâm lý khẩn cấp — như tai nạn giao thông, khóa tài khoản ngân hàng hoặc yêu cầu chuyển tiền gấp — nhằm triệt tiêu thời gian suy xét của người nghe.",
            QuoteText: "Không có hệ thống bảo mật nào mạnh hơn sự tỉnh táo của người dùng ở bước xác nhận cuối cùng. Quy tắc vàng là luôn tắt máy và gọi lại trực tiếp qua số điện thoại quen thuộc khi nhận yêu cầu chuyển tiền bất thường.",
            QuoteAuthor: "Chuyên gia giám sát an ninh mạng cảnh báo",
            Section2Heading: "Lớp phòng thủ công nghệ: Passkey và phát hiện sinh trắc học 3D",
            Section2Body: "Ở phía các tổ chức tài chính và nền tảng số, cuộc chạy đua phòng thủ đang tập trung vào công nghệ phát hiện thực thể sống (3D Liveness Detection) để chặn ảnh tĩnh, mặt nạ hoặc luồng video giả mạo tiêm qua camera ảo. Song song đó, chuẩn đăng nhập không mật khẩu Passkey (FIDO2) gắn chặt với phần cứng thiết bị giúp vô hiệu hóa hoàn toàn các trang web giả mạo đánh cắp mã OTP.",
            KeyDataPoints:
            [
                "Cơ chế xác thực sinh trắc học với giao dịch giá trị cao giúp giảm hơn 52% số vụ chiếm đoạt tài khoản thành công.",
                "Cảnh báo số tài khoản nằm trong danh sách nghi ngờ lừa đảo ngay trên màn hình chuyển khoản giúp chặn kịp thời hàng nghìn giao dịch.",
                "Tuyệt đối không cài đặt tệp APK ngoài kho ứng dụng chính thức và không cấp quyền Trợ năng (Accessibility) cho app lạ."
            ],
            ClosingParagraph: "An ninh mạng trong kỷ nguyên AI là bài toán kết hợp giữa công nghệ xác thực hiện đại và kỹ năng số cơ bản của mỗi công dân khi tham gia không gian mạng."
        ),
        new(
            Slug: "chuyen-doi-so-hanh-chinh-cong-cat-giam-50-phan-tram-thoi-gian-ho-so",
            Title: "Chuyển đổi số hành chính công: Khi dữ liệu liên thông giúp cắt giảm hơn 50% thời gian giải quyết thủ tục",
            CategorySlug: "cai-cach-hanh-chinh",
            AuthorIdx: 2,
            CompanyIdx: 0,
            Views: 8420,
            MinutesAgo: 420,
            CoverUrl: "https://images.unsplash.com/photo-1521737604893-d14cc237f11d?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1553877522-43269d4ea984?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Người dân tra cứu tiến độ xử lý hồ sơ trực tuyến và nhận kết quả điện tử mà không cần nộp lại giấy tờ trùng lặp.",
            ManualTags: ["Chuyển đổi số", "Đô thị thông minh", "An sinh xã hội"],
            AiExtractedTags: ["Chuyển đổi số", "Dịch vụ công trực tuyến"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Nguyên tắc 'khai báo một lần' cho phép tái sử dụng dữ liệu dân cư, hộ tịch và bảo hiểm đã số hóa.",
                "Hơn 82% thủ tục hành chính thiết yếu của người dân và doanh nghiệp đã xử lý trực tuyến toàn trình.",
                "Đánh giá mức độ hài lòng theo thời gian thực giúp tăng tính minh bạch và trách nhiệm giải trình của cơ quan công quyền."
            ],
            LeadParagraph: "Việc kết nối đồng bộ Cơ sở dữ liệu quốc gia về dân cư với các cổng dịch vụ công địa phương đang tạo ra bước ngoặt thực chất: người dân không còn phải mang hàng xấp bản sao công chứng đi qua nhiều cửa để hoàn tất các thủ tục thiết yếu.",
            Section1Heading: "Triệt tiêu cảnh 'xin xác nhận của cơ quan này để nộp cho cơ quan khác'",
            Section1Body: "Trước đây, một thủ tục liên thông như đăng ký khai sinh, cấp thẻ bảo hiểm y tế và đăng ký thường trú cho trẻ nhỏ có thể tiêu tốn cả tuần đi lại. Nay với cơ chế liên thông điện tử toàn trình, cha mẹ chỉ cần thao tác một lần duy nhất trên cổng dịch vụ công hoặc ứng dụng định danh điện tử; dữ liệu tự động luân chuyển giữa tư pháp, công an và bảo hiểm xã hội trong vòng 48 giờ làm việc.",
            QuoteText: "Thước đo thành công của cải cách hành chính không phải là số lượng phần mềm đã mua, mà là số lần người dân phải xếp hàng và số tờ giấy đã được loại bỏ khỏi bộ hồ sơ.",
            QuoteAuthor: "Đại diện Sở Thông tin và Truyền thông chia sẻ",
            Section2Heading: "Hỗ trợ nhóm yếu thế để không ai bị bỏ lại phía sau",
            Section2Body: "Song song với kênh trực tuyến, các tổ công nghệ số cộng đồng tại khu phố và bộ phận một cửa thân thiện vẫn duy trì đội ngũ hướng dẫn trực tiếp cho người cao tuổi, người chưa quen thao tác điện thoại thông minh. Mỗi hồ sơ đều có mã QR theo dõi từng bước xử lý, hạn chế tối đa tình trạng trễ hẹn không rõ lý do.",
            KeyDataPoints:
            [
                "Thời gian xử lý trung bình đối với nhóm thủ tục đăng ký kinh doanh giảm từ 5 ngày xuống còn 1,5 ngày.",
                "Tỷ lệ thanh toán phí, lệ phí không dùng tiền mặt trên cổng dịch vụ công vượt mốc 90%.",
                "Hệ thống tự động cảnh báo sớm hồ sơ sắp quá hạn tới lãnh đạo đơn vị trước 24 giờ."
            ],
            ClosingParagraph: "Dữ liệu sạch, liên thông và lấy trải nghiệm người dân làm trung tâm đang biến chính quyền số từ mục tiêu trên giấy thành tiện ích hiện hữu mỗi ngày."
        ),
        new(
            Slug: "nang-luong-tai-tao-va-co-che-mua-ban-dien-truc-tiep-dppa",
            Title: "Năng lượng tái tạo tăng tốc nhờ cơ chế mua bán điện trực tiếp DPPA: Cú hích cho xuất khẩu xanh",
            CategorySlug: "kinh-te",
            AuthorIdx: 1,
            CompanyIdx: 1,
            Views: 7890,
            MinutesAgo: 560,
            CoverUrl: "https://images.unsplash.com/photo-1466611653911-95081537e5b7?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1508514177221-188b1cf16e9d?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Trang trại điện gió và điện mặt trời kết nối trực tiếp tới các khu công nghiệp sản xuất hàng xuất khẩu.",
            ManualTags: ["Năng lượng tái tạo", "Kinh tế số", "Giao thông xanh"],
            AiExtractedTags: ["Năng lượng tái tạo", "Xuất khẩu xanh"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Cơ chế DPPA cho phép doanh nghiệp sử dụng điện lớn ký hợp đồng trực tiếp với nhà phát điện gió và mặt trời.",
                "Giúp doanh nghiệp dệt may, da giày, điện tử sở hữu chứng chỉ năng lượng xanh (I-REC) đáp ứng tiêu chuẩn EU và Mỹ.",
                "Thu hút thêm hàng tỷ USD vốn đầu tư vào hệ thống pin lưu trữ quy mô công nghiệp và nâng cấp lưới truyền tải."
            ],
            LeadParagraph: "Việc chính thức đưa cơ chế mua bán điện trực tiếp (DPPA) vào vận hành đang tháo gỡ nút thắt lớn nhất suốt nhiều năm qua cho cả nhà đầu tư năng lượng sạch lẫn các tập đoàn sản xuất cần chứng chỉ xanh để giữ đơn hàng xuất khẩu.",
            Section1Heading: "Giấy thông hành bắt buộc để vượt rào cản carbon CBAM",
            Section1Body: "Từ năm 2026, cơ chế điều chỉnh biên giới carbon (CBAM) của Liên minh châu Âu và yêu cầu phát thải ròng bằng 0 từ các thương hiệu bán lẻ toàn cầu khiến năng lượng sạch trở thành điều kiện sống còn. Với DPPA, nhà máy sản xuất tại Bình Dương, Đồng Nai hay Bắc Ninh có thể ký hợp đồng mua trực tiếp điện mặt trời, điện gió qua đường dây riêng hoặc qua lưới quốc gia, minh bạch hóa nguồn gốc điện tiêu thụ trong từng lô hàng xuất khẩu.",
            QuoteText: "Trước đây chúng tôi muốn dùng 100% điện tái tạo nhưng bị giới hạn công suất áp mái. Cơ chế DPPA giúp nhà máy chủ động kế hoạch giảm phát thải dài hạn và tăng mạnh sức cạnh tranh khi đấu thầu đơn hàng châu Âu.",
            QuoteAuthor: "Giám đốc vận hành một doanh nghiệp xuất khẩu chia sẻ",
            Section2Heading: "Bài toán cân bằng lưới điện và lưu trữ năng lượng",
            Section2Body: "Để tỷ trọng điện gió và điện mặt trời tăng cao mà vẫn giữ tần số lưới điện quốc gia ổn định, ngành điện đang kết hợp dự báo thời tiết bằng AI với các cụm pin lưu trữ quy mô lớn (BESS) tại khu vực Nam Trung Bộ và Tây Nguyên, giảm đáng kể tình trạng cắt giảm công suất phát vào giờ nắng đỉnh.",
            KeyDataPoints:
            [
                "Hơn 60 doanh nghiệp FDI lớn đã đăng ký tham gia ký kết hợp đồng DPPA ngay trong giai đoạn đầu.",
                "Giảm trung bình 25–35% lượng phát thải gián tiếp (Scope 2) cho các nhà máy tham gia chương trình.",
                "Mở ra thị trường dịch vụ quản trị năng lượng thông minh trị giá hàng trăm triệu USD."
            ],
            ClosingParagraph: "DPPA không chỉ là chính sách của riêng ngành điện mà là đòn bẩy chiến lược giúp Việt Nam giữ vững sức hút FDI chất lượng cao trong kỷ nguyên kinh tế tuần hoàn."
        ),
        new(
            Slug: "y-hoc-hien-dai-ung-dung-ai-chan-doan-hinh-anh-va-tam-soat-som",
            Title: "Y học hiện đại: Bệnh viện tuyến tỉnh ứng dụng AI chẩn đoán hình ảnh giúp tầm soát sớm ung thư chính xác hơn",
            CategorySlug: "y-hoc-hien-dai",
            AuthorIdx: 1,
            CompanyIdx: 3,
            Views: 9150,
            MinutesAgo: 740,
            CoverUrl: "https://images.unsplash.com/photo-1551076805-e1869033e561?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1516549655169-df83a0774514?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Bác sĩ chẩn đoán hình ảnh rà soát các tổn thương vi thể được phần mềm AI khoanh vùng trên phim CT phổi.",
            ManualTags: ["Sức khỏe cộng đồng", "Trí tuệ nhân tạo", "Chuyển đổi số"],
            AiExtractedTags: ["Sức khỏe cộng đồng", "Y tế thông minh"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Hệ thống AI hỗ trợ đọc phim X-quang và CT phổi giúp phát hiện nốt mờ kích thước dưới 5mm chỉ trong 15 giây.",
                "Rút ngắn khoảng cách chuyên môn giữa bệnh viện tuyến tỉnh và tuyến trung ương nhờ hội chẩn từ xa (Telemedicine).",
                "Bệnh án điện tử liên thông giúp người bệnh không phải chụp chiếu lặp lại khi chuyển tuyến."
            ],
            LeadParagraph: "Thay vì phải vượt hàng trăm kilômét lên bệnh viện tuyến cuối để chờ đọc phim chuyên sâu, người dân tại nhiều địa phương nay đã có thể tầm soát sớm bệnh lý tim mạch và ung thư phổi ngay tại bệnh viện tuyến tỉnh nhờ trợ lý AI chẩn đoán hình ảnh.",
            Section1Heading: "Đôi mắt thứ hai giảm áp lực quá tải cho bác sĩ",
            Section1Body: "Tại các khoa chẩn đoán hình ảnh đông bệnh nhân, một bác sĩ có thể phải đọc hàng trăm ca phim X-quang và CT mỗi ngày, tiềm ẩn nguy cơ bỏ sót các tổn thương rất nhỏ khi mệt mỏi cuối ca. Phần mềm AI được huấn luyện trên hàng triệu ca lâm sàng đã chuẩn hóa giúp tự động đánh dấu vùng nghi ngờ, đo kích thước khối tổn thương và so sánh tốc độ thay đổi so với lần chụp trước đó, để bác sĩ tập trung tối đa vào quyết định chuyên môn.",
            QuoteText: "AI không thay thế bác sĩ, nhưng nó đóng vai trò như một đồng nghiệp giàu kinh nghiệm nhắc nhở chúng tôi kiểm tra kỹ những vị trí khó thấy nhất trên phim chụp cắt lớp.",
            QuoteAuthor: "Trưởng khoa Chẩn đoán hình ảnh Bệnh viện Đa khoa khu vực cho biết",
            Section2Heading: "Chuẩn hóa bệnh án điện tử và bảo mật dữ liệu bệnh nhân",
            Section2Body: "Để các công cụ y tế thông minh hoạt động hiệu quả và an toàn, Bộ Y tế đang đẩy mạnh chuẩn liên thông dữ liệu HL7/FHIR giữa các cơ sở khám chữa bệnh, đồng thời áp dụng mã hóa đầu cuối cho dữ liệu hình ảnh DICOM nhằm bảo vệ tuyệt đối quyền riêng tư của người bệnh.",
            KeyDataPoints:
            [
                "Thời gian trả kết quả sàng lọc X-quang định kỳ giảm từ 2 giờ xuống còn chưa đầy 20 phút.",
                "Tỷ lệ phát hiện sớm tổn thương phổi ở giai đoạn I tăng thêm 19% tại các đơn vị thí điểm.",
                "Tiết kiệm hàng chục tỷ đồng chi phí đi lại và xét nghiệm trùng lặp cho người bệnh mỗi năm."
            ],
            ClosingParagraph: "Sự kết hợp giữa y học hiện đại, dữ liệu bệnh án điện tử và trí tuệ nhân tạo đang mang dịch vụ chăm sóc sức khỏe chất lượng cao đến gần hơn với mọi người dân."
        ),
        new(
            Slug: "esports-viet-nam-chuyen-nghiep-hoa-dao-tao-va-san-choi-quoc-te",
            Title: "Thể thao điện tử Việt Nam chuyên nghiệp hóa: Từ câu lạc bộ học đường đến giải đấu triệu USD quốc tế",
            CategorySlug: "the-thao-dien-tu",
            AuthorIdx: 0,
            CompanyIdx: 4,
            Views: 8760,
            MinutesAgo: 980,
            CoverUrl: "https://images.unsplash.com/photo-1542751110-97427bbecf20?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1538481199705-c710c4e965fc?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Nhà thi đấu thể thao điện tử với hệ thống sân khấu ánh sáng và truyền hình trực tiếp đa góc máy.",
            ManualTags: ["Thể thao điện tử", "Kinh tế số", "Giáo dục đại học"],
            AiExtractedTags: ["Thể thao điện tử", "Công nghiệp nội dung"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Các đội tuyển Esports Việt Nam áp dụng giáo trình huấn luyện thể chất, dinh dưỡng và tâm lý thi đấu như thể thao truyền thống.",
                "Hệ thống giải sinh viên toàn quốc trở thành lò tuyển trạch bài bản cho các câu lạc bộ chuyên nghiệp.",
                "Doanh thu từ bản quyền phát sóng, tài trợ công nghệ và tổ chức sự kiện trực tiếp tăng trưởng 30%/năm."
            ],
            LeadParagraph: "Không còn bị nhìn nhận như một thú vui giải trí tự phát, thể thao điện tử (Esports) tại Việt Nam đang định hình rõ nét như một ngành công nghiệp nội dung số chuyên nghiệp với quy trình đào tạo bài bản, hệ sinh thái truyền thông hiện đại và thành tích ấn tượng trên đấu trường quốc tế.",
            Section1Heading: "Kỷ luật khoa học đằng sau ánh đèn sân khấu",
            Section1Body: "Một ngày làm việc của tuyển thủ Esports chuyên nghiệp hiện nay không chỉ xoay quanh màn hình máy tính. Các câu lạc bộ hàng đầu đã đưa lịch tập gym bắt buộc, chế độ dinh dưỡng cân bằng, bài tập bảo vệ cổ tay – cột sống và chuyên gia tâm lý thể thao vào quy trình chuẩn nhằm duy trì phản xạ đỉnh cao và kéo dài tuổi nghề cho vận động viên.",
            QuoteText: "Ở đẳng cấp quốc tế, chênh lệch kỹ năng cá nhân giữa các đội rất nhỏ. Chiến thắng thuộc về tập thể có bản lĩnh tâm lý vững vàng nhất và khả năng đọc chiến thuật nhanh nhất sau mỗi bản cập nhật.",
            QuoteAuthor: "Huấn luyện viên chiến thuật một đội tuyển Esports hàng đầu chia sẻ",
            Section2Heading: "Cơ hội nghề nghiệp rộng mở ngoài vị trí tuyển thủ",
            Section2Body: "Bên cạnh tuyển thủ thi đấu, hệ sinh thái Esports đang tạo ra hàng nghìn việc làm chất lượng cao cho giới trẻ trong các mảng: đạo diễn phát sóng trực tiếp (broadcasting), phân tích dữ liệu trận đấu, tổ chức sự kiện quy mô lớn, bình luận viên và quản trị thương hiệu cho nhà tài trợ.",
            KeyDataPoints:
            [
                "Hơn 120 trường đại học và cao đẳng trên cả nước đã thành lập câu lạc bộ Esports chính thức.",
                "Lượng người xem đồng thời (PCU) các trận chung kết khu vực thường xuyên vượt mốc 400.000 khán giả.",
                "Tỷ lệ doanh nghiệp công nghệ, phần cứng và viễn thông đầu tư tài trợ dài hạn tăng mạnh."
            ],
            ClosingParagraph: "Với lực lượng khán giả trẻ đông đảo và nền tảng tổ chức sự kiện ngày càng chuẩn mực, Việt Nam đang trở thành điểm đến hấp dẫn của các giải đấu thể thao điện tử tầm cỡ châu Á."
        ),
        new(
            Slug: "du-lich-ben-vung-tai-di-san-mien-trung-thu-hut-du-khach-quoc-te",
            Title: "Du lịch bền vững tại dải di sản miền Trung: Khi cộng đồng bản địa giữ vai trò trung tâm",
            CategorySlug: "du-lich",
            AuthorIdx: 1,
            CompanyIdx: 2,
            Views: 7340,
            MinutesAgo: 1320,
            CoverUrl: "https://images.unsplash.com/photo-1507525428034-b723cf961d3e?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1476514525535-07fb3b4ae5f1?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Các tuyến du lịch sinh thái không rác thải nhựa mang lại trải nghiệm nguyên bản và thu nhập ổn định cho người dân địa phương.",
            ManualTags: ["Du lịch bền vững", "Kinh tế số", "An sinh xã hội"],
            AiExtractedTags: ["Du lịch bền vững", "Kinh tế xanh"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Các tour du lịch xanh giảm rác thải nhựa và lưu trú cộng đồng ghi nhận mức tăng trưởng khách châu Âu hơn 40%.",
                "Du khách sẵn sàng chi trả cao hơn để trải nghiệm nghề thủ công truyền thống, ẩm thực bản địa và bảo tồn thiên nhiên.",
                "Nền tảng đặt dịch vụ số giúp hộ kinh doanh nhỏ tiếp cận trực tiếp khách quốc tế mà giảm phí trung gian."
            ],
            LeadParagraph: "Thay vì chạy theo số lượng khách đại trà gây áp lực lên hạ tầng và môi trường, nhiều địa phương ven biển và vùng di sản miền Trung đang chuyển hướng mạnh mẽ sang mô hình du lịch bền vững, nâng cao giá trị chi tiêu và giữ gìn bản sắc văn hóa lâu dài.",
            Section1Heading: "Tài sản lớn nhất là thiên nhiên nguyên sơ và câu chuyện văn hóa",
            Section1Body: "Tại nhiều làng chài và làng nghề truyền thống, người dân địa phương đã liên kết xây dựng các tuyến tham quan không rác thải nhựa, sử dụng xe đạp, thuyền chèo tay và vật liệu thân thiện môi trường. Du khách quốc tế đặc biệt yêu thích trải nghiệm một ngày cùng nghệ nhân làm gốm, học nấu món địa phương từ nguyên liệu hữu cơ và tham gia hoạt động trồng rừng ngập mặn ven đầm phá.",
            QuoteText: "Khi người dân nhìn thấy rừng xanh, biển sạch và nghề cổ mang lại sinh kế tốt hơn cho con cháu họ, chính cộng đồng sẽ trở thành những người bảo vệ di sản tận tâm nhất.",
            QuoteAuthor: "Đại diện Hiệp hội Du lịch Xanh địa phương chia sẻ",
            Section2Heading: "Số hóa quảng bá và quản trị sức chứa điểm đến",
            Section2Body: "Bên cạnh yếu tố bản địa, công nghệ số đóng vai trò quan trọng trong việc phân luồng khách tham quan theo khung giờ thông qua vé điện tử, tránh ùn tắc cục bộ tại các di tích cổ và nâng cao chất lượng trải nghiệm cho từng du khách.",
            KeyDataPoints:
            [
                "Thời gian lưu trú trung bình của du khách chọn dòng sản phẩm du lịch sinh thái tăng từ 2,1 lên 3,8 đêm.",
                "Hơn 350 cơ sở lưu trú vừa và nhỏ đạt chứng nhận tiêu chuẩn du lịch xanh cấp tỉnh.",
                "Tỷ lệ khách quay lại và giới thiệu bạn bè đạt mức cao nhất trong 5 năm gần đây."
            ],
            ClosingParagraph: "Du lịch bền vững không phải là xu hướng ngắn hạn mà là con đường duy nhất để ngành công nghiệp không khói phát triển hài hòa giữa tăng trưởng kinh tế và bảo tồn di sản."
        ),
        new(
            Slug: "giao-duc-dai-hoc-tai-cau-truc-chuong-trinh-lien-nganh-ai-va-du-lieu",
            Title: "Giáo dục đại học bước vào cuộc đại phẫu chương trình: Tích hợp liên ngành AI và kỹ năng dữ liệu cho mọi sinh viên",
            CategorySlug: "giao-duc",
            AuthorIdx: 2,
            CompanyIdx: 3,
            Views: 8120,
            MinutesAgo: 1750,
            CoverUrl: "https://images.unsplash.com/photo-1523050854058-8df90110c9f1?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1524178232363-1fb2b075b652?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Sinh viên khối kinh tế và kỹ thuật cùng thực hiện đồ án phân tích dữ liệu thực tế với cố vấn từ doanh nghiệp.",
            ManualTags: ["Giáo dục đại học", "Trí tuệ nhân tạo", "Chuyển đổi số"],
            AiExtractedTags: ["Giáo dục đại học", "Đào tạo nhân lực số"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Nhiều trường đại học đưa học phần tư duy dữ liệu và ứng dụng AI có trách nhiệm vào chương trình đại cương cho cả khối ngành xã hội.",
                "Tăng tỷ trọng học kỳ doanh nghiệp lên 25% thời lượng giúp sinh viên tiếp cận bài toán thực tế ngay từ năm ba.",
                "Phương pháp đánh giá chuyển từ thi viết thuộc lòng sang bảo vệ đồ án mở và tư duy phản biện."
            ],
            LeadParagraph: "Trước tốc độ thay đổi chóng mặt của thị trường lao động toàn cầu, các trường đại học tại Việt Nam đang đồng loạt tái cấu trúc chương trình đào tạo theo hướng liên ngành, đưa năng lực dữ liệu và ứng dụng trí tuệ nhân tạo thành kỹ năng nền tảng song hành cùng chuyên môn gốc.",
            Section1Heading: "Không chỉ kỹ sư CNTT mới cần hiểu về dữ liệu và AI",
            Section1Body: "Thực tế tuyển dụng cho thấy các cử nhân tài chính, luật, truyền thông hay quản trị chuỗi cung ứng biết khai thác công cụ phân tích dữ liệu và kiểm chứng thông tin từ AI có năng suất vượt trội ngay từ năm đầu đi làm. Do đó, nhiều cơ sở giáo dục đã thiết kế lại hệ thống tín chỉ mở, cho phép sinh viên tự chọn các cụm chuyên đề liên ngành thay vì học theo khung cứng nhắc kéo dài suốt 4 năm.",
            QuoteText: "Mục tiêu của đại học hiện đại không phải là dạy sinh viên ghi nhớ những kiến thức có thể tra cứu trong vài giây, mà là rèn luyện năng lực đặt câu hỏi đúng, kiểm chứng giả thuyết và giải quyết vấn đề phức tạp.",
            QuoteAuthor: "Hiệu trưởng một trường đại học khối kỹ thuật – kinh tế nhận định",
            Section2Heading: "Đưa doanh nghiệp vào đồng thiết kế bài giảng và đánh giá đồ án",
            Section2Body: "Hàng trăm chuyên gia đang làm việc tại các tập đoàn công nghệ, ngân hàng và tòa soạn số được mời tham gia giảng dạy các học phần thực chiến và chấm đồ án tốt nghiệp. Nhờ vậy, khoảng cách giữa giáo trình học thuật và yêu cầu thực tiễn của thị trường lao động đang thu hẹp nhanh chóng.",
            KeyDataPoints:
            [
                "Hơn 85% sinh viên hoàn thành học kỳ doanh nghiệp nhận được lời mời làm việc trước lễ tốt nghiệp.",
                "Số lượng ngành đào tạo liên ngành mới (Fintech, Luật công nghệ, Truyền thông dữ liệu) tăng gấp đôi trong 3 năm.",
                "Áp dụng quy chuẩn công khai sử dụng AI trong nghiên cứu khoa học để giữ vững liêm chính học thuật."
            ],
            ClosingParagraph: "Đổi mới giáo dục đại học theo hướng mở, liên ngành và gắn chặt với thực tiễn sẽ là nền móng quyết định năng lực cạnh tranh của nguồn nhân lực Việt Nam trong hai thập kỷ tới."
        ),
        new(
            Slug: "affcup-2026-cuoc-dua-vua-pha-luoi-va-dau-an-the-he-cau-thu-u23",
            Title: "AFF Cup 2026: Cuộc đua Vua phá lưới nảy lửa và dấu ấn bùng nổ của thế hệ cầu thủ U23",
            CategorySlug: "the-thao",
            AuthorIdx: 0,
            CompanyIdx: 4,
            Views: 9430,
            MinutesAgo: 2400,
            CoverUrl: "https://images.unsplash.com/photo-1517466787929-bc90951d0974?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1526232761682-d26e03ac148e?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Các chân sút trẻ mang lại luồng sinh khí mới với tốc độ đột phá và khả năng dứt điểm đa dạng.",
            ManualTags: ["AFFCup 2026", "Bóng đá Việt Nam"],
            AiExtractedTags: ["AFFCup 2026", "Cầu thủ trẻ U23"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Hơn 40% bàn thắng tại vòng bảng AFF Cup 2026 đến từ các cầu thủ dưới 23 tuổi.",
                "Sự đa dạng trong các pha phối hợp cố định và dứt điểm ngoài vòng cấm khiến cuộc đua Vua phá lưới khó lường.",
                "Giải đấu năm nay ghi nhận tỷ lệ khán giả đến sân và lượng theo dõi trực tuyến cao kỷ lục."
            ],
            LeadParagraph: "Không chỉ hấp dẫn ở những màn đấu trí chiến thuật giữa các huấn luyện viên hàng đầu khu vực, AFF Cup 2026 còn là sân khấu tỏa sáng rực rỡ của thế hệ cầu thủ U23 giàu khát vọng, tự tin và sẵn sàng thách thức mọi kỷ lục ghi bàn.",
            Section1Heading: "Làn gió mới từ các trung tâm đào tạo trẻ bài bản",
            Section1Body: "Nhìn vào danh sách dẫn đầu cuộc đua Vua phá lưới hiện tại, người hâm mộ dễ dàng nhận ra sự hiện diện dày đặc của những gương mặt mới ngoài đôi mươi. Được đào tạo bài bản về kỹ thuật cơ bản, tư duy không gian và sớm cọ xát tại các giải vô địch quốc gia cũng như đấu trường châu lục, lứa cầu thủ trẻ bước vào những trận cầu căng thẳng với tâm lý hoàn toàn tự tin.",
            QuoteText: "Áp lực từ khán đài chật kín hàng vạn cổ động viên là động lực tuyệt vời nhất. Mỗi bàn thắng ở giải đấu khu vực đều là bước đệm để chúng tôi hướng tới giấc mơ châu Á.",
            QuoteAuthor: "Tiền đạo trẻ đang dẫn đầu danh sách ghi bàn chia sẻ",
            Section2Heading: "Hiệu quả từ những tình huống cố định được lập trình kỹ",
            Section2Body: "Thống kê chuyên môn chỉ ra gần 30% số bàn thắng tại giải đến từ các pha đá phạt góc, ném biên mạnh và phối hợp đá phạt gián tiếp. Điều này cho thấy các đội tuyển khu vực đã đầu tư nghiêm túc cho đội ngũ huấn luyện viên chuyên biệt về tình huống cố định.",
            KeyDataPoints:
            [
                "Trung bình 2,95 bàn thắng mỗi trận sau lượt vòng bảng — cao nhất trong 4 kỳ AFF Cup gần nhất.",
                "Tốc độ luân chuyển bóng trung bình tăng 14% nhờ chất lượng mặt sân thi đấu được nâng cấp đồng bộ.",
                "Công nghệ VAR giúp giảm thiểu tối đa các tranh cãi ở những tình huống nhạy cảm trong vòng cấm."
            ],
            ClosingParagraph: "Sự trưởng thành vượt bậc của thế hệ cầu thủ trẻ không chỉ thắp lửa cho AFF Cup 2026 mà còn mở ra chu kỳ cạnh tranh giàu hứa hẹn cho bóng đá Đông Nam Á tại vòng loại các giải đấu châu lục sắp tới."
        ),
        new(
            Slug: "bao-so-3-phuc-hoi-san-xuat-nong-nghiep-va-ho-tro-tin-dung-xanh",
            Title: "Sau bão số 3: Kích hoạt gói tín dụng ưu đãi và bản đồ số hỗ trợ nông dân tái thiết vùng trồng",
            CategorySlug: "an-sinh-xa-hoi",
            AuthorIdx: 2,
            CompanyIdx: 2,
            Views: 6980,
            MinutesAgo: 3100,
            CoverUrl: "https://images.unsplash.com/photo-1500937386664-56d1dfef3854?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1523348837708-15d4a09cfac2?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Cán bộ khuyến nông hướng dẫn bà con xử lý đất sau ngập úng và xuống giống vụ mới chịu thời tiết cực đoan.",
            ManualTags: ["Bão số 3", "An sinh xã hội", "Kinh tế số"],
            AiExtractedTags: ["Bão số 3", "Phục hồi nông nghiệp"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Hệ thống ngân hàng triển khai cơ cấu lại thời hạn trả nợ và gói vay lãi suất ưu đãi cho hộ nuôi trồng bị ảnh hưởng.",
                "Ứng dụng ảnh vệ tinh đánh giá nhanh diện tích thiệt hại giúp rút ngắn thời gian chi trả bảo hiểm nông nghiệp.",
                "Khuyến khích chuyển đổi sang giống cây trồng ngắn ngày và mô hình nhà màng thích ứng khí hậu."
            ],
            LeadParagraph: "Ngay khi hoàn lưu bão số 3 suy yếu, cuộc chạy đua khôi phục sinh kế cho hàng chục nghìn hộ nông dân và hợp tác xã đã được triển khai đồng bộ với sự vào cuộc của ngành ngân hàng, khuyến nông và các nền tảng tiêu thụ nông sản trực tuyến.",
            Section1Heading: "Đánh giá thiệt hại bằng ảnh vệ tinh để giải ngân hỗ trợ kịp thời",
            Section1Body: "Thay vì chờ kê khai thủ công kéo dài nhiều tuần dễ dẫn đến chậm trễ mùa vụ, một số địa phương đã phối hợp với đơn vị công nghệ sử dụng ảnh vệ tinh và flycam khoanh vùng chính xác diện tích lúa, hoa màu và lồng bè thủy sản bị ảnh hưởng. Nhờ đó, danh sách hộ dân cần hỗ trợ giống cây trồng và khoanh nợ ngân hàng được phê duyệt chỉ trong vài ngày.",
            QuoteText: "Điều bà con cần nhất lúc này là giống tốt kịp thời vụ và nguồn vốn quay vòng lãi suất thấp để sớm dựng lại nhà lưới, khôi phục vườn cây trước dịp cao điểm cuối năm.",
            QuoteAuthor: "Chủ nhiệm một hợp tác xã rau an toàn chia sẻ",
            Section2Heading: "Kết nối tiêu thụ nông sản qua sàn thương mại điện tử",
            Section2Body: "Các phiên livestream nông sản và hệ thống siêu thị lớn đã chủ động thu mua sản phẩm thu hoạch sớm đạt chuẩn an toàn, giúp giảm thiểu tổn thất kinh tế cho người trồng và giữ nhịp cung ứng ổn định cho thị trường đô thị.",
            KeyDataPoints:
            [
                "Hơn 15.000 hộ sản xuất được tiếp cận cơ chế giãn nợ và giảm lãi suất từ 1,5% đến 2%/năm.",
                "Cung ứng khẩn cấp hàng trăm tấn giống lúa, rau màu ngắn ngày và chế phẩm sinh học cải tạo đất.",
                "Tăng tỷ lệ tham gia bảo hiểm chỉ số thời tiết tại các vùng thường xuyên chịu ảnh hưởng thiên tai."
            ],
            ClosingParagraph: "Từ bài học ứng phó và tái thiết sau bão số 3, nông nghiệp Việt Nam đang chuyển mạnh sang tư duy thích ứng chủ động bằng công nghệ, tài chính linh hoạt và liên kết chuỗi giá trị bền vững."
        ),
        new(
            Slug: "kinh-te-so-bung-no-thuong-mai-xuyen-bien-gioi-cho-doanh-nghiep-sme",
            Title: "Kinh tế số 2026: Doanh nghiệp vừa và nhỏ Việt Nam bứt phá xuất khẩu trực tuyến xuyên biên giới",
            CategorySlug: "kinh-te",
            AuthorIdx: 1,
            CompanyIdx: 1,
            Views: 8650,
            MinutesAgo: 3900,
            CoverUrl: "https://images.unsplash.com/photo-1556740738-b6a63e27c4df?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1553413077-190dd305871c?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Trung tâm hoàn tất đơn hàng (Fulfillment) tự động hóa giúp doanh nghiệp SME rút ngắn thời gian giao hàng quốc tế.",
            ManualTags: ["Kinh tế số", "Chuyển đổi số", "Du lịch bền vững"],
            AiExtractedTags: ["Kinh tế số", "Thương mại điện tử xuyên biên giới"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Xuất khẩu trực tuyến B2C giúp hàng thủ công mỹ nghệ, nội thất và thực phẩm chế biến Việt tiếp cận trực tiếp người tiêu dùng toàn cầu.",
                "Hệ thống kho ngoại quan và dịch vụ hoàn tất đơn hàng thông minh cắt giảm 30% chi phí logistics cho SME.",
                "Công cụ AI dịch thuật đa ngôn ngữ và tối ưu hình ảnh sản phẩm giúp giảm mạnh rào cản tiếp thị quốc tế."
            ],
            LeadParagraph: "Thay vì chỉ gia công ẩn danh qua nhiều tầng trung gian thương mại, hàng nghìn doanh nghiệp vừa và nhỏ (SME) Việt Nam đang chủ động xây dựng thương hiệu riêng trên các sàn thương mại điện tử xuyên biên giới, mở ra kênh tăng trưởng xuất khẩu mới giàu biên lợi nhuận.",
            Section1Heading: "Phá vỡ rào cản ngôn ngữ và logistics bằng hạ tầng số",
            Section1Body: "Hai trở ngại lớn nhất từng khiến doanh nghiệp nhỏ e ngại bán hàng thẳng sang Mỹ, châu Âu hay Nhật Bản là khâu vận chuyển lẻ đắt đỏ và đội ngũ chăm sóc khách hàng đa ngôn ngữ. Sự xuất hiện của mạng lưới kho hoàn tất đơn hàng (fulfillment) đạt chuẩn quốc tế cùng các trợ lý AI hỗ trợ tối ưu mô tả sản phẩm, phản hồi khách hàng theo múi giờ bản địa đã san phẳng sân chơi cho các thương hiệu nội địa.",
            QuoteText: "Chỉ với đội ngũ 12 nhân sự, xưởng nội thất tre của chúng tôi đã bán trực tiếp hơn 4.000 đơn hàng mỗi quý sang thị trường châu Âu và kiểm soát hoàn toàn trải nghiệm thương hiệu.",
            QuoteAuthor: "Nhà sáng lập một thương hiệu thủ công xuất khẩu chia sẻ",
            Section2Heading: "Chuẩn hóa truy xuất nguồn gốc và bảo hộ nhãn hiệu quốc tế",
            Section2Body: "Các hiệp hội ngành hàng khuyến nghị doanh nghiệp SME cần đăng ký bảo hộ nhãn hiệu sớm tại thị trường mục tiêu, minh bạch chứng nhận nguyên liệu bền vững và đầu tư nghiêm túc vào bao bì tái chế để giữ vững uy tín dài hạn.",
            KeyDataPoints:
            [
                "Giá trị xuất khẩu thương mại điện tử xuyên biên giới duy trì tốc độ tăng trưởng trên 25%/năm.",
                "Nhóm ngành hàng nhà cửa – đời sống, dệt may thân thiện môi trường và cà phê đặc sản dẫn đầu đơn hàng.",
                "Thanh toán xuyên biên giới qua cổng ngân hàng số giúp dòng tiền về tài khoản nhanh hơn 3 ngày làm việc."
            ],
            ClosingParagraph: "Khi doanh nghiệp nhỏ làm chủ được dữ liệu khách hàng, câu chuyện sản phẩm và hạ tầng logistics số, thương hiệu Việt sẽ tiến sâu hơn vào chuỗi giá trị toàn cầu."
        ),
        new(
            Slug: "do-thi-thong-minh-ban-sao-so-digital-twin-quan-tri-giao-thong-va-ngap-ung",
            Title: "Đô thị thông minh với công nghệ Bản sao số (Digital Twin): Mô phỏng kẹt xe và chống ngập theo thời gian thực",
            CategorySlug: "do-thi-thong-minh",
            AuthorIdx: 2,
            CompanyIdx: 0,
            Views: 7540,
            MinutesAgo: 4800,
            CoverUrl: "https://images.unsplash.com/photo-1486325212027-8081e485255e?auto=format&fit=crop&w=1280&q=80",
            InlineImageUrl: "https://images.unsplash.com/photo-1504384764586-bb4cdc1707b0?auto=format&fit=crop&w=1280&q=80",
            InlineCaption: "Trung tâm điều hành đô thị thông minh tích hợp mô hình 3D mô phỏng lưu lượng giao thông và mực nước triều cường.",
            ManualTags: ["Đô thị thông minh", "Chuyển đổi số", "Giao thông xanh"],
            AiExtractedTags: ["Đô thị thông minh", "Digital Twin"],
            Sentiment: ArticleSentiment.Positive,
            AiBulletPoints:
            [
                "Mô hình Bản sao số (Digital Twin) kết hợp cảm biến IoT giúp dự báo điểm ùn tắc trước 30 phút để điều chỉnh pha đèn giao thông tự động.",
                "Mô phỏng thủy văn theo thời gian thực hỗ trợ vận hành cống ngăn triều và trạm bơm chống ngập hiệu quả hơn.",
                "Người dân có thể theo dõi tình trạng giao thông và chất lượng không khí trực quan trên ứng dụng công dân số."
            ],
            LeadParagraph: "Quản trị một siêu đô thị hơn 10 triệu dân đòi hỏi khả năng dự báo và phản ứng theo từng phút thay vì xử lý sự cố bị động. Công nghệ Bản sao số (Digital Twin) kết hợp mạng lưới cảm biến IoT đang trở thành bộ não điều hành mới cho giao thông và hạ tầng thoát nước đô thị.",
            Section1Heading: "Điều khiển đèn giao thông thích ứng theo lưu lượng thực tế",
            Section1Body: "Thay vì cài đặt chu kỳ đèn xanh – đèn đỏ cố định suốt cả ngày, hệ thống camera AI tại các nút giao trọng điểm đếm lưu lượng phương tiện theo từng làn xe và truyền dữ liệu về mô hình bản sao số trung tâm. Thuật toán lập tức tính toán phương án phân luồng tối ưu, ưu tiên hành lang xanh cho xe buýt công cộng và xe cấp cứu, giúp giảm trung bình 22% thời gian dừng chờ vào khung giờ cao điểm.",
            QuoteText: "Bản sao số cho phép chúng tôi thử nghiệm mọi kịch bản phân luồng hoặc vận hành cống thoát nước trên môi trường ảo trước khi áp dụng ngoài thực địa, giảm thiểu tối đa rủi ro gián đoạn sinh hoạt của người dân.",
            QuoteAuthor: "Kiến trúc sư trưởng hệ thống Trung tâm Điều hành Đô thị Thông minh chia sẻ",
            Section2Heading: "Kết nối dữ liệu đa ngành phục vụ quy hoạch dài hạn",
            Section2Body: "Không chỉ dừng ở vận hành hằng ngày, kho dữ liệu lịch sử từ hệ thống cảm biến nhiệt độ, tiếng ồn, lưu lượng nước mưa và mật độ di chuyển còn cung cấp bằng chứng khoa học vững chắc cho các quyết định đầu tư công viên cây xanh, tuyến metro mới và khu nhà ở xã hội.",
            KeyDataPoints:
            [
                "Hơn 1.200 nút giao thông trọng điểm đã kết nối về hệ thống giám sát tập trung thời gian thực.",
                "Cảnh báo sớm các tuyến đường có nguy cơ ngập sâu trên 20cm trước 45 phút để người dân chủ động đổi lộ trình.",
                "Tiết kiệm ước tính 15% điện năng chiếu sáng công cộng nhờ hệ thống đèn LED cảm biến tự động điều chỉnh độ sáng."
            ],
            ClosingParagraph: "Một đô thị thông minh đúng nghĩa không đo bằng số lượng màn hình lớn trong phòng điều hành, mà bằng việc mỗi sáng người dân đi làm ít kẹt xe hơn, ít ngập hơn và sống trong bầu không khí trong lành hơn."
        )
    ];

    // Bản đồ gắn thẻ sự kiện bổ sung cho các bài viết Published hiện có theo CategorySlug
    // để đảm bảo mọi trang /tags/:slug đều có đủ nhiều bài viết (kiểm thử Pagination & Sort mượt mà).
    private static readonly Dictionary<string, string[]> CategoryToEventTagsMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["thoi-su"] = ["Chuyển đổi số", "Đô thị thông minh"],
        ["do-thi-thong-minh"] = ["Đô thị thông minh", "Giao thông xanh"],
        ["cai-cach-hanh-chinh"] = ["Chuyển đổi số", "An sinh xã hội"],
        ["an-sinh-xa-hoi"] = ["An sinh xã hội", "Bão số 3"],
        ["kinh-te"] = ["Kinh tế số", "Năng lượng tái tạo"],
        ["cong-nghe"] = ["Trí tuệ nhân tạo", "Chuyển đổi số"],
        ["tri-tue-nhan-tao"] = ["Trí tuệ nhân tạo", "Kinh tế số"],
        ["an-ninh-mang"] = ["An ninh mạng", "Chuyển đổi số"],
        ["ban-dan-vi-mach"] = ["Bán dẫn Việt Nam", "Kinh tế số"],
        ["the-thao"] = ["AFFCup 2026", "Bóng đá Việt Nam"],
        ["the-thao-dien-tu"] = ["Thể thao điện tử", "Kinh tế số"],
        ["giao-duc"] = ["Giáo dục đại học", "Chuyển đổi số"],
        ["suc-khoe"] = ["Sức khỏe cộng đồng"],
        ["y-hoc-hien-dai"] = ["Sức khỏe cộng đồng", "Trí tuệ nhân tạo"],
        ["du-lich"] = ["Du lịch bền vững"],
        ["loi-song-xanh"] = ["Giao thông xanh", "Năng lượng tái tạo", "Du lịch bền vững"],
        ["xe"] = ["Giao thông xanh", "Đô thị thông minh"],
        ["khoa-hoc"] = ["Trí tuệ nhân tạo", "Năng lượng tái tạo"],
    };

    public static async Task<(int InsertedArticles, int TotalTags, int AttachedLinks)> SeedEventTagSpotlightDataAsync(
        NewsHubDbContext dbContext,
        List<User> allJournalists,
        List<Company> allCompanies,
        bool syntheticMode,
        CancellationToken cancellationToken)
    {
        if (allJournalists.Count == 0)
        {
            return (0, 0, 0);
        }

        var now = DateTimeOffset.UtcNow;
        var categoriesBySlug = await dbContext.Categories
            .ToDictionaryAsync(c => c.Slug, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var existingTagsBySlug = await dbContext.Tags
            .ToDictionaryAsync(t => t.Slug, StringComparer.OrdinalIgnoreCase, cancellationToken);

        async Task<Tag> GetOrCreateTagAsync(string rawName)
        {
            var cleanName = rawName.Trim().TrimStart('#').Trim();
            var slug = SlugHelper.GenerateSlug(cleanName, 60);
            if (existingTagsBySlug.TryGetValue(slug, out var existing))
            {
                return existing;
            }

            var tag = new Tag
            {
                Id = Guid.CreateVersion7(),
                Name = cleanName,
                Slug = slug,
                UsageCount = 0,
                CreatedAt = now
            };
            dbContext.Tags.Add(tag);
            existingTagsBySlug[slug] = tag;
            await dbContext.SaveChangesAsync(cancellationToken);
            return tag;
        }

        // 1. Seed 16 bài viết tiêu điểm nội dung dài, đa ảnh trực quan, gắn sẵn Tags + AI Summary
        var existingArticleSlugs = (await dbContext.Articles
            .AsNoTracking()
            .Select(a => a.Slug)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var insertedArticles = 0;
        var attachedLinks = 0;

        foreach (var spec in SpotlightSpecs)
        {
            if (existingArticleSlugs.Contains(spec.Slug))
            {
                continue;
            }

            var author = allJournalists[spec.AuthorIdx % allJournalists.Count];
            var companyId = spec.CompanyIdx.HasValue && allCompanies.Count > 0
                ? allCompanies[spec.CompanyIdx.Value % allCompanies.Count].Id
                : (Guid?)null;

            var cover = new MediaFile
            {
                Id = Guid.CreateVersion7(),
                UploadedByUserId = author.Id,
                Url = spec.CoverUrl,
                PublicId = $"seed/spotlight-tags/{spec.Slug}",
                OriginalFileName = $"{spec.Slug}.jpg",
                Format = "jpg",
                Width = 1280,
                Height = 720,
                Bytes = 245_000,
                Folder = MediaFolder.ArticleCover,
                CreatedAt = now.AddMinutes(-spec.MinutesAgo),
            };
            dbContext.MediaFiles.Add(cover);

            var contentHtml = BuildLongFormArticleHtml(spec);
            var readingTime = Math.Max(4, ReadingTimeCalculator.Calculate(contentHtml));
            var publishedAt = now.AddMinutes(-spec.MinutesAgo);

            var article = new Article
            {
                Id = Guid.CreateVersion7(),
                AuthorId = author.Id,
                CompanyId = companyId,
                Title = DevelopmentDataSeeder.GetSampleTitle(spec.Title, syntheticMode),
                Slug = spec.Slug,
                ContentHtml = contentHtml,
                Status = ArticleStatus.Published,
                SourceName = "NewsHub Tiêu Điểm",
                CoverImageId = cover.Id,
                ReadingTimeMinutes = readingTime,
                ViewCount = spec.Views,
                PublishedAt = publishedAt,
                CreatedAt = publishedAt.AddMinutes(-20),
                UpdatedAt = publishedAt,
            };

            if (categoriesBySlug.TryGetValue(spec.CategorySlug, out var category))
            {
                article.ArticleCategories.Add(new ArticleCategory
                {
                    ArticleId = article.Id,
                    CategoryId = category.Id,
                    IsAiAssigned = false,
                });
            }

            dbContext.Articles.Add(article);

            // Tạo sẵn AiSummary để test cả AI Summary Card & gợi ý AI 1 chạm trong Editor
            dbContext.AiSummaries.Add(new AiSummary
            {
                Id = Guid.CreateVersion7(),
                ArticleId = article.Id,
                BulletPoints = spec.AiBulletPoints.ToList(),
                Sentiment = spec.Sentiment,
                ExtractedTags = spec.AiExtractedTags.ToList(),
                AiModel = "gemini-2.5-flash",
                ConfidenceScore = 0.94f,
                ProcessedAt = publishedAt.AddMinutes(1),
            });

            await dbContext.SaveChangesAsync(cancellationToken);

            // Gắn Manual Tags (IsAiAssigned = false) + AI Extracted Tags (IsAiAssigned = true, không trùng)
            var linkedTagIds = new HashSet<Guid>();
            foreach (var tagName in spec.ManualTags)
            {
                var tag = await GetOrCreateTagAsync(tagName);
                if (linkedTagIds.Add(tag.Id))
                {
                    dbContext.ArticleTags.Add(new ArticleTag
                    {
                        ArticleId = article.Id,
                        TagId = tag.Id,
                        IsAiAssigned = false,
                        CreatedAt = publishedAt,
                    });
                    attachedLinks++;
                }
            }

            foreach (var aiTagName in spec.AiExtractedTags)
            {
                var tag = await GetOrCreateTagAsync(aiTagName);
                if (linkedTagIds.Add(tag.Id))
                {
                    dbContext.ArticleTags.Add(new ArticleTag
                    {
                        ArticleId = article.Id,
                        TagId = tag.Id,
                        IsAiAssigned = true,
                        CreatedAt = publishedAt.AddMinutes(1),
                    });
                    attachedLinks++;
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            existingArticleSlugs.Add(spec.Slug);
            insertedArticles++;
        }

        // 2. Gắn thẻ sự kiện bổ sung cho các bài viết Published hiện có (tối đa 90 bài gần nhất) chưa có tag
        //    giúp mỗi trang /tags/:slug có nhiều bài viết phong phú (đủ phân trang > 1 trang).
        var existingArticlesWithoutTags = await dbContext.Articles
            .Include(a => a.ArticleCategories)
                .ThenInclude(ac => ac.Category)
            .Include(a => a.ArticleTags)
            .Where(a => a.Status == ArticleStatus.Published && !a.ArticleTags.Any())
            .OrderByDescending(a => a.PublishedAt ?? a.CreatedAt)
            .Take(90)
            .ToListAsync(cancellationToken);

        foreach (var existingArticle in existingArticlesWithoutTags)
        {
            var catSlug = existingArticle.ArticleCategories
                .Select(ac => ac.Category?.Slug)
                .FirstOrDefault(s => !string.IsNullOrWhiteSpace(s));

            if (string.IsNullOrWhiteSpace(catSlug) ||
                !CategoryToEventTagsMap.TryGetValue(catSlug, out var mappedTags))
            {
                continue;
            }

            var addedIds = new HashSet<Guid>();
            foreach (var tagName in mappedTags)
            {
                var tag = await GetOrCreateTagAsync(tagName);
                if (addedIds.Add(tag.Id))
                {
                    dbContext.ArticleTags.Add(new ArticleTag
                    {
                        ArticleId = existingArticle.Id,
                        TagId = tag.Id,
                        IsAiAssigned = false,
                        CreatedAt = existingArticle.PublishedAt ?? now,
                    });
                    attachedLinks++;
                }
            }
        }

        if (attachedLinks > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // 3. Đồng bộ lại chính xác Tag.UsageCount theo tổng số ArticleTag thực tế trong DB (idempotent 100%)
        var countsByTagId = await dbContext.ArticleTags
            .AsNoTracking()
            .GroupBy(at => at.TagId)
            .Select(g => new { TagId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TagId, x => x.Count, cancellationToken);

        var allTags = await dbContext.Tags.ToListAsync(cancellationToken);
        foreach (var tag in allTags)
        {
            var actual = countsByTagId.GetValueOrDefault(tag.Id, 0);
            if (tag.UsageCount != actual)
            {
                tag.UsageCount = actual;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return (insertedArticles, allTags.Count, attachedLinks);
    }

    private static string BuildLongFormArticleHtml(SpotlightTagArticleSpec spec)
    {
        var bulletItems = string.Join(
            string.Empty,
            spec.KeyDataPoints.Select(point => $"<li>{point}</li>"));

        return
            $"<p><strong>{spec.LeadParagraph}</strong></p>" +
            $"<h2>{spec.Section1Heading}</h2>" +
            $"<p>{spec.Section1Body}</p>" +
            $"<figure><img src=\"{spec.InlineImageUrl}\" alt=\"{spec.InlineCaption}\" /><figcaption>{spec.InlineCaption}</figcaption></figure>" +
            $"<blockquote><p>“{spec.QuoteText}” — <em>{spec.QuoteAuthor}</em>.</p></blockquote>" +
            $"<h2>{spec.Section2Heading}</h2>" +
            $"<p>{spec.Section2Body}</p>" +
            $"<h3>Những điểm nhấn và số liệu đáng chú ý</h3>" +
            $"<ul>{bulletItems}</ul>" +
            $"<p>{spec.ClosingParagraph}</p>";
    }
}
