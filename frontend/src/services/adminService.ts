import type {
  AdminAnalyticsOverviewDto,
  AdminArticleReportDto,
  AdminContactMessageDto,
  AdminContactsQueryParams,
  AdminReportsQueryParams,
  AdminUserSummaryDto,
  AdminUsersQueryParams,
  EmergencyAssignOwnerPayload,
  PendingCompanyAdminDto,
  ResolveArticleReportPayload,
  ResolveContactPayload,
  ReviewCompanyStatusPayload,
  SendSystemBroadcastPayload,
  SubmitContactPayload,
  ToggleUserStatusPayload,
  ToggleUserStatusResult,
} from '@/types/admin'
import type { ApiResponse, PagedApiResponse } from '@/types/api'
import type { CompanyMemberDto } from '@/types/company'
import { apiClient, unwrapData, unwrapPaged } from './apiClient'

export const adminService = {
  async getAnalyticsOverview(forceRefresh = false): Promise<AdminAnalyticsOverviewDto> {
    return unwrapData(
      apiClient.get<ApiResponse<AdminAnalyticsOverviewDto>>('/api/v1/admin/analytics/overview', {
        params: forceRefresh ? { forceRefresh: true } : undefined,
      }),
    )
  },

  async getUsers(params: AdminUsersQueryParams = {}): Promise<PagedApiResponse<AdminUserSummaryDto>> {
    const query: Record<string, string | number | boolean> = {
      pageNumber: params.pageNumber ?? 1,
      pageSize: params.pageSize ?? 10,
    }
    if (params.role) {
      query.role = params.role
    }
    if (typeof params.isActive === 'boolean') {
      query.isActive = params.isActive
    }
    if (params.searchTerm?.trim()) {
      query.searchTerm = params.searchTerm.trim()
    }

    return unwrapPaged(
      apiClient.get<PagedApiResponse<AdminUserSummaryDto>>('/api/v1/admin/users', {
        params: query,
      }),
    )
  },

  async toggleUserStatus(
    userId: string,
    payload: ToggleUserStatusPayload,
  ): Promise<ToggleUserStatusResult> {
    return unwrapData(
      apiClient.patch<ApiResponse<ToggleUserStatusResult>>(
        `/api/v1/admin/users/${encodeURIComponent(userId)}/status`,
        {
          isActive: payload.isActive,
          lockReason: payload.lockReason?.trim() || null,
        },
      ),
    )
  },

  async approvePressCard(userId: string, pressCardNumber: string): Promise<{ message: string }> {
    return unwrapData(
      apiClient.post<ApiResponse<{ message: string }>>(
        `/api/v1/admin/users/${encodeURIComponent(userId)}/press-card/approve`,
        { pressCardNumber },
      ),
    )
  },

  async getPendingCompanies(
    pageNumber = 1,
    pageSize = 10,
  ): Promise<PagedApiResponse<PendingCompanyAdminDto>> {
    return unwrapPaged(
      apiClient.get<PagedApiResponse<PendingCompanyAdminDto>>('/api/v1/admin/companies/pending', {
        params: { pageNumber, pageSize },
      }),
    )
  },

  async reviewCompanyStatus(
    companyId: string,
    payload: ReviewCompanyStatusPayload,
  ): Promise<string> {
    return unwrapData(
      apiClient.patch<ApiResponse<string>>(
        `/api/v1/admin/companies/${encodeURIComponent(companyId)}/status`,
        {
          status: payload.status,
          rejectionReason: payload.rejectionReason?.trim() || null,
        },
      ),
    )
  },

  async getCompanyMembers(companyId: string): Promise<CompanyMemberDto[]> {
    return unwrapData(
      apiClient.get<ApiResponse<CompanyMemberDto[]>>(
        `/api/v1/admin/companies/${encodeURIComponent(companyId)}/members`,
      ),
    )
  },

  async emergencyAssignOwner(
    companyId: string,
    payload: EmergencyAssignOwnerPayload,
  ): Promise<string> {
    return unwrapData(
      apiClient.patch<ApiResponse<string>>(
        `/api/v1/admin/companies/${encodeURIComponent(companyId)}/assign-owner`,
        {
          newOwnerId: payload.newOwnerId,
          reason: payload.reason.trim(),
        },
      ),
    )
  },

  async getArticleReports(
    params: AdminReportsQueryParams = {},
  ): Promise<PagedApiResponse<AdminArticleReportDto>> {
    const query: Record<string, string | number> = {
      pageNumber: params.pageNumber ?? 1,
      pageSize: params.pageSize ?? 10,
    }
    if (params.status) {
      query.status = params.status
    }
    if (params.articleId) {
      query.articleId = params.articleId
    }

    return unwrapPaged(
      apiClient.get<PagedApiResponse<AdminArticleReportDto>>('/api/v1/admin/reports', {
        params: query,
      }),
    )
  },

  async resolveArticleReport(
    reportId: string,
    payload: ResolveArticleReportPayload,
  ): Promise<AdminArticleReportDto> {
    return unwrapData(
      apiClient.patch<ApiResponse<AdminArticleReportDto>>(
        `/api/v1/admin/reports/${encodeURIComponent(reportId)}`,
        {
          status: payload.status,
          archiveArticle: payload.archiveArticle,
          adminNote: payload.adminNote?.trim() || null,
        },
      ),
    )
  },

  async sendSystemBroadcast(payload: SendSystemBroadcastPayload): Promise<{ message: string }> {
    return unwrapData(
      apiClient.post<ApiResponse<{ message: string }>>('/api/v1/admin/notifications/broadcast', {
        title: payload.title.trim(),
        message: payload.message.trim(),
      }),
    )
  },

  async submitContactMessage(payload: SubmitContactPayload): Promise<AdminContactMessageDto> {
    return unwrapData(
      apiClient.post<ApiResponse<AdminContactMessageDto>>('/api/v1/contact', {
        topic: payload.topic.trim(),
        subject: payload.subject.trim(),
        message: payload.message.trim(),
        contactEmail: payload.contactEmail?.trim() || null,
      }),
    )
  },

  async getContactMessages(
    params: AdminContactsQueryParams = {},
  ): Promise<PagedApiResponse<AdminContactMessageDto>> {
    const query: Record<string, string | number> = {
      pageNumber: params.pageNumber ?? 1,
      pageSize: params.pageSize ?? 10,
    }
    if (params.status) {
      query.status = params.status
    }

    return unwrapPaged(
      apiClient.get<PagedApiResponse<AdminContactMessageDto>>('/api/v1/admin/contacts', {
        params: query,
      }),
    )
  },

  async resolveContactMessage(
    contactId: string,
    payload: ResolveContactPayload,
  ): Promise<AdminContactMessageDto> {
    return unwrapData(
      apiClient.patch<ApiResponse<AdminContactMessageDto>>(
        `/api/v1/admin/contacts/${encodeURIComponent(contactId)}`,
        {
          adminNote: payload.adminNote?.trim() || null,
        },
      ),
    )
  },
}
