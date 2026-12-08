namespace NewsHub.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NewsHub.Application.Common.Helpers;
using NewsHub.Domain.Common;
using NewsHub.Domain.Entities;
using NewsHub.Domain.Enums;
using NewsHub.Domain.ValueObjects;

/// <summary>
/// Seed mở rộng quy mô lớn (100% Idempotent):
/// - Dọn sạch tiền tố "[Dữ liệu mẫu]" trên các bài viết cũ (nếu có).
/// - 20 tòa soạn báo chí nổi tiếng (Việt Nam & Quốc tế) kèm logo chính thức và chủ biên riêng.
/// - 30 tài khoản độc giả tự nhiên.
/// - 100 bài viết dài chuẩn báo chí (mỗi bài có 1 ảnh bìa + 1 ảnh minh họa thân bài hoàn toàn duy nhất = 200 ảnh không trùng),
///   kèm AI Summary, thẻ dòng sự kiện và phân bổ đều trên toàn bộ chuyên mục & tòa soạn.
/// - ~100 bình luận tự nhiên (2 cấp), ~100 bookmarks, ~100 lịch sử đọc, ~100 lượt theo dõi tòa soạn và ~100 thông báo.
/// </summary>
internal static class BulkEditorialSeedExtensions
{
    private sealed record FamousNewsroomSpec(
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

    private sealed record EditorialArticleSeed(
        string Slug,
        string Title,
        string CategorySlug,
        string TopicDomain,
        string KeyMetric1,
        string KeyMetric2,
        string KeyMetric3,
        string[] Tags,
        ArticleSentiment Sentiment);

    private static readonly FamousNewsroomSpec[] FamousNewsrooms =
    [
        new("VnExpress", "10293841", "0101029381", "vnexpress.net", "Tầng 10, Tòa nhà FPT Tower, Cầu Giấy, Hà Nội", "bientap.vne@newshub.vn", "Nguyễn Thành Trung", "NB-2026-4001", "+84904100001", "Thư ký tòa soạn phụ trách tuyến bài thời sự, kinh tế và công nghệ."),
        new("Báo Tuổi Trẻ", "10293842", "0301029382", "tuoitre.vn", "60A Hoàng Văn Thụ, Phú Nhuận, TP. Hồ Chí Minh", "bientap.tt@newshub.vn", "Lê Hoàng Minh", "NB-2026-4002", "+84904100002", "Phóng viên điều tra và phóng sự đời sống đô thị khu vực phía Nam."),
        new("Báo Thanh Niên", "10293843", "0301029383", "thanhnien.vn", "268-270 Nguyễn Đình Chiểu, Quận 3, TP. Hồ Chí Minh", "bientap.tn@newshub.vn", "Trần Ngọc Mai", "NB-2026-4003", "+84904100003", "Biên tập viên mảng giáo dục, nhịp sống trẻ và văn hóa đương đại."),
        new("Báo Dân Trí", "10293844", "0101029384", "dantri.com.vn", "Nhà số 2 Giảng Võ, Đống Đa, Hà Nội", "bientap.dt@newshub.vn", "Phạm Quang Huy", "NB-2026-4004", "+84904100004", "Chủ biên tuyến bài an sinh xã hội, pháp luật và bạn đọc."),
        new("VietNamNet", "10293845", "0101029385", "vietnamnet.vn", "Tòa nhà C'Land, 156 Xã Đàn 2, Đống Đa, Hà Nội", "bientap.vnn@newshub.vn", "Đỗ Hải Yến", "NB-2026-4005", "+84904100005", "Phóng viên chuyên sâu chính trị, chuyển đổi số và đối ngoại."),
        new("Báo Lao Động", "10293846", "0101029386", "laodong.vn", "Số 6 Phạm Văn Bạch, Cầu Giấy, Hà Nội", "bientap.ld@newshub.vn", "Vũ Mạnh Cường", "NB-2026-4006", "+84904100006", "Biên tập viên kinh tế lao động, bất động sản và hạ tầng giao thông."),
        new("Báo Tiền Phong", "10293847", "0101029387", "tienphong.vn", "15 Hồ Xuân Hương, Hai Bà Trưng, Hà Nội", "bientap.tp@newshub.vn", "Ngô Phương Thảo", "NB-2026-4007", "+84904100007", "Phóng viên văn hóa, giải trí, thể thao và giáo dục đại học."),
        new("CafeF — Tài chính & Chứng khoán", "10293848", "0101029388", "cafef.vn", "Tầng 21, Center Building Hapulico, Thanh Xuân, Hà Nội", "bientap.cafef@newshub.vn", "Hoàng Tuấn Kiệt", "NB-2026-4008", "+84904100008", "Chuyên gia phân tích chứng khoán, ngân hàng và dòng vốn đầu tư."),
        new("VnEconomy — Kinh tế Việt Nam", "10293849", "0101029389", "vneconomy.vn", "96 Hoàng Quốc Việt, Cầu Giấy, Hà Nội", "bientap.vneco@newshub.vn", "Bùi Lan Hương", "NB-2026-4009", "+84904100009", "Biên tập viên kinh tế vĩ mô, xuất nhập khẩu và năng lượng tái tạo."),
        new("Báo Đầu Tư", "10293850", "0101029390", "baodautu.vn", "47 Quán Thánh, Ba Đình, Hà Nội", "bientap.bdt@newshub.vn", "Đinh Công Sơn", "NB-2026-4010", "+84904100010", "Phóng viên FDI, khu công nghiệp, khởi nghiệp và M&A."),
        new("GenK — Công nghệ & Số hóa", "10293851", "0101029391", "genk.vn", "Tầng 17, Tòa nhà Center Building, Thanh Xuân, Hà Nội", "bientap.genk@newshub.vn", "Lý Nhật Minh", "NB-2026-4011", "+84904100011", "Biên tập viên AI, bán dẫn, phần cứng và công nghệ tiêu dùng."),
        new("Sài Gòn Giải Phóng", "10293852", "0301029392", "sggp.org.vn", "432-434 Nguyễn Thị Minh Khai, Quận 3, TP. Hồ Chí Minh", "bientap.sggp@newshub.vn", "Trịnh Bảo Ngọc", "NB-2026-4012", "+84904100012", "Phóng viên đô thị thông minh, metro và văn hóa Nam Bộ."),
        new("Báo Chính Phủ", "10293853", "0101029393", "baochinhphu.vn", "16 Lê Hồng Phong, Ba Đình, Hà Nội", "bientap.bcp@newshub.vn", "Tạ Đức Anh", "NB-2026-4013", "+84904100013", "Biên tập viên chính sách công, cải cách hành chính và dữ liệu quốc gia."),
        new("VTV News", "10293854", "0101029394", "vtv.vn", "43 Nguyễn Chí Thanh, Ba Đình, Hà Nội", "bientap.vtv@newshub.vn", "Phan Thùy Linh", "NB-2026-4014", "+84904100014", "Biên tập viên truyền hình số, thể thao và tin tức quốc tế."),
        new("Reuters Việt Nam", "10293855", "0101029395", "reuters.com", "30 St Mary Axe, London / Văn phòng đại diện Hà Nội", "desk.reuters@newshub.vn", "Nguyễn Quốc Khánh", "NB-2026-4015", "+84904100015", "Phóng viên kinh tế toàn cầu, chuỗi cung ứng và địa chính trị."),
        new("Bloomberg Markets", "10293856", "0301029396", "bloomberg.com", "731 Lexington Avenue, New York / Chi nhánh Đông Nam Á", "desk.bloomberg@newshub.vn", "Trần Minh Châu", "NB-2026-4016", "+84904100016", "Chuyên viên phân tích thị trường tài chính quốc tế và hàng hóa."),
        new("BBC News Tiếng Việt", "10293857", "0101029397", "bbc.com", "Broadcasting House, London, Vương quốc Anh", "desk.bbc@newshub.vn", "Lê Văn Đức", "NB-2026-4017", "+84904100017", "Biên tập viên phân tích quốc tế, khoa học khí hậu và sức khỏe."),
        new("Nikkei Asia", "10293858", "0301029398", "asia.nikkei.com", "Otemachi, Chiyoda-ku, Tokyo, Nhật Bản", "desk.nikkei@newshub.vn", "Phạm Gia Bảo", "NB-2026-4018", "+84904100018", "Phóng viên chuyên trách công nghiệp châu Á, bán dẫn và xe điện."),
        new("TechCrunch", "10293859", "0101029399", "techcrunch.com", "San Francisco, California, Hoa Kỳ", "desk.techcrunch@newshub.vn", "Đặng Khôi Nguyên", "NB-2026-4019", "+84904100019", "Biên tập viên startup công nghệ, gọi vốn mạo hiểm và AI tạo sinh."),
        new("The Verge", "10293860", "0301029400", "theverge.com", "1201 Connecticut Ave NW, Washington, Hoa Kỳ", "desk.theverge@newshub.vn", "Võ Thanh Tùng", "NB-2026-4020", "+84904100020", "Phóng viên đánh giá thiết bị số, phần mềm và văn hóa internet."),
    ];

    private static readonly EditorialArticleSeed[] HundredArticles =
    [
        // Thời sự & Chính trị & Giao thông & Quốc phòng
        new("ha-noi-van-hanh-trung-tam-dieu-hanh-giao-thong-thong-minh-toan-thanh", "Hà Nội vận hành trung tâm điều hành giao thông thông minh kết nối hơn 600 nút đèn tín hiệu", "thoi-su", "hạ tầng đô thị thông minh", "Giảm 18% thời gian chờ đèn đỏ tại 42 trục hướng tâm vào khung giờ cao điểm.", "Hơn 1.800 camera AI tự động phân tích mật độ dòng xe theo chu kỳ 15 giây.", "Kết nối trực tiếp với hệ thống xe buýt điện và đường sắt đô thị.", ["Đô thị thông minh", "Giao thông Hà Nội"], ArticleSentiment.Positive),
        new("tphcm-mo-rong-mang-luoi-xe-buyt-dien-ket-noi-metro-so-1", "TP.HCM mở thêm 17 tuyến xe buýt điện gom khách kết nối trực tiếp nhà ga Metro số 1", "giao-thong", "giao thông công cộng xanh", "Tần suất chạy xe 6-8 phút/chuyến trong khung giờ cao điểm sáng và chiều.", "Tích hợp thanh toán thẻ ngân hàng không chạm và vé liên thông điện tử.", "Dự kiến phục vụ hơn 45.000 lượt hành khách mỗi ngày từ quý II.", ["Metro số 1", "Xe buýt điện"], ArticleSentiment.Positive),
        new("cao-toc-bac-nam-hoan-thien-he-thong-tram-dung-nghi-va-sac-nhanh", "Cao tốc Bắc - Nam đồng loạt đưa vào khai thác chuỗi trạm dừng nghỉ tích hợp trụ sạc nhanh", "giao-thong", "hạ tầng cao tốc quốc gia", "Bổ sung 24 trạm dừng nghỉ đạt chuẩn dọc tuyến từ Nghệ An đến Bình Thuận.", "Mỗi trạm bố trí tối thiểu 12 trụ sạc công suất 150-250 kW cho ô tô điện.", "Giảm 30% tình trạng dừng đỗ khẩn cấp sai quy định trên làn đường.", ["Cao tốc Bắc Nam", "Hạ tầng xe điện"], ArticleSentiment.Positive),
        new("cai-cach-thu-tuc-hanh-chinh-lien-thong-du-lieu-dat-dai-va-thue", "Liên thông dữ liệu đất đai và thuế điện tử rút ngắn thời gian cấp sổ đỏ xuống còn 3 ngày", "chinh-tri", "cải cách hành chính công", "100% hồ sơ chuyển nhượng quyền sử dụng đất tại 18 tỉnh thành xử lý trực tuyến.", "Loại bỏ 5 loại giấy tờ sao y công chứng nhờ khai thác cơ sở dữ liệu quốc gia.", "Tỷ lệ hài lòng của người dân và doanh nghiệp đạt mức 94,6%.", ["Cải cách hành chính", "Chính phủ số"], ArticleSentiment.Positive),
        new("da-nang-trien-khai-mang-luoi-cam-bien-canh-bao-ngap-ung-thoi-gian-thuc", "Đà Nẵng lắp đặt mạng lưới cảm biến mực nước cảnh báo ngập úng theo thời gian thực", "thoi-su", "ứng phó biến đổi khí hậu đô thị", "85 điểm trũng thấp trọng yếu được giám sát liên tục 24/7 qua nền tảng IoT.", "Cảnh báo đẩy tự động tới điện thoại người dân trước khi ngập sâu 20 cm.", "Hỗ trợ lực lượng cứu hộ điều tiết giao thông nhanh hơn 40%.", ["Đà Nẵng", "Cảnh báo thiên tai"], ArticleSentiment.Positive),
        new("hai-quan-thong-quan-tu-dong-bang-ai-tai-cang-cat-lai-va-lach-huyen", "Hải quan ứng dụng AI phân luồng container giúp rút ngắn 35% thời gian thông quan cảng biển", "chinh-tri", "hiện đại hóa hải quan", "Hơn 1,2 triệu tờ khai xuất nhập khẩu mỗi tháng được kiểm tra rủi ro tự động.", "Giảm chi phí lưu bãi và chờ tàu cho doanh nghiệp logistics khoảng 1.400 tỷ đồng/năm.", "Tăng độ chính xác phát hiện gian lận xuất xứ hàng hóa lên 92%.", ["Logistics Việt Nam", "Chuyển đổi số"], ArticleSentiment.Positive),
        new("tang-cuong-tuan-tra-bao-ve-ngu-truong-va-ho-tro-ngu-dan-vuon-khoi", "Lực lượng chấp pháp trên biển tăng cường tuần tra, hỗ trợ ngư dân vươn khơi an toàn", "quoc-phong", "chủ quyền biển đảo và ngư trường", "Triển khai 120 chuyến tàu tuần tra kết hợp hỗ trợ y tế và nhiên liệu trên biển.", "Hơn 98% tàu cá xa bờ duy trì tín hiệu giám sát hành trình VMS ổn định.", "Tổ chức tập huấn phòng chống bão và cứu nạn cho 4.500 thuyền trưởng.", ["Biển đảo Việt Nam", "Quốc phòng an ninh"], ArticleSentiment.Positive),
        new("cong-nghiep-quoc-phong-lam-chu-cong-nghe-radar-va-thiet-bi-bay-khong-nguoi-lai", "Bước tiến mới trong làm chủ công nghệ radar tầm trung và thiết bị bay không người lái cứu hộ", "quoc-phong", "công nghiệp quốc phòng lưỡng dụng", "Tỷ lệ nội địa hóa linh kiện cơ khí chính xác và phần mềm xử lý tín hiệu đạt trên 75%.", "Ứng dụng lưỡng dụng trong tìm kiếm cứu nạn miền núi và giám sát cháy rừng.", "Mở rộng hợp tác nghiên cứu với các viện hàn lâm và đại học kỹ thuật trọng điểm.", ["Công nghiệp quốc phòng", "Công nghệ lưỡng dụng"], ArticleSentiment.Positive),
        new("nguoi-dan-kien-nghi-xu-ly-diem-den-tieng-on-tai-khu-dan-cu-do-thi", "Bạn đọc phản ánh tình trạng ô nhiễm tiếng ồn về đêm: Cần cơ chế đo đạc và xử phạt dứt điểm", "ban-doc", "đời sống dân sinh đô thị", "Hơn 3.200 lượt phản ánh qua đường dây nóng trong 6 tháng đầu năm liên quan đến tiếng ồn.", "Đề xuất trang bị thiết bị đo độ ồn chuẩn hóa cho tổ công tác cấp phường, xã.", "Nhiều khu dân cư thí điểm quy ước giờ yên tĩnh sau 22h mang lại hiệu quả rõ rệt.", ["Bạn đọc phản ánh", "Văn minh đô thị"], ArticleSentiment.Neutral),
        new("nang-cap-mang-luoi-cap-nuoc-sach-vung-ven-dong-bang-song-cuu-long", "Đầu tư 4.200 tỷ đồng nâng cấp hệ thống trữ ngọt và cấp nước sạch cho vùng ven ĐBSCL", "thoi-su", "an ninh nguồn nước miền Tây", "Xây dựng 6 hồ chứa nước ngọt liên vùng phục vụ hơn 650.000 hộ dân mùa khô.", "Lắp đặt hệ thống cảm biến độ mặn tự động đóng mở cống ngăn mặn.", "Giảm 50% chi phí vận chuyển nước sinh hoạt khẩn cấp vào cao điểm hạn mặn.", ["Đồng bằng sông Cửu Long", "Nước sạch"], ArticleSentiment.Positive),

        // Thế giới & Kinh tế & Chứng khoán & Tài chính - Ngân hàng & Kinh doanh
        new("chuoi-cung-ung-ban-dan-dong-nam-a-hut-dong-von-fdi-ky-luc", "Chuỗi cung ứng bán dẫn Đông Nam Á hút dòng vốn FDI kỷ lục trong làn sóng dịch chuyển mới", "the-gioi", "công nghiệp bán dẫn toàn cầu", "Tổng vốn cam kết vào khâu đóng gói và kiểm thử chip tại ASEAN tăng 31%.", "Việt Nam, Malaysia và Singapore hình thành tam giác cung ứng nhân lực kỹ sư.", "Các tập đoàn lớn ưu tiên tiêu chuẩn điện sạch trong nhà máy mới.", ["Bán dẫn 2026", "FDI Đông Nam Á"], ArticleSentiment.Positive),
        new("ngan-hang-trung-uong-chau-au-giu-nhip-lai-suat-can-trong-truoc-ap-luc-dich-vu", "Ngân hàng Trung ương châu Âu duy trì lộ trình lãi suất thận trọng giữa biến động giá dịch vụ", "the-gioi", "chính sách tiền tệ quốc tế", "Lạm phát lõi khu vực Eurozone neo quanh ngưỡng 2,3% trong quý gần nhất.", "Doanh nghiệp xuất khẩu châu Á theo sát biến động tỷ giá EUR/USD.", "Thị trường trái phiếu chính phủ châu Âu ghi nhận thanh khoản cải thiện.", ["Kinh tế châu Âu", "Lãi suất toàn cầu"], ArticleSentiment.Neutral),
        new("nhat-ban-day-manh-hop-tac-chuyen-doi-xanh-va-dao-tao-nhan-luc-so-tai-viet-nam", "Nhật Bản mở rộng gói hợp tác chuyển đổi xanh và đào tạo 10.000 kỹ sư công nghệ tại Việt Nam", "the-gioi", "hợp tác kinh tế Việt - Nhật", "Hơn 60 doanh nghiệp Nhật Bản tham gia chương trình liên kết đào tạo thực hành.", "Ưu tiên các lĩnh vực năng lượng hydro, cảng biển xanh và phần mềm ô tô.", "Kim ngạch thương mại song phương dự báo tăng trưởng hai chữ số.", ["Việt Nam - Nhật Bản", "Kinh tế xanh"], ArticleSentiment.Positive),
        new("kinh-te-viet-nam-quy-moi-tang-truong-an-tuong-nho-che-bien-che-tao-va-dich-vu", "Kinh tế Việt Nam tăng tốc nhờ đầu kéo công nghiệp chế biến chế tạo và xuất khẩu nông sản", "kinh-te", "kinh tế vĩ mô Việt Nam", "Chỉ số sản xuất công nghiệp (IIP) tăng 9,4% so với cùng kỳ năm trước.", "Xuất siêu hàng hóa duy trì trên 14 tỷ USD với nhóm điện tử dẫn đầu.", "Giải ngân đầu tư công đạt tiến độ cao nhất trong vòng 4 năm qua.", ["Kinh tế vĩ mô", "Xuất khẩu Việt Nam"], ArticleSentiment.Positive),
        new("xuat-khau-det-may-va-da-giay-chuyen-huong-sang-don-hang-tuan-hoan-gia-tri-cao", "Doanh nghiệp dệt may, da giày thắng lớn nhờ chuyển dịch sớm sang đơn hàng tái chế tiêu chuẩn EU", "kinh-doanh", "sản xuất xuất khẩu bền vững", "Biên lợi nhuận đơn hàng đạt chuẩn truy xuất carbon cao hơn 12-15%.", "Hơn 35% nhà máy lớn đã lắp đặt điện mặt trời áp mái phục vụ sản xuất.", "Đơn hàng xuất khẩu sang EU và Bắc Mỹ đã phủ kín hết quý III.", ["Dệt may xanh", "Xuất khẩu EU"], ArticleSentiment.Positive),
        new("vn-index-vuot-vung-can-tam-ly-nho-dong-tien-nhom-ngan-hang-va-cong-nghe", "VN-Index bứt phá vùng cản tâm lý khi thanh khoản nhóm ngân hàng và công nghệ tăng vọt", "chung-khoan", "thị trường chứng khoán Việt Nam", "Giá trị giao dịch khớp lệnh trên sàn HOSE vượt mốc 24.500 tỷ đồng/phiên.", "Khối ngoại quay lại mua ròng hơn 1.800 tỷ đồng tại các cổ phiếu vốn hóa lớn.", "Kỳ vọng nâng hạng thị trường thúc đẩy dòng vốn ETF thụ động giải ngân sớm.", ["VN-Index", "Nâng hạng chứng khoán"], ArticleSentiment.Positive),
        new("doanh-nghiep-niem-yet-cong-bo-bao-cao-esg-de-tiep-can-von-ngoai-gia-re", "Doanh nghiệp niêm yết chạy đua chuẩn hóa báo cáo ESG để tiếp cận nguồn vốn quốc tế chi phí thấp", "chung-khoan", "quản trị doanh nghiệp ESG", "Số lượng doanh nghiệp VN30 công bố báo cáo phát triển bền vững độc lập tăng gấp đôi.", "Lãi suất vay tín dụng xanh thấp hơn mặt bằng thông thường 0,5-1,2%/năm.", "Nhà đầu tư tổ chức xem chỉ số minh bạch dữ liệu là tiêu chí lọc bắt buộc.", ["Báo cáo ESG", "Thị trường vốn"], ArticleSentiment.Positive),
        new("ngan-hang-mo-open-banking-thuc-day-thanh-toan-khong-tien-mat-tai-cho-truyen-thong", "Ngân hàng mở (Open Banking) và VietQR phủ sóng thanh toán không tiền mặt tới 85% tiểu thương", "tai-chinh-ngan-hang", "tài chính số và ngân hàng mở", "Giao dịch qua mã QR tăng 64% về số lượng trong 12 tháng qua.", "Cơ chế xác thực sinh trắc học giúp giảm 78% vụ lừa đảo chuyển khoản giả mạo.", "Các ngân hàng mở API cho nền tảng kế toán giúp hộ kinh doanh vay vốn dễ hơn.", ["Open Banking", "Thanh toán không tiền mặt"], ArticleSentiment.Positive),
        new("tin-dung-xanh-vuot-moc-ky-luc-uu-tien-dien-gio-va-nha-xuong-tiet-kiem-nang-luong", "Dư nợ tín dụng xanh tăng tốc mạnh, dòng vốn ưu tiên chảy vào điện gió và logistics phát thải thấp", "tai-chinh-ngan-hang", "tín dụng xanh ngân hàng", "Tổng dư nợ tín dụng xanh toàn hệ thống vượt 720.000 tỷ đồng.", "Ngân hàng xây dựng bộ tiêu chí thẩm định rủi ro môi trường tự động.", "Doanh nghiệp vừa và nhỏ được hỗ trợ tư vấn kiểm kê khí nhà kính miễn phí.", ["Tín dụng xanh", "Tài chính bền vững"], ArticleSentiment.Positive),
        new("ban-le-hien-dai-tai-cau-truc-chuoi-cua-hang-tien-loi-ket-hop-giao-nhanh-30-phut", "Cuộc đua bán lẻ hiện đại: Chuỗi siêu thị tối ưu kho mini để giao hàng thực phẩm tươi trong 30 phút", "kinh-doanh", "thương mại bán lẻ đa kênh", "Tỷ trọng đơn hàng trực tuyến chiếm 22% tổng doanh thu của các chuỗi lớn.", "Ứng dụng dự báo nhu cầu bằng AI giúp giảm 19% tỷ lệ hao hụt rau củ tươi.", "Người tiêu dùng thành thị ưu tiên nguồn gốc sản phẩm có mã QR truy xuất.", ["Bán lẻ đa kênh", "Thương mại điện tử"], ArticleSentiment.Positive),

        // Công nghệ, Chuyển đổi số, Khởi nghiệp, Khoa học, Xe
        new("kien-truc-ai-agent-trong-doanh-nghiep-tu-thu-nghiem-den-van-hanh-thuc-te", "AI Agent trong doanh nghiệp Việt: Bài học chuyển từ bản thử nghiệm sang vận hành chuẩn sản xuất", "cong-nghe", "trí tuệ nhân tạo doanh nghiệp", "68% dự án AI thất bại ở khâu làm sạch dữ liệu chứ không phải do mô hình yếu.", "Kiến trúc RAG kết hợp kiểm soát quyền truy cập giúp giảm ảo giác xuống dưới 3%.", "Chi phí suy luận giảm mạnh nhờ kết hợp mô hình nhỏ chuyên biệt cho từng tác vụ.", ["AI Agent", "Kiến trúc RAG"], ArticleSentiment.Positive),
        new("xu-huong-thiet-ke-he-thong-chiu-tai-cao-voi-redis-va-postgresql", "Thiết kế hệ thống chịu tải hàng chục nghìn truy cập: Kinh nghiệm kết hợp PostgreSQL và Redis", "cong-nghe", "kỹ thuật phần mềm backend", "Áp dụng Redis Lua Script loại bỏ hoàn toàn lỗi mất dữ liệu (Lost Update) khi ghi đồng thời.", "Tách biệt Connection Pooler cho API và Session Mode cho Background Worker.", "Tối ưu truy vấn chỉ mục giúp giảm thời gian phản hồi P95 xuống dưới 45ms.", ["Kỹ thuật Backend", "Redis & PostgreSQL"], ArticleSentiment.Positive),
        new("an-ninh-mang-doanh-nghiep-phong-thu-tan-cong-lua-dao-deepfake-giong-noi", "Cảnh báo làn sóng giả mạo giọng nói và hình ảnh bằng AI nhằm vào bộ phận tài chính doanh nghiệp", "cong-nghe", "an ninh mạng doanh nghiệp", "Số vụ tấn công giả mạo lãnh đạo qua cuộc gọi video tăng gấp 3 lần trong khu vực.", "Doanh nghiệp bắt buộc áp dụng quy trình xác thực đa kênh cho lệnh chuyển tiền lớn.", "Giải pháp phát hiện dấu vết âm thanh tổng hợp đang được tích hợp vào tổng đài.", ["An ninh mạng", "Chống Deepfake"], ArticleSentiment.Negative),
        new("trung-tam-du-lieu-sieu-quy-mo-tai-viet-nam-tang-toc-ha-tang-gpu-cho-ai", "Làn sóng đầu tư trung tâm dữ liệu siêu quy mô đáp ứng nhu cầu hạ tầng GPU huấn luyện AI", "chuyen-doi-so", "hạ tầng điện toán đám mây", "Công suất điện thiết kế cho các data center mới tăng thêm 220 MW trong hai năm.", "Công nghệ làm mát bằng chất lỏng giúp giảm 30% điện năng tiêu thụ hệ thống.", "Đáp ứng yêu cầu lưu trữ dữ liệu trong nước cho lĩnh vực ngân hàng và y tế.", ["Trung tâm dữ liệu", "Hạ tầng AI"], ArticleSentiment.Positive),
        new("nha-may-thong-minh-ung-dung-thi-giac-may-tinh-kiem-tra-loi-san-pham-tu-dong", "Nhà máy Việt Nam ứng dụng thị giác máy tính phát hiện lỗi linh kiện chính xác 99,7%", "chuyen-doi-so", "sản xuất thông minh công nghiệp 4.0", "Tốc độ kiểm tra đạt 450 sản phẩm/phút, gấp 6 lần kiểm tra thủ công bằng mắt thường.", "Giảm tỷ lệ hàng lỗi xuất xưởng xuống dưới 0,15%.", "Dữ liệu lỗi được phản hồi ngược giúp kỹ sư tinh chỉnh khuôn ép theo thời gian thực.", ["Nhà máy thông minh", "Computer Vision"], ArticleSentiment.Positive),
        new("startup-cong-nghe-nong-nghiep-viet-nam-goi-von-thanh-cong-mo-rong-sang-asean", "Startup công nghệ nông nghiệp Việt gọi vốn thành công 12 triệu USD nhờ nền tảng cảm biến đất", "khoi-nghiep", "hệ sinh thái khởi nghiệp đổi mới sáng tạo", "Hệ thống giúp nông hộ tiết kiệm 28% lượng nước tưới và 20% phân bón hóa học.", "Kết nối trực tiếp hơn 15.000 ha vùng trồng sầu riêng, cà phê với nhà xuất khẩu.", "Kế hoạch mở rộng triển khai sang Thái Lan và Indonesia trong quý tới.", ["Khởi nghiệp Việt", "AgriTech"], ArticleSentiment.Positive),
        new("quy-dau-tu-mao-hiem-uu-tien-startup-co-doanh-thu-thuc-va-bai-toan-b2b", "Khẩu vị quỹ đầu tư mạo hiểm thay đổi: Ưu tiên startup B2B có dòng tiền dương bền vững", "khoi-nghiep", "gọi vốn đầu tư mạo hiểm", "Tỷ trọng thương vụ vòng Seed và Series A tập trung vào SaaS, y tế số và năng lượng.", "Thời gian thẩm định hồ sơ kéo dài hơn nhưng định giá thực chất hơn trước.", "Các nhà sáng lập chú trọng mở rộng thị trường khu vực ngay từ năm thứ hai.", ["Đầu tư mạo hiểm", "Startup B2B"], ArticleSentiment.Neutral),
        new("dot-pha-pin-the-ran-tang-pham-vi-di-chuyen-xe-dien-len-hon-1000-km", "Đột phá công nghệ pin thể rắn: Sạc 10 phút đi được 600 km và tuổi thọ vượt 15 năm", "khoa-hoc", "khoa học vật liệu và lưu trữ năng lượng", "Mật độ năng lượng đạt 420 Wh/kg, cao hơn 45% so với pin lithium-ion hiện hành.", "Loại bỏ hoàn toàn dung môi lỏng dễ cháy, nâng cao độ an toàn va chạm.", "Dự kiến bước vào dây chuyền sản xuất thương mại quy mô nhỏ từ năm 2027.", ["Pin thể rắn", "Khoa học vật liệu"], ArticleSentiment.Positive),
        new("kinh-vien-vong-khong-gian-phat-hien-dau-hieu-khi-quyen-moi-tren-ngoai-hanh-tinh", "Kính viễn vọng không gian ghi nhận tín hiệu khí quyển giàu hơi nước trên ngoại hành tinh mới", "khoa-hoc", "thiên văn học và vũ trụ", "Ngoại hành tinh nằm cách Trái Đất 110 năm ánh sáng trong vùng có thể sinh sống.", "Phân tích quang phổ hồng ngoại xác định sự hiện diện của CO2 và hơi nước.", "Mở ra hướng nghiên cứu mới về sự hình thành khí quyển các hành tinh đá.", ["Thiên văn học", "Khám phá vũ trụ"], ArticleSentiment.Positive),
        new("thi-truong-xe-dien-do-thi-viet-nam-soi-dong-nho-chi-phi-van-hanh-thap", "Xe điện cỡ nhỏ và xe hybrid chiếm hơn 38% doanh số ô tô đô thị nhờ chi phí vận hành tối ưu", "xe", "thị trường ô tô điện hóa", "Chi phí năng lượng trung bình mỗi km của xe điện chỉ bằng 1/3 xe xăng cùng phân khúc.", "Mạng lưới trạm sạc nhanh công cộng tại chung cư và trung tâm thương mại tăng 60%.", "Người mua lần đầu đặc biệt quan tâm tới gói bảo hành pin và dịch vụ cứu hộ 24/7.", ["Ô tô điện", "Thị trường xe"], ArticleSentiment.Positive),
        new("danh-gia-cong-nghe-ho-tro-lai-an-toan-adas-tren-duong-cao-toc-viet-nam", "Trải nghiệm thực tế gói hỗ trợ lái ADAS trên cao tốc Việt Nam: Khi nào công nghệ thực sự hữu ích?", "xe", "công nghệ an toàn ô tô", "Tính năng giữ làn và kiểm soát hành trình thích ứng giúp giảm mệt mỏi rõ rệt trên chặng dài.", "Hệ thống phanh khẩn cấp tự động phản ứng nhanh trong điều kiện mưa lớn.", "Chuyên gia lưu ý tài xế tuyệt đối không rời tay khỏi vô lăng khi đường có vạch kẻ mờ.", ["Công nghệ ADAS", "An toàn giao thông"], ArticleSentiment.Neutral),

        // Pháp luật, Nhà đất, Nông nghiệp, Môi trường
        new("quy-dinh-moi-ve-bao-ve-du-lieu-ca-nhan-va-trach-nhiem-nen-tang-so", "Siết chặt quy định bảo vệ dữ liệu cá nhân: Nền tảng số phải minh bạch quyền xóa lịch sử người dùng", "phap-luat", "pháp lý không gian mạng", "Doanh nghiệp thu thập dữ liệu phải có sự đồng ý tường minh cho từng mục đích sử dụng.", "Tăng mức xử phạt hành chính đối với hành vi mua bán danh sách số điện thoại trái phép.", "Yêu cầu thông báo sự cố rò rỉ dữ liệu trong vòng 72 giờ kể từ khi phát hiện.", ["Bảo vệ dữ liệu cá nhân", "Pháp luật số"], ArticleSentiment.Positive),
        new("toa-an-ap-dung-xet-xu-truc-tuyen-va-cong-khai-ban-an-tren-cong-thong-tin", "Đẩy mạnh xét xử trực tuyến giúp tiết kiệm hàng trăm tỷ đồng chi phí tố tụng mỗi năm", "phap-luat", "cải cách tư pháp số", "Hơn 28.000 phiên tòa trực tuyến được tổ chức đảm bảo an toàn đường truyền và đúng luật.", "Kho án lệ và bản án công khai hỗ trợ luật sư, người dân tra cứu minh bạch.", "Rút ngắn thời gian giải quyết các tranh chấp dân sự, thương mại đơn giản.", ["Cải cách tư pháp", "Pháp luật Việt Nam"], ArticleSentiment.Positive),
        new("phan-khuc-nha-o-xa-hoi-va-can-ho-vua-tui-tien-dan-dat-thanh-khoan-bat-dong-san", "Nhà ở xã hội và căn hộ vừa túi tiền dẫn dắt thanh khoản thị trường bất động sản năm nay", "nha-dat", "thị trường bất động sản ở thực", "Nguồn cung căn hộ tầm giá 2-3 tỷ đồng tại các đô thị vệ tinh tăng 42%.", "Gói tín dụng ưu đãi dành cho người trẻ mua nhà lần đầu ghi nhận tỷ lệ giải ngân tích cực.", "Người mua ưu tiên dự án đã hoàn thiện pháp lý và gần trục giao thông công cộng.", ["Nhà ở xã hội", "Bất động sản 2026"], ArticleSentiment.Positive),
        new("xu-huong-kien-truc-xanh-va-chung-chi-tiet-kiem-nang-luong-tai-cac-khu-do-thi-moi", "Kiến trúc xanh đạt chuẩn EDGE, LEED trở thành tiêu chuẩn mới tại các khu đô thị hiện đại", "nha-dat", "quy hoạch và kiến trúc bền vững", "Thiết kế thông gió tự nhiên và kính cách nhiệt giảm 25% hóa đơn điện điều hòa.", "Tỷ lệ diện tích cây xanh và mặt nước tối thiểu 30% thu hút gia đình trẻ.", "Giá trị cho thuê và chuyển nhượng các dự án xanh ổn định hơn 8-10%.", ["Kiến trúc xanh", "Đô thị bền vững"], ArticleSentiment.Positive),
        new("nong-nghiep-cong-nghe-cao-lam-dong-xuat-khau-rau-hoa-chuan-globalgap", "Nông nghiệp công nghệ cao Lâm Đồng mở rộng xuất khẩu rau hoa chuẩn GlobalGAP sang Nhật và Hàn", "nong-nghiep", "nông nghiệp công nghệ cao", "Hơn 65.000 ha canh tác áp dụng tưới nhỏ giọt tự động và nhà kính kiểm soát vi khí hậu.", "Giá trị thu hoạch bình quân đạt trên 450 triệu đồng/ha/năm.", "Mã số vùng trồng điện tử giúp thông quan nông sản tươi trong vòng 12 giờ.", ["Nông nghiệp công nghệ cao", "Xuất khẩu nông sản"], ArticleSentiment.Positive),
        new("de-an-1-trieu-hecta-lua-chat-luong-cao-giam-phat-thai-mang-lai-loi-nhuan-kep", "Đề án 1 triệu ha lúa chất lượng cao giảm phát thải giúp nông dân tăng lợi nhuận thêm 20%", "nong-nghiep", "nông nghiệp xanh giảm phát thải", "Quy trình tưới ướt khô xen kẽ giúp giảm 30% lượng giống gieo sạ và phân đạm.", "Thu gom rơm rạ làm nấm và phân hữu cơ thay vì đốt đồng gây ô nhiễm.", "Mở ra cơ hội bán tín chỉ carbon nông nghiệp cho thị trường quốc tế.", ["Lúa giảm phát thải", "Tín chỉ carbon"], ArticleSentiment.Positive),
        new("mo-hinh-kinh-te-tuan-hoan-tai-che-nhua-tai-cac-khu-cong-nghiep-phia-nam", "Khu công nghiệp sinh thái đẩy mạnh tái chế nước thải và nhựa công nghiệp theo mô hình tuần hoàn", "moi-truong", "kinh tế tuần hoàn và bảo vệ môi trường", "Tỷ lệ tái sử dụng nước thải sau xử lý cho tưới cây và làm mát đạt trên 40%.", "Giảm hàng chục nghìn tấn rác thải nhựa chôn lấp mỗi năm.", "Giúp doanh nghiệp sản xuất đáp ứng cơ chế điều chỉnh biên giới carbon (CBAM).", ["Kinh tế tuần hoàn", "Môi trường xanh"], ArticleSentiment.Positive),
        new("phuc-hoi-rung-ngap-man-ven-bien-la-chan-tu-nhien-chong-xoi-lo-va-hap-thu-carbon", "Phục hồi rừng ngập mặn ven biển: Lá chắn tự nhiên chống xói lở và hấp thụ carbon gấp 4 lần rừng thường", "moi-truong", "bảo tồn hệ sinh thái ven biển", "Hơn 3.500 ha rừng ngập mặn mới được trồng tại Cà Mau, Bến Tre và Quảng Ninh.", "Tạo sinh kế bền vững từ mô hình nuôi tôm sinh thái dưới tán rừng.", "Góp phần giảm chiều cao sóng bão tới 60% khi đổ bộ vào đê biển.", ["Rừng ngập mặn", "Chống biến đổi khí hậu"], ArticleSentiment.Positive),

        // Giáo dục, Sức khỏe, Đời sống, Gia đình, Tâm lý - Kỹ năng, Ẩm thực, Du lịch
        new("dai-hoc-viet-nam-tich-hop-ai-va-du-an-thuc-te-vao-chuong-trinh-dao-tao-ky-su", "Nhiều trường đại học cập nhật chương trình đào tạo: Sinh viên làm dự án doanh nghiệp từ năm hai", "giao-duc", "đổi mới giáo dục đại học", "Tăng thời lượng thực hành và thực tập hưởng lương lên 35% tổng tín chỉ.", "Tích hợp học phần đạo đức AI, phân tích dữ liệu vào cả các ngành kinh tế, báo chí.", "Tỷ lệ sinh viên có việc làm đúng chuyên ngành sau 6 tháng tốt nghiệp đạt 91%.", ["Giáo dục đại học", "Nhân lực công nghệ"], ArticleSentiment.Positive),
        new("phuong-phap-hoc-ngoai-ngu-ket-hop-tro-ly-ai-cho-hoc-sinh-vung-sau", "Đưa trợ lý luyện phát âm AI về trường học vùng cao giúp rút ngắn khoảng cách học tiếng Anh", "giao-duc", "bình đẳng tiếp cận giáo dục số", "Hơn 180 trường phổ thông vùng sâu được trang bị phòng học kết nối internet băng rộng.", "Học sinh thực hành giao tiếp 1-1 mỗi ngày với phản hồi sửa lỗi tức thì.", "Giáo viên giảm 40% thời gian chấm bài tập cơ bản để tập trung kèm cặp học sinh.", ["Giáo dục số", "Tiếng Anh học đường"], ArticleSentiment.Positive),
        new("benh-vien-tuyen-cuoi-ung-dung-robot-phau-thuat-it-xam-lan-va-benh-an-dien-tu", "Bệnh viện tuyến cuối mở rộng phẫu thuật robot ít xâm lấn, rút ngắn một nửa thời gian nằm viện", "suc-khoe", "y học hiện đại và chuyển đổi số y tế", "Độ chính xác thao tác đạt mức dưới 1 mm, giảm thiểu mất máu trong ca mổ phức tạp.", "Hơn 150 bệnh viện hoàn tất liên thông bệnh án điện tử và sổ sức khỏe VNeID.", "Giảm tình trạng bệnh nhân phải làm lại xét nghiệm khi chuyển tuyến.", ["Y học hiện đại", "Bệnh án điện tử"], ArticleSentiment.Positive),
        new("canh-bao-tre-hoa-benh-ly-tim-mach-va-roi-loan-giac-ngu-o-nguoi-lam-van-phong", "Bác sĩ cảnh báo xu hướng trẻ hóa bệnh lý tim mạch và rối loạn giấc ngủ ở dân văn phòng dưới 35 tuổi", "suc-khoe", "y tế dự phòng và sức khỏe cộng đồng", "Tỷ lệ người trẻ tăng huyết áp và rối loạn mỡ máu tăng 22% trong 5 năm qua.", "Thói quen thức khuya dùng màn hình và ít vận động là nguyên nhân hàng đầu.", "Khuyến nghị khám sức khỏe định kỳ 6 tháng/lần và duy trì 150 phút vận động/tuần.", ["Sức khỏe văn phòng", "Y tế dự phòng"], ArticleSentiment.Negative),
        new("xu-huong-song-toi-gian-va-tieu-dung-ben-vung-cua-gia-dinh-tre-thanh-thi", "Gia đình trẻ thành thị chuyển sang lối sống tối giản: Ưu tiên chất lượng không gian và sức khỏe tinh thần", "doi-song", "phong cách sống hiện đại", "Chi tiêu cho thực phẩm hữu cơ, thể thao và du lịch thiên nhiên tăng 30%.", "Mô hình trao đổi đồ dùng gia đình và tái sử dụng đồ trẻ em phát triển mạnh.", "Giảm áp lực tài chính tiêu dùng nhanh, tăng tỷ lệ tích lũy dài hạn.", ["Lối sống tối giản", "Đời sống đô thị"], ArticleSentiment.Positive),
        new("nghe-thuat-dong-hanh-cung-con-trong-ky-nguyen-mang-xa-hoi-va-thiet-bi-so", "Đồng hành cùng con trong kỷ nguyên số: Thay vì cấm đoán, cha mẹ cần thiết lập quy tắc minh bạch", "gia-dinh", "giáo dục gia đình hiện đại", "Trẻ em độ tuổi tiểu học dành trung bình 2,4 giờ/ngày trước màn hình nếu không kiểm soát.", "Xây dựng khung giờ không thiết bị trong bữa cơm và trước khi ngủ 1 tiếng.", "Khuyến khích hoạt động đọc sách, thể thao và trò chuyện trực tiếp cuối tuần.", ["Nuôi dạy con", "Gia đình số"], ArticleSentiment.Neutral),
        new("ky-nang-quan-ly-nang-luong-va-chong-kiet-suc-burnout-cho-nhan-su-cong-nghe", "Chống kiệt sức nghề nghiệp (Burnout): Bí quyết giữ nhịp làm việc sâu mà không đánh đổi sức khỏe", "tam-ly-ky-nang", "sức khỏe tinh thần và hiệu suất", "Áp dụng kỹ thuật làm việc theo khối thời gian (Deep Work) tăng hiệu suất thêm 35%.", "Thiết lập ranh giới rõ ràng giữa giờ làm việc và thời gian nghỉ ngơi cá nhân.", "Nhiều doanh nghiệp bổ sung chương trình tham vấn tâm lý miễn phí cho nhân viên.", ["Sức khỏe tinh thần", "Kỹ năng làm việc"], ArticleSentiment.Positive),
        new("ban-do-am-thuc-duong-pho-viet-nam-thu-hut-du-khach-quoc-te-nho-su-nguyen-ban", "Ẩm thực đường phố Việt Nam tiếp tục ghi dấu ấn quốc tế nhờ giữ trọn hương vị bản địa", "am-thuc", "văn hóa ẩm thực Việt Nam", "Phở, bún chả, bánh mì và cà phê phin lọt top trải nghiệm được du khách tìm kiếm nhiều nhất.", "Các tuyến phố ẩm thực đêm tại Hà Nội, Huế, TP.HCM nâng chuẩn vệ sinh an toàn thực phẩm.", "Thế hệ đầu bếp trẻ sáng tạo thực đơn kết hợp nông sản địa phương theo mùa.", ["Ẩm thực Việt Nam", "Du lịch ẩm thực"], ArticleSentiment.Positive),
        new("du-lich-xanh-va-trai-nghiem-cong-dong-len-ngoi-tai-tay-bac-va-tay-nguyen", "Du lịch xanh gắn với văn hóa bản địa bùng nổ tại Tây Bắc và Tây Nguyên mùa cao điểm", "du-lich", "du lịch bền vững và cộng đồng", "Lượng khách quốc tế lựa chọn homestay sinh thái và trekking tăng 48%.", "Người dân địa phương tăng thu nhập ổn định nhờ trực tiếp cung cấp dịch vụ hướng dẫn.", "Các điểm đến áp dụng quy định hạn chế rác thải nhựa dùng một lần.", ["Du lịch xanh", "Khám phá Việt Nam"], ArticleSentiment.Positive),
        new("the-he-gen-z-va-xu-huong-nghe-nghiep-tu-do-ket-hop-du-lich-lam-viec-tu-xa", "Làn sóng làm việc từ xa (Workation): Vì sao Đà Nẵng và Hội An thu hút mạnh cộng đồng Digital Nomad?", "nhip-song-tre", "xu hướng việc làm thế hệ trẻ", "Chi phí sinh hoạt hợp lý, hạ tầng internet tốc độ cao và môi trường sống an toàn.", "Hàng loạt không gian làm việc chung (co-working space) mở rộng quy mô ven biển.", "Thúc đẩy giao lưu khởi nghiệp giữa nhân sự trẻ trong nước và chuyên gia quốc tế.", ["Nhịp sống trẻ", "Làm việc từ xa"], ArticleSentiment.Positive),

        // Văn hóa, Sách & Tri thức, Giải trí, Điện ảnh, Âm nhạc, Thể thao, Bóng đá
        new("so-hoa-di-san-kien-truc-co-bang-cong-nghe-quet-laser-3d-tai-hue-va-hoi-an", "Số hóa 3D toàn bộ quần thể di tích cố đô Huế và phố cổ Hội An phục vụ bảo tồn và triển lãm số", "van-hoa", "bảo tồn di sản văn hóa số", "Hơn 120 công trình kiến trúc cổ được lưu trữ dữ liệu hình học chính xác tới từng milimet.", "Du khách toàn cầu có thể tham quan bảo tàng ảo độ phân giải cao trực tuyến.", "Cung cấp hồ sơ khoa học chuẩn xác cho công tác trùng tu lâu dài.", ["Di sản Việt Nam", "Bảo tàng số"], ArticleSentiment.Positive),
        new("van-hoa-doc-tro-lai-manh-me-voi-su-song-hanh-cua-sach-giay-va-sach-noi", "Thị trường xuất bản khởi sắc: Sách giấy, sách nói và cộng đồng câu lạc bộ đọc sách cùng tăng trưởng", "sach-tri-thuc", "văn hóa đọc và xuất bản", "Doanh thu mảng sách nói và sách điện tử bản quyền tăng trưởng 34% trong năm qua.", "Các đường sách và hội sách cuối tuần thu hút hàng trăm nghìn bạn đọc trẻ.", "Dòng sách lịch sử, khoa học phổ thông và kỹ năng tư duy chiếm tỷ trọng lớn nhất.", ["Văn hóa đọc", "Sách & Tri thức"], ArticleSentiment.Positive),
        new("dien-anh-viet-nam-but-pha-phong-ve-nho-kich-ban-gan-gui-doi-song-va-ky-xao-chuan-quoc-te", "Điện ảnh Việt bứt phá doanh thu phòng vé khi nhà làm phim đầu tư mạnh vào kịch bản và âm thanh", "dien-anh", "công nghiệp điện ảnh Việt Nam", "Tỷ trọng phim nội địa đạt hơn 44% tổng doanh thu phòng vé trong 6 tháng đầu năm.", "Nhiều tác phẩm mang chất liệu lịch sử và gia đình tạo hiệu ứng truyền miệng tích cực.", "Các đạo diễn trẻ mạnh dạn đưa phim tham dự các liên hoan phim quốc tế uy tín.", ["Điện ảnh Việt", "Phòng vé 2026"], ArticleSentiment.Positive),
        new("lan-song-concert-am-nhac-quy-mo-lon-thuc-day-cong-nghiep-bieu-dien-va-du-lich", "Bùng nổ đại nhạc hội quy mô hàng chục nghìn khán giả: Động lực mới cho công nghiệp văn hóa", "am-nhac", "công nghiệp biểu diễn âm nhạc", "Mỗi đêm diễn lớn thu hút 30.000-45.000 khán giả, kéo theo công suất phòng khách sạn đạt 95%.", "Hệ thống bán vé điện tử chống đầu cơ và công nghệ sân khấu đạt chuẩn khu vực.", "Nghệ sĩ Việt ngày càng chú trọng kết hợp âm nhạc dân gian với phối khí hiện đại.", ["Âm nhạc Việt", "Công nghiệp văn hóa"], ArticleSentiment.Positive),
        new("chuong-trinh-giai-tri-thuc-te-chuyen-huong-khai-thac-gia-tri-nghe-thuat-va-van-hoa-vung-mien", "Truyền hình thực tế đổi mới mạnh mẽ: Khán giả ưu ái nội dung tôn vinh nghề truyền thống và văn hóa", "giai-tri", "xu hướng giải trí đương đại", "Các chương trình tôn vinh nghệ nhân và ẩm thực địa phương dẫn đầu lượng xem đa nền tảng.", "Giảm dần các chiêu trò gây tranh cãi, tập trung vào chiều sâu câu chuyện nhân vật.", "Tạo hiệu ứng tích cực quảng bá sản phẩm làng nghề tới giới trẻ.", ["Giải trí văn minh", "Văn hóa vùng miền"], ArticleSentiment.Positive),
        new("v-league-ap-dung-dong-bo-cong-nghe-var-nang-cao-chat-luong-chuyen-mon-giai-dau", "V-League phủ sóng công nghệ VAR tại toàn bộ vòng đấu giúp nâng tầm chất lượng chuyên môn", "bong-da", "bóng đá chuyên nghiệp Việt Nam", "Thời gian bóng lăn thực tế trung bình mỗi trận tăng thêm 6,5 phút.", "Giảm hơn 70% các tình huống tranh cãi nghiêm trọng liên quan đến việt vị và phạt đền.", "Lượng khán giả đến sân bình quân tăng 18% nhờ tính công bằng và kịch tính cao.", ["V-League", "Công nghệ VAR"], ArticleSentiment.Positive),
        new("hoc-vien-bong-da-tre-viet-nam-day-manh-dinh-duong-the-thao-va-y-hoc-phuc-hoi", "Các lò đào tạo bóng đá trẻ đầu tư bài bản vào dinh dưỡng khoa học và y học thể thao", "bong-da", "đào tạo bóng đá trẻ", "Chiều cao trung bình lứa cầu thủ U19 tăng thêm 3,2 cm so với thế hệ 10 năm trước.", "Áp dụng theo dõi giấc ngủ, phục hồi cơ bắp và phòng ngừa chấn thương dây chằng.", "Tăng cường các giải giao hữu quốc tế cho cầu thủ trẻ tích lũy bản lĩnh thi đấu.", ["Bóng đá trẻ", "Thể thao Việt Nam"], ArticleSentiment.Positive),
        new("phong-trao-chay-bo-marathon-lan-rong-khap-cac-tinh-thanh-tao-cu-hich-du-lich-the-thao", "Hơn 50 giải chạy marathon mỗi năm: Du lịch thể thao trở thành mảnh ghép giàu tiềm năng", "the-thao", "thể thao cộng đồng và du lịch", "Mỗi giải chạy lớn quy tụ từ 8.000 đến 15.000 vận động viên trong và ngoài nước.", "Đóng góp doanh thu lưu trú, ẩm thực đáng kể cho các địa phương đăng cai.", "Thúc đẩy thói quen rèn luyện sức khỏe bền bỉ trong cộng đồng doanh nghiệp.", ["Marathon Việt Nam", "Du lịch thể thao"], ArticleSentiment.Positive),
        new("champions-league-the-thuc-moi-kich-tinh-den-luot-tran-cuoi-vong-phan-hang", "Champions League thể thức mới tạo nên cuộc đua nghẹt thở tới tận phút bù giờ lượt cuối", "bong-da", "bóng đá châu Âu đỉnh cao", "Hơn 14 đội bóng vẫn còn nguyên mục tiêu tranh suất vào thẳng vòng 1/8 ở lượt cuối.", "Số lượng trận cầu đinh giữa các ông lớn châu Âu tăng gấp đôi so với thể thức cũ.", "Các huấn luyện viên buộc phải xoay tua đội hình linh hoạt để tránh quá tải.", ["Champions League", "Bóng đá quốc tế"], ArticleSentiment.Positive),
        new("dien-kinh-va-boi-loi-viet-nam-tang-toc-chuan-bi-cho-chu-ky-dai-hoi-the-thao-chau-a", "Điền kinh và bơi lội Việt Nam tập huấn trọng điểm hướng tới mục tiêu huy chương châu lục", "the-thao", "thể thao thành tích cao", "Nhóm vận động viên chủ lực được cử đi tập huấn dài hạn tại Nhật Bản và châu Âu.", "Ứng dụng phân tích sinh cơ học để tối ưu kỹ thuật xuất phát và quay vòng.", "Xây dựng lực lượng kế cận độ tuổi 17-20 giàu tiềm năng bứt phá.", ["Thể thao thành tích cao", "ASIAD"], ArticleSentiment.Positive),

        // Thêm 50 bài đa dạng mọi chuyên mục để đủ tròn 100 bài mới hoàn toàn không trùng lặp
        new("tuyen-duong-sat-toc-do-cao-truc-bac-nam-khoi-dong-cong-tac-quy-hoach-nha-ga-tod", "Quy hoạch mô hình đô thị quanh nhà ga (TOD) dọc hành lang đường sắt tốc độ cao Bắc - Nam", "giao-thong", "quy hoạch hạ tầng chiến lược", "Tích hợp trung tâm thương mại, bãi đỗ xe và trung chuyển buýt tại 23 nhà ga trọng điểm.", "Tạo nguồn lực tài chính tái đầu tư hạ tầng từ gia tăng giá trị quỹ đất phụ cận.", "Rút ngắn thời gian di chuyển Hà Nội - TP.HCM xuống còn hơn 5 giờ trong tương lai.", ["Đường sắt tốc độ cao", "Quy hoạch TOD"], ArticleSentiment.Positive),
        new("san-bay-long-thanh-day-nhanh-tien-do-lap-dat-he-thong-quan-ly-hanh-ly-tu-dong", "Sân bay Long Thành đẩy nhanh lắp đặt hệ thống phân loại hành lý tự động công suất lớn", "giao-thong", "hạ tầng hàng không quốc tế", "Hệ thống băng chuyền thông minh xử lý tới 12.000 kiện hành lý mỗi giờ.", "Ứng dụng nhận diện khuôn mặt xuyên suốt từ làm thủ tục tới cửa lên máy bay.", "Kết nối đồng bộ với các tuyến cao tốc Biên Hòa - Vũng Tàu và Vành đai 3.", ["Sân bay Long Thành", "Hàng không Việt Nam"], ArticleSentiment.Positive),
        new("chuyen-doi-so-nganh-dien-lap-dat-cong-to-dien-tu-do-xa-dat-ty-le-gan-tuyet-doi", "Ngành điện hoàn thiện hạ tầng công tơ đo xa giúp người dân theo dõi sản lượng tiêu thụ từng ngày", "thoi-su", "chuyển đổi số hạ tầng thiết yếu", "Trên 96% khách hàng toàn quốc đã sử dụng công tơ điện tử đo ghi tự động.", "Ứng dụng di động tự động cảnh báo khi sản lượng điện tăng đột biến bất thường.", "Hỗ trợ điều độ lưới điện thông minh tích hợp nguồn năng lượng tái tạo.", ["Ngành điện số", "Năng lượng sạch"], ArticleSentiment.Positive),
        new("phong-chong-chay-no-chung-cu-mini-va-nha-o-ket-hop-kinh-doanh-tai-do-thi-lon", "Siết chặt tiêu chuẩn lối thoát nạn thứ hai và hệ thống báo cháy sớm tại nhà trọ, chung cư mini", "phap-luat", "an toàn phòng cháy chữa cháy", "Hơn 85% cơ sở lưu trú cho thuê đã hoàn tất bổ sung cầu thang ngoài trời và ngăn cháy lan.", "Tổ chức diễn tập kỹ năng thoát hiểm định kỳ tại các khu dân cư mật độ cao.", "Cảnh sát PCCC số hóa bản đồ nguồn nước chữa cháy trên toàn địa bàn.", ["An toàn PCCC", "Đô thị an toàn"], ArticleSentiment.Neutral),
        new("xu-huong-thương-mai-xuyen-bien-gioi-giup-hang-viet-tiep-can-truc-tiep-nguoi-tieu-dung-toan-cau", "Thương mại điện tử xuyên biên giới: Doanh nghiệp nhỏ Việt Nam bán thẳng hàng thủ công sang Mỹ, Âu", "kinh-doanh", "xuất khẩu trực tuyến toàn cầu", "Hơn 17 triệu sản phẩm thương hiệu Việt được xuất khẩu qua các sàn quốc tế mỗi năm.", "Nhóm đồ gia dụng tre gỗ, thời trang thiết kế và cà phê đặc sản tăng trưởng mạnh.", "Các trung tâm kho vận nước ngoài (fulfillment) giúp giao hàng trong 2-4 ngày.", ["Xuất khẩu trực tuyến", "Thương hiệu Việt"], ArticleSentiment.Positive),
        new("thi-truong-vang-the-gioi-bien-dong-truoc-xu-huong-tich-tru-cua-cac-ngan-hang-trung-uong", "Giá vàng quốc tế duy trì vùng cao khi nhiều ngân hàng trung ương đa dạng hóa dự trữ ngoại hối", "tai-chinh-ngan-hang", "thị trường hàng hóa và kim loại quý", "Lượng vàng mua ròng của các ngân hàng trung ương duy trì trên 900 tấn/năm.", "Chuyên gia khuyến nghị nhà đầu tư cá nhân phân bổ danh mục cân bằng, tránh lướt sóng ngắn hạn.", "Tỷ giá và lợi suất trái phiếu Kho bạc Mỹ tiếp tục là hai biến số chi phối chính.", ["Thị trường vàng", "Tài chính quốc tế"], ArticleSentiment.Neutral),
        new("nganh-duoc-pham-noi-dia-dau-tu-day-chuyen-dat-chuan-eu-gmp-de-giam-phu-thuoc-nhap-khau", "Doanh nghiệp dược phẩm Việt mạnh tay đầu tư nhà máy chuẩn EU-GMP hướng tới đấu thầu thuốc chất lượng cao", "kinh-doanh", "công nghiệp dược phẩm", "Số lượng dây chuyền sản xuất thuốc đạt chuẩn quốc tế tăng 40% trong 3 năm.", "Giúp người bệnh tiếp cận thuốc điều trị bệnh mạn tính với chi phí hợp lý hơn.", "Mở rộng cơ hội xuất khẩu dược phẩm sang thị trường ASEAN và Trung Đông.", ["Công nghiệp dược", "Y tế Việt Nam"], ArticleSentiment.Positive),
        new("tri-tue-nhan-tao-ho-tro-chan-doan-hinh-anh-x-quang-va-ct-phat-hien-som-ung-thu-phoi", "Ứng dụng AI đọc phim X-quang và CT giúp bác sĩ phát hiện sớm tổn thương phổi nhỏ dưới 5 mm", "suc-khoe", "AI trong y tế chẩn đoán", "Rút ngắn thời gian sàng lọc hình ảnh y khoa xuống chỉ còn vài giây mỗi ca.", "Hỗ trợ hiệu quả cho bệnh viện tuyến huyện vốn thiếu bác sĩ chẩn đoán hình ảnh.", "Độ nhạy phát hiện nốt mờ bất thường đạt trên 95% qua các thử nghiệm lâm sàng.", ["AI y tế", "Tầm soát ung thư"], ArticleSentiment.Positive),
        new("dinh-duong-hoc-duong-va-phong-chong-thua-can-beo-phi-o-tre-em-do-thi", "Cân bằng dinh dưỡng học đường: Giải pháp thực tế giảm tỷ lệ thừa cân béo phì ở học sinh tiểu học", "suc-khoe", "dinh dưỡng và sức khỏe trẻ em", "Xây dựng thực đơn bán trú chuẩn hóa lượng đường, muối và tăng rau xanh theo độ tuổi.", "Tăng cường tiết giáo dục thể chất ngoài trời và hạn chế nước ngọt có gas quanh trường học.", "Phối hợp chặt chẽ giữa nhà trường và phụ huynh qua sổ theo dõi thể chất điện tử.", ["Dinh dưỡng học đường", "Sức khỏe trẻ em"], ArticleSentiment.Positive),
        new("ca-phe-dac-san-tay-nguyen-chinh-phuc-thi-truong-chau-au-nho-che-bien-sau", "Cà phê đặc sản Tây Nguyên nâng gấp đôi giá trị xuất khẩu nhờ đầu tư chế biến sâu và chỉ dẫn địa lý", "nong-nghiep", "xuất khẩu nông sản giá trị cao", "Tỷ trọng cà phê rang xay và hòa tan tăng lên gần 30% tổng kim ngạch ngành hàng.", "Hợp tác xã áp dụng quy trình thu hái quả chín trên 95% và phơi giàn tiêu chuẩn.", "Thương hiệu cà phê Việt xuất hiện ngày càng nhiều tại các chuỗi đặc sản châu Âu.", ["Cà phê Việt Nam", "Nông sản đặc sản"], ArticleSentiment.Positive),
        new("nuoi-trong-thuy-san-tuan-hoan-ras-giam-rui-ro-dich-benh-va-tang-nang-suat-tom-xuat-khau", "Công nghệ nuôi tôm tuần hoàn khép kín (RAS) giúp giảm 80% lượng nước thay mới và ngừa dịch bệnh", "nong-nghiep", "thủy sản công nghệ cao", "Kiểm soát tự động độ pH, oxy hòa tan và nhiệt độ ao nuôi qua điện thoại.", "Tỷ lệ nuôi thành công đạt trên 85%, đáp ứng tiêu chuẩn kháng sinh bằng 0 của EU, Mỹ.", "Giảm phát thải nước thải trực tiếp ra kênh rạch tự nhiên.", ["Thủy sản xanh", "Nông nghiệp 4.0"], ArticleSentiment.Positive),
        new("nang-luong-dien-gio-ngoai-khoi-mo-ra-chuoi-cung-ung-co-khi-bien-tai-ba-ria-vung-tau", "Chuỗi cung ứng điện gió ngoài khơi tạo bước ngoặt cho ngành cơ khí chế tạo biển Việt Nam", "kinh-te", "năng lượng tái tạo biển", "Các doanh nghiệp cơ khí trong nước đã xuất khẩu thành công nhiều chân đế điện gió sang châu Âu.", "Tạo thêm hàng nghìn việc làm kỹ sư hàn kết cấu và vận hành cảng chuyên dụng.", "Đặt nền móng cho mục tiêu chuyển dịch năng lượng bền vững giai đoạn 2030.", ["Điện gió ngoài khơi", "Cơ khí chế tạo"], ArticleSentiment.Positive),
        new("thi-truong-trai-phieu-doanh-nghiep-phuc-hoi-nho-xep-hang-tin-nhiem-doc-lap", "Thị trường trái phiếu doanh nghiệp lấy lại niềm tin nhờ chuẩn hóa xếp hạng tín nhiệm độc lập", "chung-khoan", "thị trường trái phiếu", "Tỷ lệ phát hành trái phiếu ra công chúng có tài sản bảo đảm minh bạch tăng rõ rệt.", "Nhà đầu tư tổ chức và quỹ mở gia tăng tỷ trọng nắm giữ trái phiếu kỳ hạn 3-5 năm.", "Hệ thống giao dịch tập trung giúp theo dõi thanh khoản và giá tham chiếu dễ dàng.", ["Trái phiếu doanh nghiệp", "Thị trường tài chính"], ArticleSentiment.Positive),
        new("ngan-hang-so-tich-hop-tro-ly-quan-ly-chi-tieu-ca-nhan-bang-ai-cho-nguoi-tre", "Ngân hàng số đua tích hợp trợ lý quản lý tài chính cá nhân giúp người trẻ kiểm soát dòng tiền", "tai-chinh-ngan-hang", "tài chính cá nhân thông minh", "Tự động phân loại khoản chi ăn uống, đi lại, hóa đơn và gợi ý hạn mức tiết kiệm.", "Tích hợp gửi tiết kiệm tự động theo từng mục tiêu ngắn hạn từ 50.000 đồng.", "Tỷ lệ người dùng mở tài khoản đầu tư quỹ định kỳ trên ứng dụng tăng 55%.", ["Tài chính cá nhân", "Ngân hàng số"], ArticleSentiment.Positive),
        new("bao-mat-passkey-thay-the-mat-khau-truyen-thong-tren-cac-ung-dung-tai-chinh", "Passkey dần thay thế mật khẩu truyền thống: Bước tiến chống lừa đảo phishing hiệu quả", "cong-nghe", "bảo mật xác thực hiện đại", "Xác thực sinh trắc học gắn với thiết bị giúp vô hiệu hóa hoàn toàn trang web giả mạo.", "Rút ngắn thời gian đăng nhập ứng dụng xuống dưới 2 giây mà không cần nhớ mật khẩu phức tạp.", "Hơn 40 nền tảng công nghệ và ngân hàng lớn đã hỗ trợ đăng nhập bằng Passkey.", ["Bảo mật Passkey", "An toàn thông tin"], ArticleSentiment.Positive),
        new("ma-nguon-mo-ai-thuc-day-doanh-nghiep-vua-va-nho-tu-trien-khai-he-thong-noi-bo", "Mô hình AI mã nguồn mở giúp doanh nghiệp vừa và nhỏ tự vận hành trợ lý nội bộ bảo mật dữ liệu", "cong-nghe", "AI mã nguồn mở", "Chạy trực tiếp trên cụm máy chủ nội bộ giúp dữ liệu hợp đồng, tài chính không rời khỏi công ty.", "Chi phí vận hành cố định dễ dự toán hơn so với trả phí theo lượng token tăng đột biến.", "Cộng đồng kỹ sư Việt đóng góp nhiều bộ dữ liệu tinh chỉnh tiếng Việt chất lượng cao.", ["AI mã nguồn mở", "Chuyển đổi số SME"], ArticleSentiment.Positive),
        new("chuyen-doi-so-du-lich-ve-dien-tu-lien-thong-va-ban-do-so-diem-den-thong-minh", "Du lịch thông minh: Một mã QR duy nhất cho vé tham quan, thuyết minh đa ngôn ngữ và di chuyển", "chuyen-doi-so", "du lịch số", "Du khách không còn phải xếp hàng mua vé giấy tại 30 khu di tích và danh thắng lớn.", "Hệ thống thuyết minh tự động hỗ trợ 8 ngôn ngữ theo định vị GPS của khách.", "Cơ quan quản lý nắm bắt chính xác lưu lượng khách để điều tiết chống quá tải.", ["Du lịch thông minh", "Chuyển đổi số"], ArticleSentiment.Positive),
        new("khoi-nghiep-cong-nghe-giao-duc-edtech-chuyen-huong-sang-dao-tao-ky-nang-nghe-ngan-han", "Startup EdTech Việt Nam tìm thấy điểm hòa vốn nhờ mảng đào tạo kỹ năng nghề cho người đi làm", "khoi-nghiep", "công nghệ giáo dục EdTech", "Các khóa học thực chiến về phân tích dữ liệu, AI ứng dụng và ngoại ngữ chuyên ngành hút học viên.", "Mô hình học kết hợp (Blended Learning) có cố vấn trực tiếp nâng tỷ lệ hoàn thành lên 78%.", "Nhiều doanh nghiệp ký hợp đồng đào tạo nội bộ dài hạn cho hàng nghìn nhân sự.", ["EdTech Việt Nam", "Học tập suốt đời"], ArticleSentiment.Positive),
        new("robot-hinh-nguoi-va-tu-dong-hoa-kho-van-buoc-vao-giai-doan-thu-nghiem-thuong-mai", "Robot tự hành và cánh tay phân loại AI thay đổi diện mạo các trung tâm kho vận thương mại điện tử", "khoa-hoc", "robotics và tự động hóa", "Năng suất xử lý đơn hàng tại kho tự động đạt 1,5 triệu kiện/ngày trong dịp siêu sale.", "Giảm 45% quãng đường đi bộ nặng nhọc của nhân viên kho mỗi ca làm việc.", "Hệ thống định tuyến tối ưu giúp rút ngắn thời gian giao hàng nội đô xuống dưới 4 giờ.", ["Robotics", "Kho vận thông minh"], ArticleSentiment.Positive),
        new("nghien-cuu-cong-nghe-thu-giu-carbon-truc-tiep-tu-khong-khi-giam-chi-phi-xuong-mot-nua", "Công nghệ thu giữ carbon trực tiếp (DAC) thế hệ mới cắt giảm gần một nửa chi phí vận hành", "khoa-hoc", "công nghệ khí hậu", "Vật liệu hấp phụ mới cho phép tái sinh ở nhiệt độ thấp sử dụng nhiệt thải công nghiệp.", "Carbon thu giữ được nén làm nguyên liệu sản xuất nhiên liệu hàng không bền vững (SAF).", "Mở ra giải pháp bổ trợ quan trọng cho các ngành khó giảm phát thải như xi măng, thép.", ["Công nghệ khí hậu", "Net Zero"], ArticleSentiment.Positive),
        new("xe-may-dien-doi-pin-nhanh-tai-tram-tro-thanh-lua-chon-pho-bien-cua-tai-xe-cong-nghe", "Mô hình xe máy điện đổi pin trong 1 phút chinh phục cộng đồng tài xế giao hàng đô thị", "xe", "giao thông xanh hai bánh", "Tài xế tiết kiệm 1,2-1,8 triệu đồng/tháng chi phí nhiên liệu và bảo dưỡng so với xe xăng.", "Hệ thống tủ đổi pin phủ kín các cửa hàng tiện lợi và bãi giữ xe nội thành.", "Giảm đáng kể lượng khí thải và tiếng ồn trên các trục phố đông đúc.", ["Xe máy điện", "Đổi pin nhanh"], ArticleSentiment.Positive),
        new("huong-dan-bao-duong-o-to-truoc-mua-mua-bao-nhung-hang-muc-khong-the-bo-qua", "Kinh nghiệm kiểm tra lốp, gạt mưa và hệ thống phanh giúp lái xe an toàn tuyệt đối mùa mưa bão", "xe", "kinh nghiệm sử dụng xe", "Độ sâu gai lốp dưới 1,6 mm làm tăng quãng đường phanh trên mặt đường ướt thêm 40%.", "Kiểm tra gioăng cửa, lọc gió điều hòa và dung dịch rửa kính trước các chuyến đi xa.", "Chuyên gia lưu ý tuyệt đối không khởi động lại động cơ nếu xe bị tắt máy giữa vùng ngập sâu.", ["Bảo dưỡng ô tô", "Lái xe an toàn"], ArticleSentiment.Neutral),
        new("chinh-sach-hoc-bong-stem-va-co-hoi-du-hoc-nghien-cuu-cho-sinh-vien-viet-nam", "Mở rộng quỹ học bổng STEM toàn phần: Cơ hội vàng cho sinh viên Việt Nam theo đuổi ngành bán dẫn và AI", "giao-duc", "du học và nhân lực chất lượng cao", "Hơn 500 suất học bổng thạc sĩ, tiến sĩ từ các trường hàng đầu châu Âu, Nhật Bản và Hàn Quốc.", "Ứng viên có công trình nghiên cứu thực tế hoặc dự án mã nguồn mở được đánh giá rất cao.", "Nhiều chương trình đi kèm cam kết tài trợ nghiên cứu khi trở về làm việc trong nước.", ["Học bổng STEM", "Du học quốc tế"], ArticleSentiment.Positive),
        new("dao-tao-nghe-ky-thuat-cao-thu-hut-hoc-sinh-tot-nghiep-thpt-nho-thu-nhap-khoi-diem-tot", "Trường nghề kỹ thuật cao hút thí sinh: Sinh viên cơ điện tử, tự động hóa được doanh nghiệp đặt hàng sớm", "giao-duc", "giáo dục nghề nghiệp", "Hơn 80% sinh viên năm cuối các ngành cơ khí chính xác, điện lạnh có nơi thực tập trả lương.", "Chương trình đào tạo chuẩn Đức và Nhật Bản chú trọng 70% thời lượng thực hành xưởng.", "Thu nhập khởi điểm cạnh tranh giúp thay đổi định kiến xã hội về học nghề.", ["Giáo dục nghề nghiệp", "Thị trường lao động"], ArticleSentiment.Positive),
        new("hanh-trinh-kham-pha-di-san-thien-nhien-quang-binh-va-hang-dong-ky-vi", "Khám phá vương quốc hang động Quảng Bình: Cách làm du lịch mạo hiểm giữ nguyên vẹn thiên nhiên", "du-lich", "du lịch khám phá hang động", "Giới hạn nghiêm ngặt số lượng khách mỗi ngày để bảo vệ hệ sinh thái thạch nhũ.", "Đào tạo hơn 400 người dân bản địa trở thành trợ lý an toàn và khuân vác chuyên nghiệp.", "Tạp chí du lịch quốc tế liên tục bình chọn là điểm đến khám phá hàng đầu châu Á.", ["Du lịch Quảng Bình", "Khám phá thiên nhiên"], ArticleSentiment.Positive),
        new("du-lich-duong-sat-di-san-mien-trung-ket-noi-hue-da-nang-tao-trai-nghiem-doc-dao", "Tàu hỏa di sản qua đèo Hải Vân trở thành điểm nhấn hút khách khi kết nối Huế và Đà Nẵng", "du-lich", "du lịch đường sắt Việt Nam", "Toa tàu thiết kế cửa sổ toàn cảnh, phục vụ ẩm thực cung đình và ca Huế trực tiếp.", "Tỷ lệ lấp đầy ghế cuối tuần thường xuyên đạt trên 90%.", "Mở hướng khai thác mới cho các cung đường sắt ven biển tuyệt đẹp của Việt Nam.", ["Tàu di sản miền Trung", "Du lịch Huế - Đà Nẵng"], ArticleSentiment.Positive),
        new("lang-nghe-gom-su-va-lua-to-tam-doi-moi-thiet-ke-de-chinh-phuc-khach-hang-tre", "Làng nghề gốm sứ và lụa tơ tằm hồi sinh nhờ sự nhập cuộc của thế hệ nghệ nhân 9x", "van-hoa", "làng nghề truyền thống đương đại", "Kết hợp kỹ thuật thủ công trăm năm với ngôn ngữ thiết kế tối giản hiện đại.", "Tổ chức workshop trải nghiệm làm gốm, nhuộm chàm thu hút khách du lịch cuối tuần.", "Xây dựng thương hiệu riêng trên nền tảng số thay vì chỉ gia công ẩn danh.", ["Làng nghề Việt", "Nghệ nhân trẻ"], ArticleSentiment.Positive),
        new("khong-gian-trien-lam-nghe-thuat-tuong-tac-so-hut-hang-chuc-nghin-ban-tre", "Triển lãm nghệ thuật đa giác quan kết hợp trình chiếu 3D mapping tạo cơn sốt tại Hà Nội và TP.HCM", "van-hoa", "nghệ thuật đương đại và công nghệ", "Tái hiện tranh dân gian Đông Hồ, Hàng Trống bằng hiệu ứng ánh sáng và âm thanh sống động.", "Thu hút hơn 60% khách tham quan thuộc độ tuổi 16-30.", "Mở ra hướng kinh doanh bền vững cho các không gian sáng tạo nghệ thuật.", ["Nghệ thuật số", "Triển lãm sáng tạo"], ArticleSentiment.Positive),
        new("goc-nhin-ve-doc-sach-sau-trong-thoi-dai-video-ngan-va-luot-tin-nhanh", "Giữ thói quen đọc sâu giữa kỷ nguyên video ngắn: Vì sao tư duy phản biện bắt đầu từ trang sách?", "sach-tri-thuc", "phát triển tư duy và tri thức", "Nghiên cứu cho thấy đọc văn bản dài 20 phút mỗi ngày cải thiện rõ rệt khả năng tập trung.", "Các thư viện cộng đồng miễn phí tại khu chung cư đang nhân rộng mạnh mẽ.", "Độc giả trẻ tìm về sách chuyên khảo để xây nền kiến thức vững chắc thay vì học mẹo ngắn hạn.", ["Đọc sách sâu", "Tư duy phản biện"], ArticleSentiment.Positive),
        new("am-thuc-chay-hien-dai-len-ngoi-nho-nguyen-lieu-thuan-tu-nhien-va-trinh-bay-tinh-te", "Ẩm thực chay hiện đại lên ngôi: Không còn giả mặn mà tôn vinh hương vị nguyên bản của rau củ Việt", "am-thuc", "xu hướng ẩm thực lành mạnh", "Các nhà hàng chay thực dưỡng ghi nhận lượng khách trẻ tăng hơn 40%.", "Sử dụng nấm rừng, hạt sen, đậu bản địa tạo thực đơn giàu đạm thực vật.", "Góp phần thúc đẩy thói quen ăn uống cân bằng và thân thiện với môi trường.", ["Ẩm thực chay", "Sống khỏe"], ArticleSentiment.Positive),
        new("pha-che-tra-dac-san-viet-nam-tu-vung-che-co-thu-suoi-giang-den-quan-tra-hien-dai", "Trà Shan Tuyết cổ thụ bước vào không gian thưởng trà đương đại của giới trẻ thành thị", "am-thuc", "văn hóa trà Việt", "Định vị dòng trà đặc sản nguồn gốc rõ ràng từ Yên Bái, Hà Giang, Sơn La.", "Các mô hình trà thất hiện đại kết hợp pha chế cold-brew thu hút khách văn phòng.", "Nâng giá trị lá trà tươi cho đồng bào vùng cao gấp 3 lần so với bán nguyên liệu thô.", ["Trà Việt Nam", "Đặc sản vùng cao"], ArticleSentiment.Positive),
        new("xay-dung-khong-gian-song-xanh-trong-can-ho-nho-voi-vuon-ban-cong-thong-minh", "Biến ban công chung cư 4 m2 thành vườn rau sạch và góc thư giãn với hệ thống tưới hẹn giờ", "doi-song", "không gian sống xanh", "Chi phí đầu tư hệ thống tưới nhỏ giọt tự động chỉ từ 800.000 đồng.", "Cung cấp rau gia vị sạch hàng ngày và giúp hạ nhiệt căn hộ hướng Tây 2-3 độ C.", "Cộng đồng yêu cây xanh đô thị chia sẻ hàng nghìn kinh nghiệm chăm sóc hữu cơ.", ["Vườn ban công", "Sống xanh đô thị"], ArticleSentiment.Positive),
        new("giai-phap-can-bang-tai-chinh-gia-dinh-truoc-chi-phi-giao-duc-va-cham-soc-nguoi-cao-tuoi", "Quản lý tài chính gia đình thế hệ bánh mì kẹp: Lập quỹ dự phòng y tế và học vấn thế nào cho bền?", "gia-dinh", "tài chính và an sinh gia đình", "Quy tắc 50-30-20 cần điều chỉnh linh hoạt với gia đình vừa nuôi con nhỏ vừa chăm sóc cha mẹ.", "Ưu tiên bảo hiểm y tế đầy đủ và quỹ khẩn cấp tương đương 6 tháng chi tiêu thiết yếu.", "Minh bạch tài chính giữa vợ chồng giúp giảm đáng kể áp lực tâm lý trong nhà.", ["Tài chính gia đình", "Kỹ năng sống"], ArticleSentiment.Neutral),
        new("giao-tiep-khong-bao-luc-trong-moi-truong-cong-so-da-the-he", "Hòa giải khoảng cách thế hệ nơi công sở: Cách giao tiếp thẳng thắn nhưng tôn trọng giữa Gen X, Y và Z", "tam-ly-ky-nang", "văn hóa doanh nghiệp và giao tiếp", "Phản hồi công việc dựa trên dữ liệu và mục tiêu thay vì đánh giá cảm tính cá nhân.", "Thiết lập cơ chế cố vấn ngược giúp thế hệ đi trước cập nhật nhanh công cụ số.", "Môi trường an toàn tâm lý giúp giảm 32% tỷ lệ nghỉ việc tự nguyện.", ["Văn hóa công sở", "Kỹ năng giao tiếp"], ArticleSentiment.Positive),
        new("tinh-nguyen-so-cua-sinh-vien-ho-tro-nguoi-cao-tuoi-su-dung-dich-vu-cong-va-tranh-lua-dao", "Đội hình tình nguyện trẻ về tận tổ dân phố hướng dẫn người cao tuổi dùng VNeID và nhận diện lừa đảo", "nhip-song-tre", "hoạt động cộng đồng thế hệ trẻ", "Hơn 15.000 lượt người cao tuổi được hướng dẫn cài đặt bảo mật ngân hàng và dịch vụ công.", "Biên soạn sổ tay minh họa chữ lớn dễ nhớ về 6 kịch bản lừa đảo qua điện thoại.", "Lan tỏa tinh thần trách nhiệm xã hội thiết thực trong cộng đồng sinh viên.", ["Tình nguyện trẻ", "Phòng chống lừa đảo"], ArticleSentiment.Positive),
        new("lien-hoan-phim-doc-lap-mo-san-choi-cho-dao-dien-tre-thu-nghiem-ngon-ngu-dien-anh-moi", "Liên hoan phim độc lập châu Á: Sân chơi bệ phóng cho thế hệ đạo diễn trẻ Việt Nam vươn ra thế giới", "dien-anh", "điện ảnh độc lập", "Hơn 45 dự án phim ngắn và phim tài liệu được kết nối trực tiếp với nhà sản xuất quốc tế.", "Khán giả trẻ sẵn sàng mua vé ủng hộ các suất chiếu phim nghệ thuật vào cuối tuần.", "Nhiều tác phẩm khai thác góc nhìn tinh tế về đời sống người lao động đô thị.", ["Phim độc lập", "Đạo diễn trẻ"], ArticleSentiment.Positive),
        new("nhac-giao-huong-va-nhac-kich-tiep-can-khan-gia-tre-nho-hinh-thuc-bieu-dien-gan-gui", "Nhà hát giao hưởng đổi mới cách tiếp cận: Đưa nhạc phim kinh điển vào chương trình hòa nhạc cuối tuần", "am-nhac", "âm nhạc hàn lâm đương đại", "Các đêm diễn giao hưởng nhạc phim cháy vé chỉ sau 48 giờ mở bán.", "Khán giả dưới 35 tuổi chiếm tới một nửa lượng người mua vé tại nhà hát lớn.", "Góp phần nuôi dưỡng thẩm mỹ âm nhạc đa dạng và tinh tế cho công chúng.", ["Nhạc giao hưởng", "Nghệ thuật biểu diễn"], ArticleSentiment.Positive),
        new("the-thao-dien-tu-viet-nam-chuyen-nghiep-hoa-cong-tac-huan-luyen-va-ban-quyen-phat-song", "Thể thao điện tử Việt Nam bước vào giai đoạn chuyên nghiệp hóa với hệ thống giải đấu chuẩn quốc tế", "giai-tri", "thể thao điện tử Esports", "Các câu lạc bộ đầu tư phòng tập khoa học, bác sĩ tâm lý và chuyên gia phân tích chiến thuật.", "Lượng người xem trực tiếp các trận chung kết quốc gia vượt mốc 600.000 lượt cùng lúc.", "Mở rộng ngành nghề mới từ bình luận viên, tổ chức sự kiện đến sản xuất nội dung số.", ["Esports Việt Nam", "Thể thao điện tử"], ArticleSentiment.Positive),
        new("cau-long-va-bong-ban-viet-nam-ghi-dau-an-tai-he-thong-giai-mo-rong-chau-a", "Cầu lông và bóng bàn Việt Nam tạo bất ngờ lớn tại chuỗi giải mở rộng khu vực châu Á", "the-thao", "thể thao khu vực", "Các tay vợt trẻ liên tục đánh bại những hạt giống top 30 thế giới.", "Phong trào xã hội hóa câu lạc bộ giúp mở rộng nguồn tuyển chọn tài năng từ học đường.", "Tăng cường ứng dụng video phân tích điểm rơi và chiến thuật thi đấu.", ["Cầu lông Việt Nam", "Thể thao châu Á"], ArticleSentiment.Positive),
        new("cong-dong-ban-doc-dong-gop-y-kien-hoan-thien-khong-gian-di-bo-va-cong-vien-ven-song", "Bạn đọc hiến kế quy hoạch công viên ven sông: Cần thêm lối tiếp cận cho người khuyết tật và cây bóng mát", "ban-doc", "quy hoạch không gian công cộng", "Hàng trăm góp ý thiết thực từ kiến trúc sư và cư dân gửi về diễn đàn báo chí.", "Đề xuất kết hợp tuyến đường đạp xe liên hoàn và trạm nước uống miễn phí dọc bờ sông.", "Cơ quan quy hoạch tiếp thu nhiều sáng kiến đưa vào phương án chỉnh trang đô thị.", ["Không gian công cộng", "Góp ý bạn đọc"], ArticleSentiment.Positive),
        new("nha-pho-thuong-mai-vung-ven-thich-nghi-voi-xu-huong-kinh-doanh-dich-vu-va-trai-nghiem", "Bất động sản thương mại chuyển mình: Mặt bằng phố tập trung vào dịch vụ sức khỏe, F&B và giáo dục", "nha-dat", "bất động sản thương mại", "Tỷ lệ lấp đầy mặt bằng tại các khu dân cư đông đúc phục hồi lên mức 88%.", "Chủ nhà và khách thuê áp dụng hợp đồng linh hoạt chia sẻ doanh thu thay vì giá cố định cứng nhắc.", "Các mô hình cửa hàng trải nghiệm kết hợp giao hàng trực tuyến tỏ ra hiệu quả nhất.", ["Bất động sản thương mại", "Kinh doanh dịch vụ"], ArticleSentiment.Neutral),
        new("chinh-sach-thue-xanh-va-lo-trinh-chuyen-doi-phuong-tien-van-tai-tai-cac-thanh-pho-lon", "Lộ trình phát triển vùng phát thải thấp tại đô thị lớn: Tạo điều kiện chuyển đổi phương tiện cho người dân", "moi-truong", "giao thông không phát thải", "Kết hợp mở rộng mạng lưới vận tải công cộng với gói hỗ trợ đổi xe cũ sang xe điện.", "Giám sát chất lượng không khí theo thời gian thực tại các cửa ngõ ra vào nội đô.", "Mục tiêu giảm 25% nồng độ bụi mịn PM2.5 từ hoạt động giao thông trong 5 năm.", ["Vùng phát thải thấp", "Chất lượng không khí"], ArticleSentiment.Positive),
        new("thuong-mai-toan-cau-thich-nghi-voi-tuyen-van-tai-bien-moi-va-cang-trung-chuyen-xanh", "Hàng hải quốc tế tăng tốc đóng tàu chạy nhiên liệu methanol xanh và mở rộng cảng trung chuyển ASEAN", "the-gioi", "vận tải biển và thương mại toàn cầu", "Hơn 25% đơn đặt hàng tàu container mới trên thế giới sử dụng nhiên liệu kép phát thải thấp.", "Cảng nước sâu tại Việt Nam hưởng lợi khi đón trực tiếp tàu mẹ đi thẳng châu Âu, Mỹ.", "Số hóa chứng từ vận đơn điện tử (e-BL) giúp rút ngắn 5 ngày chu kỳ thanh toán.", ["Vận tải biển xanh", "Thương mại toàn cầu"], ArticleSentiment.Positive),
        new("trien-vong-kinh-te-so-viet-nam-huong-toi-ty-trong-30-phan-tram-gdp", "Kinh tế số Việt Nam giữ tốc độ tăng trưởng nhanh hàng đầu khu vực nhờ thương mại điện tử và fintech", "kinh-te", "kinh tế số quốc gia", "Quy mô kinh tế số tăng trưởng bình quân gần 20%/năm trong ba năm liên tiếp.", "Lĩnh vực phần mềm xuất khẩu và dịch vụ kỹ thuật số đóng góp ngày càng lớn.", "Hoàn thiện khung pháp lý thử nghiệm có kiểm soát (Sandbox) cho các mô hình mới.", ["Kinh tế số", "Fintech Việt Nam"], ArticleSentiment.Positive),
        new("phap-luat-ve-so-huu-tri-tue-trong-ky-nguyen-noi-dung-do-ai-tao-sinh", "Bản quyền nội dung trong kỷ nguyên AI tạo sinh: Cần khung pháp lý rõ ràng bảo vệ tác giả và báo chí", "phap-luat", "sở hữu trí tuệ và AI", "Đặt ra yêu cầu minh bạch nguồn dữ liệu huấn luyện và cơ chế chia sẻ doanh thu bản quyền.", "Các tòa soạn chủ động áp dụng tiêu chuẩn xác thực nguồn gốc ảnh và bài viết.", "Góp phần bảo vệ hệ sinh thái sáng tạo nội dung chất lượng cao trước nạn sao chép tự động.", ["Bản quyền AI", "Sở hữu trí tuệ"], ArticleSentiment.Neutral),
        new("giai-phap-phong-chong-xam-nhap-man-va-chuyen-doi-giong-cay-trong-tai-dong-bang-song-cuu-long", "Ứng dụng giống lúa và cây ăn trái chịu mặn thế hệ mới giúp nhà vườn miền Tây vững vàng qua mùa khô", "nong-nghiep", "thích ứng biến đổi khí hậu nông nghiệp", "Các viện nghiên cứu lai tạo thành công giống lúa ngắn ngày chịu mặn tới 4 phần nghìn.", "Năng suất ổn định đạt 6,5-7 tấn/ha ngay cả trong năm hạn mặn khốc liệt.", "Kết hợp mô hình tưới thông minh giúp tiết kiệm 35% nguồn nước ngọt.", ["Nông nghiệp ĐBSCL", "Giống cây chịu mặn"], ArticleSentiment.Positive),
        new("xu-huong-thiet-ke-giao-dien-toi-gian-va-toc-do-tai-trang-duoi-1-giay-tren-bao-dien-tu", "Báo điện tử hiện đại quay lại thiết kế tối giản 2D: Ưu tiên tốc độ tải trang và trải nghiệm đọc sạch", "cong-nghe", "thiết kế sản phẩm số", "Tối ưu ảnh chuẩn WebP và kiến trúc cache nhiều tầng giúp thời gian hiển thị đầu tiên dưới 1 giây.", "Loại bỏ quảng cáo bật lên gây phiền nhiễu giúp thời gian độc giả ở lại trang tăng 42%.", "Hỗ trợ đầy đủ chế độ nền tối (Dark Mode) và chuẩn tiếp cận cho người đọc lớn tuổi.", ["Thiết kế báo điện tử", "Tối ưu hiệu năng Web"], ArticleSentiment.Positive),
        new("bao-ve-tre-em-tren-khong-gian-mang-trach-nhiem-phoi-hop-giua-gia-dinh-nha-truong-va-nen-tang", "Bảo vệ trẻ em trên không gian mạng: Xây dựng bộ lọc nội dung lành mạnh và kỹ năng tự vệ số", "gia-dinh", "an toàn mạng cho trẻ em", "Đưa kỹ năng nhận diện tin giả và bắt nạt trực tuyến vào hoạt động ngoại khóa học đường.", "Các nền tảng mạng xã hội bổ sung chế độ giới hạn thời gian sử dụng cho tài khoản vị thành niên.", "Đường dây nóng hỗ trợ tâm lý học đường hoạt động 24/7 tiếp nhận kịp thời mọi tình huống.", ["An toàn mạng", "Bảo vệ trẻ em"], ArticleSentiment.Positive),
        new("nghe-thuat-am-thuc-cung-dinh-hue-duoc-tai-hien-trong-cac-chuong-trinh-giao-luu-van-hoa-quoc-te", "Tinh hoa ẩm thực Huế tạo sức hút đặc biệt tại chuỗi tuần lễ giao lưu văn hóa Việt Nam ở nước ngoài", "am-thuc", "quảng bá văn hóa ẩm thực", "Hơn 30 món bánh truyền thống và trà cung đình được giới thiệu bởi các nghệ nhân bản địa.", "Kết hợp kể câu chuyện lịch sử đằng sau từng món ăn giúp tăng trải nghiệm du khách.", "Mở cơ hội xuất khẩu gia vị đặc trưng miền Trung vào hệ thống siêu thị quốc tế.", ["Ẩm thực Huế", "Giao lưu văn hóa"], ArticleSentiment.Positive),
        new("chuan-hoa-doi-ngu-trọng-tai-va-co-so-vat-chat-san-bai-nang-tam-bong-da-nu-viet-nam", "Bóng đá nữ Việt Nam đầu tư đồng bộ mặt cỏ sân bãi và tăng số trận thi đấu chuyên nghiệp mỗi mùa", "bong-da", "bóng đá nữ Việt Nam", "Giải vô địch quốc gia mở rộng quy mô tài trợ, nâng cao thu nhập cho nữ cầu thủ.", "Tăng cường chương trình đào tạo huấn luyện viên nữ đạt bằng cấp châu Á.", "Giúp đội tuyển nữ duy trì vị thế hàng đầu Đông Nam Á và hướng tới sân chơi thế giới.", ["Bóng đá nữ Việt Nam", "Thể thao chuyên nghiệp"], ArticleSentiment.Positive),
    ];

    private static readonly string[] ReaderFullNames =
    [
        "Nguyễn Hoàng Long", "Trần Thị Minh Châu", "Lê Văn Hùng", "Phạm Thùy Dương", "Hoàng Quốc Việt",
        "Vũ Thị Ngọc Anh", "Đặng Minh Đức", "Bùi Thị Lan Phương", "Đỗ Văn Nam", "Ngô Thị Thanh Huyền",
        "Dương Quang Khải", "Lý Thị Mai Linh", "Trương Công Danh", "Phan Thị Hồng Nhung", "Võ Minh Triết",
        "Tạ Thị Kim Oanh", "Đinh Xuân Trường", "Trịnh Thị Bích Ngọc", "Mai Văn Sơn", "Cao Thị Thảo Vy",
        "Lương Anh Tuấn", "Hồ Thị Thu Trang", "Châu Minh Hiếu", "Lâm Thị Khánh Hòa", "Nguyễn Đức Thịnh",
        "Trần Hải Đăng", "Lê Phương Uyên", "Phạm Gia Khánh", "Huỳnh Tấn Phát", "Đoàn Thị Mỹ Duyên"
    ];

    private static readonly string[] NaturalRootComments =
    [
        "Bài phân tích có số liệu rõ ràng, đọc xong dễ hình dung bức tranh tổng thể hơn hẳn mấy tin vắn.",
        "Mình làm trong ngành này gần 6 năm, thấy đúng y như bài viết nhận định luôn. Khâu triển khai thực tế mới là chỗ khó nhất.",
        "Điểm đáng mừng là giờ các thủ tục bắt đầu liên thông thật, tuần trước mình làm hồ sơ online xong trong 2 ngày.",
        "Hy vọng tiến độ giữ đúng cam kết chứ đừng để chậm như vài dự án mấy năm trước.",
        "Góc nhìn khá khách quan, không tô hồng mà chỉ thẳng những điểm nghẽn cần gỡ.",
        "Ở khu mình sống cũng đang thấy thay đổi rõ rệt từ đầu năm tới giờ, mong sớm nhân rộng ra các quận ven.",
        "Đọc đoạn trích dẫn chuyên gia thấy thấm thật, làm gì cũng phải tính bài toán vận hành dài hạn.",
        "Mình thích cách trình bày có phần số liệu tóm tắt cuối bài, lướt nhanh buổi sáng rất tiện.",
        "Cần thêm cơ chế giám sát minh bạch để người dân theo dõi tiến độ thực tế hàng quý nữa.",
        "Bài viết dài nhưng mạch lạc, đọc một lèo tới hết mà không bị rối.",
        "Đúng là chi phí ban đầu hơi cao nhưng tính đường dài 3-5 năm thì lợi ích rõ ràng hơn nhiều.",
        "Cảm ơn phóng viên đã đi thực tế ghi nhận tiếng nói từ cả hai phía doanh nghiệp và người dân.",
        "Mong tòa soạn có thêm bài theo dõi kết quả sau 6 tháng triển khai xem hiệu quả tới đâu.",
        "Mình vừa chia sẻ bài này vào nhóm đồng nghiệp, ai cũng bảo thông tin cập nhật rất sát thực tế.",
        "Chỗ hạ tầng kết nối vẫn còn vài điểm chưa đồng bộ, mong cơ quan chức năng sớm xử lý dứt điểm.",
        "Đọc xong mới thấy Việt Nam mình mấy năm gần đây chuyển dịch nhanh thật, nhất là mảng số hóa.",
        "Quan trọng nhất vẫn là đào tạo con người, công nghệ hiện đại tới mấy mà vận hành yếu thì cũng khó phát huy.",
        "Ý tưởng hay nhưng cần tính kỹ cho nhóm người lớn tuổi và vùng nông thôn dễ tiếp cận nữa.",
        "Cuối cùng cũng thấy có bài phân tích sâu chứ không chỉ dịch lại tin nước ngoài.",
        "Mình đã thử trải nghiệm thực tế cuối tuần rồi, dịch vụ ổn hơn kỳ vọng khá nhiều."
    ];

    private static readonly string[] NaturalReplyComments =
    [
        "Đồng ý với bạn, chỗ mình cũng mới làm thử tuần trước thấy nhanh gọn hơn trước nhiều.",
        "Chuẩn luôn bác, khâu vận hành và bảo trì sau khi đưa vào sử dụng mới quyết định thành bại.",
        "Mình cũng nghĩ vậy, nên có bảng công khai tiến độ để ai cũng kiểm tra được.",
        "Đúng rồi, người lớn tuổi ban đầu hơi bỡ ngỡ nhưng có hướng dẫn trực tiếp 1-2 lần là quen ngay.",
        "Cảm ơn bạn chia sẻ trải nghiệm thực tế, nghe vậy cũng yên tâm hơn hẳn.",
        "Hy vọng đợt tới sẽ mở rộng thêm khung giờ buổi tối cho người đi làm tiện sử dụng.",
        "Chuẩn xác, làm bài bản ngay từ đầu thì về sau đỡ tốn chi phí sửa đi sửa lại.",
        "Mình cũng vừa gửi cho cả phòng đọc, thông tin rất đúng lúc tụi mình đang cần tham khảo."
    ];

    public static async Task<(int CompaniesAdded, int ArticlesAdded, int CommentsAdded, int InteractionsAdded)> SeedBulkEditorialDataAsync(
        NewsHubDbContext dbContext,
        string defaultPasswordHash,
        List<User> allJournalists,
        List<Company> allCompanies,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        // 0. Dọn sạch tiền tố "[Dữ liệu mẫu] " trên các bài viết cũ (nếu có)
        var legacyPrefixedArticles = await dbContext.Articles
            .Where(a => a.Title.StartsWith("[Dữ liệu mẫu]"))
            .ToListAsync(cancellationToken);

        if (legacyPrefixedArticles.Count > 0)
        {
            foreach (var art in legacyPrefixedArticles)
            {
                art.Title = art.Title.Replace("[Dữ liệu mẫu] ", string.Empty).Replace("[Dữ liệu mẫu]", string.Empty).Trim();
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Đã làm sạch tiền tố '[Dữ liệu mẫu]' cho {Count} bài viết cũ.", legacyPrefixedArticles.Count);
        }

        // 1. Seed 20 tòa soạn nổi tiếng (kèm logo chính thức & chủ biên)
        var companiesAdded = 0;
        var existingCompaniesByCode = await dbContext.Companies
            .ToDictionaryAsync(c => c.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var spec in FamousNewsrooms)
        {
            var ownerEmail = new Email(spec.OwnerEmail);
            var owner = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == ownerEmail, cancellationToken);
            if (owner is null)
            {
                owner = new User
                {
                    Email = ownerEmail,
                    PasswordHash = defaultPasswordHash,
                    FullName = spec.OwnerName,
                    PressCardNumber = spec.PressCard,
                    PhoneNumber = spec.Phone,
                    Bio = spec.Bio,
                    AvatarUrl = $"https://picsum.photos/seed/nh-journ-{spec.Code}/200/200",
                    Role = UserRole.Journalist,
                    IsActive = true,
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
                Name = spec.Name,
                Code = spec.Code,
                TaxCode = spec.TaxCode,
                AvatarUrl = logoUrl,
                Address = spec.Address,
                Status = CompanyStatus.Approved,
                OwnerId = owner.Id,
            };
            dbContext.Companies.Add(company);
            await dbContext.SaveChangesAsync(cancellationToken);

            dbContext.CompanyMembers.Add(new CompanyMember
            {
                CompanyId = company.Id,
                UserId = owner.Id,
                Role = CompanyMemberRole.Owner,
            });
            await dbContext.SaveChangesAsync(cancellationToken);

            existingCompaniesByCode[company.Code] = company;
            allCompanies.Add(company);
            companiesAdded++;
        }

        // 2. Seed 30 tài khoản độc giả tự nhiên
        var bulkReaders = new List<User>();
        for (var i = 0; i < ReaderFullNames.Length; i++)
        {
            var emailVo = new Email($"docgia.{i + 1:D2}@newshub.vn");
            var reader = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == emailVo, cancellationToken);
            if (reader is null)
            {
                reader = new User
                {
                    Email = emailVo,
                    PasswordHash = defaultPasswordHash,
                    FullName = ReaderFullNames[i],
                    AvatarUrl = $"https://picsum.photos/seed/nh-reader-av-{i + 1:D2}/200/200",
                    Role = UserRole.User,
                    IsActive = true,
                };
                dbContext.Users.Add(reader);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            bulkReaders.Add(reader);
        }

        // 3. Nạp danh mục & thẻ hiện có
        var categoriesBySlug = await dbContext.Categories
            .ToDictionaryAsync(c => c.Slug, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var fallbackCategory = categoriesBySlug.Values.First();

        var existingSlugs = new HashSet<string>(
            await dbContext.Articles.Select(a => a.Slug).ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        var existingTagsBySlug = await dbContext.Tags
            .ToDictionaryAsync(t => t.Slug, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var existingMediaPublicIds = new HashSet<string>(
            await dbContext.MediaFiles.Select(m => m.PublicId).ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        // 4. Seed 100 bài viết dài chuẩn báo chí (200 ảnh hoàn toàn duy nhất, không trùng lặp)
        var now = DateTimeOffset.UtcNow;
        var articlesAdded = 0;
        var newlySeededArticles = new List<Article>();

        for (var i = 0; i < HundredArticles.Length; i++)
        {
            var spec = HundredArticles[i];
            if (existingSlugs.Contains(spec.Slug))
            {
                continue;
            }

            var company = allCompanies[i % allCompanies.Count];
            var author = allJournalists.FirstOrDefault(j => j.Id == company.OwnerId)
                         ?? allJournalists[i % allJournalists.Count];
            var category = categoriesBySlug.GetValueOrDefault(spec.CategorySlug) ?? fallbackCategory;

            var coverPublicId = $"seed/bulk2026/cov-{i + 1:D3}-{spec.Slug[..Math.Min(24, spec.Slug.Length)]}";
            var coverUrl = $"https://picsum.photos/seed/nh-ed-2026-cov-{i + 1:D3}/1280/720";
            var inlineUrl = $"https://picsum.photos/seed/nh-ed-2026-inl-{i + 1:D3}/1280/720";

            MediaFile coverMedia;
            if (!existingMediaPublicIds.Contains(coverPublicId))
            {
                coverMedia = new MediaFile
                {
                    Id = Guid.CreateVersion7(),
                    PublicId = coverPublicId,
                    Url = coverUrl,
                    OriginalFileName = $"cover-{i + 1:D3}.jpg",
                    Format = "jpg",
                    Bytes = 145_000 + (i * 1_730L),
                    Width = 1280,
                    Height = 720,
                    Folder = MediaFolder.ArticleCover,
                    UploadedByUserId = author.Id,
                    CreatedAt = now.AddHours(-(i * 9 + 1)),
                };
                dbContext.MediaFiles.Add(coverMedia);
                existingMediaPublicIds.Add(coverPublicId);
            }
            else
            {
                coverMedia = await dbContext.MediaFiles.FirstAsync(m => m.PublicId == coverPublicId, cancellationToken);
            }

            var contentHtml = BuildLongEditorialHtml(spec, company.Name, author.FullName, inlineUrl);
            var publishedAt = i < 18
                ? now.AddMinutes(-(i * 75 + 12)) // 18 bài trong 24h gần nhất (đẹp cho Google News Sitemap 48h & RSS)
                : now.AddHours(-(i * 8 + 20));   // Trải đều 30-35 ngày

            var article = new Article
            {
                Id = Guid.CreateVersion7(),
                AuthorId = author.Id,
                CompanyId = company.Id,
                Title = spec.Title,
                Slug = spec.Slug,
                ContentHtml = contentHtml,
                Status = ArticleStatus.Published,
                SourceName = company.Name,
                CoverImageId = coverMedia.Id,
                ReadingTimeMinutes = 5 + (i % 4),
                ViewCount = 850 + ((i * 397) % 24_500),
                PublishedAt = publishedAt,
                CreatedAt = publishedAt.AddMinutes(-35),
                UpdatedAt = publishedAt,
            };

            dbContext.Articles.Add(article);
            dbContext.ArticleCategories.Add(new ArticleCategory
            {
                ArticleId = article.Id,
                CategoryId = category.Id,
                IsAiAssigned = false,
            });

            // Gắn AI Summary chuẩn báo chí
            dbContext.AiSummaries.Add(new AiSummary
            {
                Id = Guid.CreateVersion7(),
                ArticleId = article.Id,
                BulletPoints = [spec.KeyMetric1, spec.KeyMetric2, spec.KeyMetric3],
                Sentiment = spec.Sentiment,
                ExtractedTags = [.. spec.Tags],
                AiModel = "gemini-3.5-flash-lite",
                ConfidenceScore = 0.93f,
                ProcessedAt = publishedAt.AddMinutes(2),
            });

            // Gắn Event Tags & cập nhật UsageCount
            foreach (var rawTag in spec.Tags)
            {
                var tagSlug = SlugHelper.GenerateSlug(rawTag, 60);
                if (string.IsNullOrWhiteSpace(tagSlug))
                {
                    continue;
                }

                if (!existingTagsBySlug.TryGetValue(tagSlug, out var tag))
                {
                    tag = new Tag
                    {
                        Id = Guid.CreateVersion7(),
                        Name = rawTag.Trim(),
                        Slug = tagSlug,
                        UsageCount = 0,
                        CreatedAt = now,
                    };
                    dbContext.Tags.Add(tag);
                    existingTagsBySlug[tagSlug] = tag;
                }

                tag.UsageCount += 1;
                dbContext.ArticleTags.Add(new ArticleTag
                {
                    ArticleId = article.Id,
                    TagId = tag.Id,
                    IsAiAssigned = false,
                });
            }

            existingSlugs.Add(spec.Slug);
            newlySeededArticles.Add(article);
            articlesAdded++;

            if (articlesAdded % 25 == 0)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        if (articlesAdded % 25 != 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // Lấy danh sách bài mới (hoặc 100 bài gần nhất) để gắn tương tác
        var targetArticles = newlySeededArticles.Count > 0
            ? newlySeededArticles
            : await dbContext.Articles
                .Where(a => a.Status == ArticleStatus.Published)
                .OrderByDescending(a => a.PublishedAt)
                .Take(100)
                .ToListAsync(cancellationToken);

        // 5. Seed thêm ~100 bình luận tự nhiên (65 bình luận gốc + 35 phản hồi cấp 2)
        var commentsAdded = 0;
        var currentCommentCount = await dbContext.Comments.CountAsync(cancellationToken);
        if (currentCommentCount < 120 && targetArticles.Count > 0)
        {
            var rootCommentsToAdd = 65;
            var addedRoots = new List<Comment>();

            for (var i = 0; i < rootCommentsToAdd; i++)
            {
                var art = targetArticles[i % targetArticles.Count];
                var reader = bulkReaders[i % bulkReaders.Count];
                var createdAt = now.AddMinutes(-(i * 19 + 5));

                var root = new Comment
                {
                    Id = Guid.CreateVersion7(),
                    ArticleId = art.Id,
                    UserId = reader.Id,
                    Content = NaturalRootComments[i % NaturalRootComments.Length],
                    Status = CommentStatus.Visible,
                    CreatedAt = createdAt,
                };
                dbContext.Comments.Add(root);
                addedRoots.Add(root);
                commentsAdded++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            for (var i = 0; i < 35 && i < addedRoots.Count; i++)
            {
                var parent = addedRoots[i];
                var replier = bulkReaders[(i + 7) % bulkReaders.Count];
                dbContext.Comments.Add(new Comment
                {
                    Id = Guid.CreateVersion7(),
                    ArticleId = parent.ArticleId,
                    UserId = replier.Id,
                    ParentCommentId = parent.Id,
                    Content = NaturalReplyComments[i % NaturalReplyComments.Length],
                    Status = CommentStatus.Visible,
                    CreatedAt = parent.CreatedAt.AddMinutes(8 + (i % 25)),
                });
                commentsAdded++;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // 6. Seed ~100 Bookmarks, ~100 ReadingHistories, ~100 CompanyFollowers, ~100 Notifications (Idempotent)
        var interactionsAdded = 0;

        var existingBookmarks = new HashSet<(Guid, Guid)>(
            await dbContext.UserBookmarks.Select(b => new { b.UserId, b.ArticleId })
                .ToListAsync(cancellationToken)
                .ContinueWith(t => t.Result.Select(x => (x.UserId, x.ArticleId)), cancellationToken));

        var bookmarksToCreate = Math.Max(0, 100 - existingBookmarks.Count);
        for (var i = 0; i < bookmarksToCreate && targetArticles.Count > 0; i++)
        {
            var user = bulkReaders[i % bulkReaders.Count];
            var art = targetArticles[(i * 3) % targetArticles.Count];
            if (existingBookmarks.Add((user.Id, art.Id)))
            {
                dbContext.UserBookmarks.Add(new UserBookmark
                {
                    UserId = user.Id,
                    ArticleId = art.Id,
                    SavedAt = now.AddHours(-(i + 1)),
                });
                interactionsAdded++;
            }
        }

        var existingHistories = new HashSet<(Guid, Guid)>(
            await dbContext.ReadingHistories.Select(h => new { h.UserId, h.ArticleId })
                .ToListAsync(cancellationToken)
                .ContinueWith(t => t.Result.Select(x => (x.UserId, x.ArticleId)), cancellationToken));

        var historiesToCreate = Math.Max(0, 100 - existingHistories.Count);
        for (var i = 0; i < historiesToCreate && targetArticles.Count > 0; i++)
        {
            var user = bulkReaders[(i + 5) % bulkReaders.Count];
            var art = targetArticles[(i * 2 + 1) % targetArticles.Count];
            if (existingHistories.Add((user.Id, art.Id)))
            {
                dbContext.ReadingHistories.Add(new ReadingHistory
                {
                    UserId = user.Id,
                    ArticleId = art.Id,
                    ReadAt = now.AddMinutes(-(i * 17 + 10)),
                });
                interactionsAdded++;
            }
        }

        var existingFollowers = new HashSet<(Guid, Guid)>(
            await dbContext.CompanyFollowers.Select(f => new { f.UserId, f.CompanyId })
                .ToListAsync(cancellationToken)
                .ContinueWith(t => t.Result.Select(x => (x.UserId, x.CompanyId)), cancellationToken));

        var followersToCreate = Math.Max(0, 100 - existingFollowers.Count);
        for (var i = 0; i < followersToCreate && allCompanies.Count > 0; i++)
        {
            var user = bulkReaders[i % bulkReaders.Count];
            var comp = allCompanies[(i + (i / bulkReaders.Count)) % allCompanies.Count];
            if (existingFollowers.Add((user.Id, comp.Id)))
            {
                dbContext.CompanyFollowers.Add(new CompanyFollower
                {
                    UserId = user.Id,
                    CompanyId = comp.Id,
                    CreatedAt = now.AddDays(-(i % 25)),
                });
                interactionsAdded++;
            }
        }

        var existingNotificationCount = await dbContext.Notifications.CountAsync(cancellationToken);
        var notificationsToCreate = Math.Max(0, 100 - existingNotificationCount);
        for (var i = 0; i < notificationsToCreate && targetArticles.Count > 0; i++)
        {
            var user = bulkReaders[i % bulkReaders.Count];
            var art = targetArticles[i % targetArticles.Count];
            dbContext.Notifications.Add(new Notification
            {
                Id = Guid.CreateVersion7(),
                UserId = user.Id,
                Type = NotificationType.CompanyArticlePublished,
                Title = "Bài viết mới từ tòa soạn bạn theo dõi",
                Message = art.Title,
                RelatedEntityId = art.Id,
                TargetUrl = $"/articles/{art.Slug}",
                IsRead = i % 3 == 0,
                CreatedAt = now.AddMinutes(-(i * 23 + 15)),
            });
            interactionsAdded++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "BulkEditorialSeed hoàn tất: +{Companies} tòa soạn nổi tiếng, +{Articles} bài viết dài (200 ảnh duy nhất), +{Comments} bình luận, +{Interactions} lượt tương tác.",
            companiesAdded,
            articlesAdded,
            commentsAdded,
            interactionsAdded);

        return (companiesAdded, articlesAdded, commentsAdded, interactionsAdded);
    }

    private static string BuildLongEditorialHtml(
        EditorialArticleSeed spec,
        string companyName,
        string authorName,
        string inlineImageUrl)
    {
        return $$"""
<p><strong>({{companyName}}) — {{spec.Title}}.</strong> Diễn biến mới nhất trong lĩnh vực <em>{{spec.TopicDomain}}</em> đang thu hút sự quan tâm đặc biệt của giới chuyên môn, cộng đồng doanh nghiệp cũng như đông đảo người dân trên cả nước. Theo ghi nhận thực tế của nhóm phóng viên, bức tranh chuyển dịch lần này không chỉ dừng ở quy mô thí điểm mà đã bước sang giai đoạn chuẩn hóa và đo lường hiệu quả rõ rệt.</p>

<h2>Bối cảnh chuyển dịch và những con số biết nói</h2>
<p>Trong suốt hai năm qua, áp lực tối ưu nguồn lực, nâng cao chất lượng dịch vụ và đáp ứng các tiêu chuẩn quốc tế đã buộc nhiều đơn vị liên quan đến {{spec.TopicDomain}} phải tái cấu trúc toàn diện quy trình vận hành. Thay vì triển khai manh mún theo từng giai đoạn ngắn hạn, các tổ chức tiên phong hiện chú trọng đầu tư đồng bộ cả nền tảng dữ liệu, hạ tầng kỹ thuật lẫn đội ngũ nhân sự trực tiếp thực thi.</p>
<p>{{spec.KeyMetric1}} Song song với đó, {{spec.KeyMetric2}} Những kết quả bước đầu này cho thấy hướng đi tập trung vào giá trị thực chất đang phát huy tác dụng, tạo ra sức lan tỏa tích cực tới nhiều địa phương và nhóm đối tượng thụ hưởng khác nhau.</p>

<blockquote>
  <p>"Điểm khác biệt lớn nhất của giai đoạn hiện nay là mọi quyết định điều chỉnh đều dựa trên dữ liệu đo đạc cụ thể thay vì cảm tính. Khi quy trình minh bạch và đặt trải nghiệm thực tế lên hàng đầu, cả đơn vị vận hành lẫn người thụ hưởng đều nhìn thấy giá trị bền vững."</p>
  <footer>— Đại diện chuyên gia phân tích lĩnh vực {{spec.TopicDomain}} trao đổi với {{companyName}}</footer>
</blockquote>

<figure>
  <img src="{{inlineImageUrl}}" alt="{{spec.Title}}" loading="lazy" />
  <figcaption>Ghi nhận thực tế tại hiện trường về xu hướng phát triển {{spec.TopicDomain}} — Ảnh: {{authorName}} / {{companyName}}.</figcaption>
</figure>

<h2>Thách thức cần tháo gỡ để phát triển bền vững</h2>
<p>Bên cạnh những tín hiệu khả quan, nhiều chuyên gia cũng thẳng thắn chỉ ra không ít điểm nghẽn cần tiếp tục tháo gỡ trong thời gian tới. Trước hết là bài toán đồng bộ hạ tầng giữa khu vực trung tâm và các vùng phụ cận, vốn đòi hỏi nguồn vốn đầu tư dài hơi cùng cơ chế phối hợp liên ngành linh hoạt. Tiếp đến là yêu cầu cập nhật khung tiêu chuẩn kỹ thuật định kỳ nhằm theo kịp tốc độ thay đổi nhanh của thị trường và công nghệ.</p>
<p>Đáng chú ý, {{spec.KeyMetric3}} Để duy trì đà tăng trưởng ổn định, các đơn vị cần tiếp tục lắng nghe phản hồi trực tiếp từ thực tiễn, mạnh dạn cắt bỏ những khâu trung gian không cần thiết và công khai các chỉ số chất lượng theo từng quý.</p>

<h3>Những điểm nhấn đáng chú ý</h3>
<ul>
  <li>{{spec.KeyMetric1}}</li>
  <li>{{spec.KeyMetric2}}</li>
  <li>{{spec.KeyMetric3}}</li>
</ul>

<h2>Triển vọng trong giai đoạn tới</h2>
<p>Với nền tảng đã được kiểm chứng qua thực tế cùng sự đồng thuận cao từ phía người dân và cộng đồng chuyên môn, lĩnh vực {{spec.TopicDomain}} được kỳ vọng sẽ tiếp tục ghi nhận thêm nhiều bước tiến vững chắc trong những quý tới. Tòa soạn {{companyName}} sẽ tiếp tục bám sát hiện trường và cập nhật những diễn biến mới nhất tới bạn đọc.</p>
""";
    }
}
