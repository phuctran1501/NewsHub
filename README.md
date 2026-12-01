<div align="center">

# NewsHub — Nền Tảng Báo Điện Tử & Hệ Điều Hành Tòa Soạn Số Đa Đơn Vị Tích Hợp AI

![Version](https://img.shields.io/badge/version-1.0.0-blue.svg)
![License](https://img.shields.io/badge/license-MIT-green.svg)
![Backend Tests](https://img.shields.io/badge/backend%20tests-662%20passed-brightgreen.svg)
![Build](https://img.shields.io/badge/build-passing-brightgreen.svg)

### Công nghệ cốt lõi

![React 19](https://img.shields.io/badge/React%2019-%2320232a.svg?style=for-the-badge&logo=react&logoColor=%2361DAFB)
![TypeScript](https://img.shields.io/badge/TypeScript-%23007ACC.svg?style=for-the-badge&logo=typescript&logoColor=white)
![Vite 8](https://img.shields.io/badge/Vite%208-%23646CFF.svg?style=for-the-badge&logo=vite&logoColor=white)
![Tailwind CSS v4](https://img.shields.io/badge/Tailwind%20v4-%2338B2AC.svg?style=for-the-badge&logo=tailwind-css&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL%20%2B%20pgvector-%23316192.svg?style=for-the-badge&logo=postgresql&logoColor=white)
<br>
![Redis](https://img.shields.io/badge/Redis-%23DD0031.svg?style=for-the-badge&logo=redis&logoColor=white)
![Google Gemini](https://img.shields.io/badge/Google%20Gemini-8E75B2?style=for-the-badge&logo=google%20gemini&logoColor=white)
![Cloudinary](https://img.shields.io/badge/Cloudinary-3448C5?style=for-the-badge&logo=cloudinary&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-%230db7ed.svg?style=for-the-badge&logo=docker&logoColor=white)
![GitHub Actions](https://img.shields.io/badge/GitHub%20Actions-%232671E5.svg?style=for-the-badge&logo=githubactions&logoColor=white)
![Vercel](https://img.shields.io/badge/Vercel-%23000000.svg?style=for-the-badge&logo=vercel&logoColor=white)
![Render](https://img.shields.io/badge/Render-%46E3B7.svg?style=for-the-badge&logo=render&logoColor=white)

</div>

---

**NewsHub** là nền tảng báo điện tử thế hệ mới kiêm hệ điều hành tòa soạn số đa đơn vị (*Multi-Tenant Digital Newsroom*) tích hợp trí tuệ nhân tạo **Google Gemini** và **pgvector**. Hệ thống được thiết kế theo kiến trúc **Clean Architecture + MediatR CQRS** ở Backend và **Pure 2D Editorial Design System** ở Frontend, đáp ứng đầy đủ vòng đời sản xuất tin tức từ phóng viên tác nghiệp, kiểm duyệt tòa soạn, phân phối thời gian thực cho đến trải nghiệm đọc báo thông minh và tối ưu SEO.

---

## 1. Bài toán & Giải pháp

**Vấn đề thực tế:**
- **Quá tải thông tin & tin câu view:** Độc giả mất nhiều thời gian để nắm bắt ý chính từ các bài báo dài và khó tìm đúng bài liên quan theo ngữ nghĩa.
- **Vận hành tòa soạn rời rạc:** Các tòa soạn/cơ quan báo chí cần quy trình cộng tác rõ ràng giữa phóng viên, chủ tòa soạn (biên tập) và quản trị hệ thống, nhưng vẫn đảm bảo độc lập dữ liệu giữa nhiều đơn vị.
- **Tải lớn & chi phí vận hành:** Lượt xem liên tục, tác vụ AI chậm, ảnh rác trên CDN và hạn chế SEO của ứng dụng Single Page Application (SPA).

**Giải pháp của NewsHub:**
- **Pipeline AI tự động hóa (Human-in-the-loop):** Gợi ý chuyên mục, tóm tắt gạch đầu dòng (AI TL;DR), phân tích sắc thái cảm xúc, tự động trích xuất & đồng bộ thẻ dòng sự kiện (Event Tags), và **Tìm kiếm lai (Hybrid Search)** kết hợp `pgvector` (768 chiều, HNSW) + đối khớp từ khóa.
- **Mô hình Đa Tòa Soạn (Multi-Tenant Newsroom):** Phân quyền chặt chẽ cho 4 vai trò (`Độc giả`, `Phóng viên`, `Chủ tòa soạn`, `Quản trị viên`), quy trình nộp bài — duyệt — tái duyệt khi sửa bài đã xuất bản.
- **Tối ưu hiệu năng & vận hành:** Redis Cache-Aside + Lua Script đồng bộ lượt xem nguyên tử (chống spam F5 & Lost Update), Hangfire chạy tác vụ nền (AI & dọn rác Cloudinary định kỳ), SignalR đẩy thông báo thời gian thực, cùng cụm endpoint SEO chuẩn báo chí (RSS 2.0, Google News Sitemap, Dynamic OpenGraph).

---

## 2. Tính năng nổi bật

### 2.1. Cổng Độc giả & Tương tác (Public Portal)
- **Trang chủ báo chí Full-Bleed 2D:** Thanh thời tiết (Open-Meteo 8 tỉnh thành) & thị trường (VN-Index, tỷ giá, vàng SJC), Mega Menu chuyên mục, Tin tiêu điểm, Dòng sự kiện nổi bật, Cột Góc nhìn & Tóm tắt AI, dải Multimedia và Danh bạ tòa soạn.
- **Đọc báo thông minh:** Khối **Tóm tắt AI (TL;DR)**, chỉ báo thời gian đọc, thanh tiến trình đọc, Lightbox phóng to ảnh, bài viết liên quan bằng `pgvector` Cosine Similarity, Lưu bài (Optimistic Bookmark) và Lịch sử đọc.
- **Thẻ Dòng Sự Kiện (Event Tags):** Khám phá bài viết theo chủ đề nóng (`/tags/:slug`) và bảng xếp hạng thẻ xu hướng (`TrendingTagsCard`).
- **Hệ thống Bình luận 2 cấp & Báo cáo vi phạm:** Bình luận phân cấp cha – con, Optimistic Update + rollback khi vượt giới hạn tần suất (`429`), bộ lọc từ khóa nhạy cảm tự động chuyển trạng thái `PendingModeration`, và báo cáo bình luận xấu (tự động gắn cờ khi đạt ngưỡng).
- **Thông báo Thời gian thực (SignalR):** Chuông thông báo trực tiếp (`ReceiveNotification`, `AiSummaryCompleted`, `ArticleStatusChanged`, `SystemBroadcast`) đồng bộ cùng lịch sử thông báo trong PostgreSQL.

### 2.2. Không gian Tác nghiệp Phóng viên (Journalist CMS)
- **Trình soạn thảo TipTap v3 (Lazy-loaded):** Soạn thảo Rich-Text, tải ảnh bìa & ảnh thân bài trực tiếp lên Cloudinary (tự tối ưu WebP, kiểm tra Magic Bytes), tự động lưu nháp cục bộ (`localStorage`), và gắn thẻ sự kiện (`TagInputChip`) hỗ trợ gợi ý 1 chạm từ AI.
- **AI Gợi ý Chuyên mục & Xem trước bản nháp bảo mật:** Sinh liên kết xem trước bằng JWT độc lập hiệu lực 2 giờ (kèm link rút gọn `/p/:code` lưu Redis và header `X-Robots-Tag: noindex`).
- **Hợp tác Đa Tòa Soạn:** Tham gia tối đa 5 tòa soạn bằng mã 8 ký tự, nộp bài vào hàng đợi biên tập, quản lý vòng đời bài viết (`Draft`, `PendingCompanyReview`, `Published`, `Rejected`, `Archived`).

### 2.3. Quản trị Tòa soạn & Hệ thống (Company Owner & Admin Portal)
- **Company Owner Dashboard (`/cms/review`, `/cms/companies/:id/members`):** Giao diện Split Workbench duyệt/từ chối/yêu cầu sửa bài viết, quản lý nhân sự tòa soạn, chuyển giao quyền sở hữu, giải thể tòa soạn và tab **Kiểm duyệt bình luận** thuộc phạm vi tòa soạn.
- **Admin Portal (`/cms/admin/*`):** Thống kê toàn hệ thống 6 chỉ số (Redis 15m + Force Refresh), phê duyệt hồ sơ pháp lý tòa soạn, quản lý người dùng (khóa tài khoản + thu hồi toàn bộ Refresh Token + chỉ định khẩn cấp Owner), xử lý báo cáo vi phạm bài viết & bình luận, và phát sóng thông báo khẩn cấp (`System Broadcast`).

### 2.4. Vận hành, Bảo mật & SEO
- **Bảo mật:** JWT Access Token lưu in-memory + Refresh Token HttpOnly Cookie (`SameSite=None; Secure`) có **Token Rotation & Reuse Detection**, `DOMPurify` + `HtmlSanitizer` chống Stored XSS, `xmin` chống xung đột cập nhật, Rate Limiting theo từng endpoint nhạy cảm.
- **Hangfire Recurring Jobs:**
  - `sync-article-views` (mỗi 5 phút): Đồng bộ lượt xem từ Redis vào PostgreSQL bằng Lua Script nguyên tử.
  - `cleanup-orphan-media` (02:00 sáng Chủ Nhật hàng tuần): Tự động quét & xóa ảnh Cloudinary mồ côi quá 30 ngày (bảo vệ tuyệt đối `Article.CoverImageId`, `Article.ContentHtml` theo cả `Url`/`PublicId`, `User.AvatarUrl` và `Company.AvatarUrl`).
- **SEO & Social Graph Sharing:**
  - `GET /api/v1/rss` và `GET /api/v1/rss/{categorySlug}`: RSS 2.0 chuẩn XML UTF-8 (RFC-822, `<dc:creator>`, `<enclosure>`, mô tả AI).
  - `GET /sitemap-news.xml`: Google News Sitemap (bài xuất bản trong vòng 48 giờ).
  - `GET /share/articles/{slug}` & `GET /api/v1/seo/og/articles/{slug}`: Dynamic OpenGraph & Twitter Card cho crawler Facebook, Zalo, X, Telegram (kèm `Vary: User-Agent`, tự chuyển hướng sang SPA với trình duyệt thường).

---

## 3. Kiến trúc & Công nghệ sử dụng

| Tầng | Công nghệ & Thư viện |
|---|---|
| **Frontend** | React 19, TypeScript, Vite 8, Tailwind CSS v4, TanStack Query v5, React Router v7, Radix UI, TipTap v3, Framer Motion, Recharts, Lucide Icons, Axios, `@microsoft/signalr`, DOMPurify |
| **Backend** | ASP.NET Core `.NET 10`, Clean Architecture, MediatR (CQRS + Validation/Logging/Transaction Behaviors), FluentValidation, EF Core + Npgsql |
| **Cơ sở dữ liệu & Cache** | PostgreSQL (Supabase) + `pgvector` (HNSW Index), Redis (`StackExchange.Redis` — Cache-Aside, Lua Scripts, Distributed Lock) |
| **AI & Media & Real-time** | Google Gemini API (`gemini-embedding-001`, `gemini-flash`), Hangfire (PostgreSQL Storage), SignalR, Cloudinary (`CloudinaryDotNet`) |
| **DevOps & CI/CD** | Docker (Multi-stage, non-root, Workstation GC), GitHub Actions (4 parallel jobs + Snyk SCA), Render (Backend), Vercel (Frontend) |

---

## 4. Cấu trúc thư mục Monorepo

```text
NewsHub/
├── .github/workflows/                 # CI/CD GitHub Actions (Backend, Frontend, Docker, Snyk)
├── backend/
│   ├── NewsHub.slnx                   # Solution .NET 10
│   ├── Dockerfile                     # Multi-stage Docker tối ưu RAM 512MB
│   ├── .env.example                   # Mẫu biến môi trường đầy đủ
│   ├── src/
│   │   ├── NewsHub.Domain/            # 21 Entities, Value Objects, Enums, Domain Exceptions
│   │   ├── NewsHub.Application/       # CQRS Commands/Queries theo Vertical Slice, DTOs, Validators, Interfaces
│   │   ├── NewsHub.Infrastructure/    # EF Core DbContext, Migrations, Seeder, Redis, Hangfire Jobs, Cloudinary, Gemini AI
│   │   └── NewsHub.API/               # 15 Controllers, SignalR Hubs, Middlewares, Extensions, Program.cs
│   └── tests/
│       ├── NewsHub.Domain.Tests/      # 79 Domain Unit Tests
│       └── NewsHub.Application.Tests/ # 583 Application, Job, Controller, Security & Integration Tests
├── frontend/
│   ├── index.html                     # Entry HTML + Anti-FOUC Theme + RSS/OG discovery
│   ├── vercel.json                    # SPA Rewrites & Security Headers
│   └── src/
│       ├── components/                # Common UI, Layout (Header, MegaMenu, CmsLayout), Radix primitives
│       ├── features/                  # 12 Modules: admin, articles, auth, categories, comments, companies, company-owner, journalist, notifications, reader, search, tags
│       ├── hooks/                     # Auth, SignalR, Theme, Debounce hooks
│       ├── lib/                       # TanStack Query client & queryKeys
│       ├── routes/                    # React Router v7 & ProtectedRoute
│       ├── services/                  # Axios client (Single-Flight Refresh Queue) & API services
│       ├── types/                     # TypeScript Contracts
│       └── utils/                     # Formatters, Sanitization, Helpers
```

---

## 5. Hướng dẫn Cài đặt & Chạy Local

### 5.1. Yêu cầu môi trường

| Công cụ | Phiên bản khuyến nghị |
|---|---|
| **.NET SDK** | `10.0.x` |
| **Node.js** | `22.x LTS` |
| **PostgreSQL** | `16+` có extension `pgvector` (hoặc dùng [Supabase](https://supabase.com)) |
| **Redis** | `7.x` (Docker local hoặc Upstash / Redis Cloud) |

### 5.2. Khởi chạy Backend

1. Sao chép file cấu hình mẫu và điền thông tin kết nối (PostgreSQL, Redis, JWT, Cloudinary, Gemini, AdminSeed, Seo):
   ```bash
   cp backend/.env.example backend/.env
   ```
2. Áp dụng EF Core Migrations lên cơ sở dữ liệu:
   ```bash
   dotnet ef database update --project backend/src/NewsHub.Infrastructure --startup-project backend/src/NewsHub.API
   ```
3. *(Tùy chọn)* Nạp dữ liệu mẫu phục vụ kiểm thử (chuyên mục, tòa soạn, bài viết tiêu điểm, thẻ sự kiện, vector embedding, bình luận & báo cáo):
   ```bash
   dotnet run --project backend/src/NewsHub.API -- --seed-only
   ```
4. Khởi động Backend API:
   ```bash
   dotnet run --project backend/src/NewsHub.API
   ```
   - Health Check: `GET /health/live`, `GET /health/ready`
   - Hangfire Dashboard: `/hangfire` (bảo vệ bằng HTTP Basic Auth cấu hình trong `.env`)
   - RSS Feed: `GET /api/v1/rss` | Google News Sitemap: `GET /sitemap-news.xml`

### 5.3. Khởi chạy Frontend

```bash
cd frontend
npm install
npm run dev
```
Ứng dụng mặc định chạy tại `http://localhost:5173`.

---

## 6. Kiểm thử & Chất lượng mã nguồn

- **Chạy toàn bộ 662 Backend Tests:**
  ```bash
  dotnet test backend/NewsHub.slnx
  ```
- **Kiểm tra ESLint & Build Production Frontend:**
  ```bash
  npm --prefix frontend run lint
  npm --prefix frontend run build
  ```

---

## Giấy phép

Dự án phát hành theo giấy phép **MIT License**.
