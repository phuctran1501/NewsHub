import type { UserRoleName, UserRoleValue } from './auth'

// ==========================================
// 1. SYSTEM ANALYTICS OVERVIEW
// ==========================================

export interface ArticlesCountSummaryDto {
  total: number
  draft: number
  published: number
  archived: number
}

export interface RecentArticlesSummaryDto {
  last7Days: number
  last30Days: number
}

export interface TopBookmarkedArticleDto {
  articleId: string
  title: string
  slug: string
  bookmarkCount: number
}

export interface TopJournalistDto {
  authorId: string
  fullName: string
  email: string
  publishedArticlesCount: number
}

export interface TopCategoryDto {
  categoryId: string
  name: string
  articleCount: number
}

export interface AdminAnalyticsOverviewDto {
  articlesCount: ArticlesCountSummaryDto
  recentArticles: RecentArticlesSummaryDto
  totalReads: number
  topBookmarkedArticles: TopBookmarkedArticleDto[]
  topJournalists: TopJournalistDto[]
  topCategories: TopCategoryDto[]
}

// ==========================================
// 2. USER & ACCESS MANAGEMENT
// ==========================================

export interface AdminUserSummaryDto {
  id: string
  email: string
  fullName: string
  avatarUrl: string | null
  phoneNumber: string | null
  pressCardNumber: string | null
  isPressCardVerified: boolean
  bio: string | null
  role: UserRoleValue | UserRoleName
  isActive: boolean
  createdAt: string
  updatedAt: string | null
}

export interface AdminUsersQueryParams {
  pageNumber?: number
  pageSize?: number
  role?: UserRoleName | ''
  isActive?: boolean | null
  searchTerm?: string
}

export interface ToggleUserStatusPayload {
  isActive: boolean
  lockReason?: string | null
}

export interface ToggleUserStatusResult {
  message: string
  userId: string
  isActive: boolean
}

// ==========================================
// 3. COMPANY APPROVAL & EMERGENCY OWNER
// ==========================================

export interface PendingCompanyAdminDto {
  id: string
  name: string
  code: string
  taxCode: string
  ownerId: string
  ownerName: string
  ownerEmail: string
  ownerPressCardNumber: string | null
  status: number | string
  createdAt: string
}

export interface ReviewCompanyStatusPayload {
  status: 'Approved' | 'Rejected'
  rejectionReason?: string | null
}

export interface EmergencyAssignOwnerPayload {
  newOwnerId: string
  reason: string
}

// ==========================================
// 4. ARTICLE REPORTS & SYSTEM BROADCAST
// ==========================================

export type ReportStatusName = 'Pending' | 'Resolved' | 'Dismissed'
export type ReportStatusValue = 1 | 2 | 3 | ReportStatusName

export type ReportReasonName =
  | 'Spam'
  | 'Misinformation'
  | 'Harassment'
  | 'CopyrightViolation'
  | 'Other'
export type ReportReasonValue = 1 | 2 | 3 | 4 | 5 | ReportReasonName

export function resolveReportStatusName(status: ReportStatusValue | number | string): ReportStatusName {
  if (status === 2 || status === 'Resolved') return 'Resolved'
  if (status === 3 || status === 'Dismissed') return 'Dismissed'
  return 'Pending'
}

export function resolveReportReasonName(reason: ReportReasonValue | number | string): ReportReasonName {
  if (reason === 1 || reason === 'Spam') return 'Spam'
  if (reason === 2 || reason === 'Misinformation') return 'Misinformation'
  if (reason === 3 || reason === 'Harassment') return 'Harassment'
  if (reason === 4 || reason === 'CopyrightViolation') return 'CopyrightViolation'
  return 'Other'
}

export function getReportReasonLabel(reason: ReportReasonValue | number | string): string {
  const normalized = resolveReportReasonName(reason)
  switch (normalized) {
    case 'Spam':
      return 'Spam / Quảng cáo rác'
    case 'Misinformation':
      return 'Tin giả / Sai sự thật'
    case 'Harassment':
      return 'Quấy rối / Xúc phạm'
    case 'CopyrightViolation':
      return 'Vi phạm bản quyền'
    default:
      return 'Lý do khác'
  }
}

export function getReportStatusLabel(status: ReportStatusValue | number | string): string {
  const normalized = resolveReportStatusName(status)
  switch (normalized) {
    case 'Resolved':
      return 'Đã xử lý'
    case 'Dismissed':
      return 'Đã bác bỏ'
    default:
      return 'Chờ xử lý'
  }
}

export interface AdminReportUserSummaryDto {
  id: string
  fullName: string
  email: string
}

export interface AdminArticleReportDto {
  id: string
  articleId: string
  articleTitle: string
  articleSlug: string
  reporter: AdminReportUserSummaryDto | null
  reason: ReportReasonValue
  details: string | null
  status: ReportStatusValue
  createdAt: string
  resolvedAt: string | null
  resolvedBy: string | null
}

export interface AdminReportsQueryParams {
  pageNumber?: number
  pageSize?: number
  status?: ReportStatusName | ''
  articleId?: string
}

export interface ResolveArticleReportPayload {
  status: 'Resolved' | 'Dismissed'
  archiveArticle: boolean
  adminNote?: string | null
}

export interface SendSystemBroadcastPayload {
  title: string
  message: string
}

// ==========================================
// 5. USER CONTACT & SUPPORT INBOX
// ==========================================

export type ContactMessageStatusName = 'Pending' | 'Resolved'
export type ContactMessageStatusValue = 1 | 2 | ContactMessageStatusName

export function resolveContactStatusName(
  status: ContactMessageStatusValue | number | string,
): ContactMessageStatusName {
  if (status === 2 || status === 'Resolved') return 'Resolved'
  return 'Pending'
}

export interface AdminContactMessageDto {
  id: string
  userId: string | null
  senderName: string
  senderEmail: string
  topic: string
  subject: string
  message: string
  status: ContactMessageStatusValue
  adminNote: string | null
  createdAt: string
  resolvedAt: string | null
  resolvedBy: string | null
}

export interface AdminContactsQueryParams {
  pageNumber?: number
  pageSize?: number
  status?: ContactMessageStatusName | ''
}

export interface SubmitContactPayload {
  topic: string
  subject: string
  message: string
  contactEmail?: string | null
}

export interface ResolveContactPayload {
  adminNote?: string | null
}
