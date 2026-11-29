import type { ApiResponse, PagedApiResponse } from '@/types/api'
import type {
  CompanyMemberDto,
  CompanyRequestDto,
  CompanySummaryDto,
  CreateCompanyPayload,
  CreateCompanyResultDto,
  EditorialArticleDto,
  FollowedCompanyDto,
  JournalistSearchResultDto,
  MyCompanyDto,
  PublicCompanyDto,
  ReviewEditorialArticlePayload,
  UpdateCompanyProfilePayload,
} from '@/types/company'
import { apiClient, unwrapData, unwrapPaged } from './apiClient'

export const companyService = {
  async getPublicCompanies(
    params?: {
      pageNumber?: number
      pageSize?: number
      searchTerm?: string
    },
    signal?: AbortSignal,
  ): Promise<PagedApiResponse<PublicCompanyDto>> {
    return unwrapPaged(
      apiClient.get<PagedApiResponse<PublicCompanyDto>>('/api/v1/companies/public', {
        signal,
        params: {
          pageNumber: params?.pageNumber ?? 1,
          pageSize: params?.pageSize ?? 6,
          searchTerm: params?.searchTerm || undefined,
        },
      }),
    )
  },

  async getFollowedCompanies(
    params?: { pageNumber?: number; pageSize?: number },
    signal?: AbortSignal,
  ): Promise<PagedApiResponse<FollowedCompanyDto>> {
    return unwrapPaged(
      apiClient.get<PagedApiResponse<FollowedCompanyDto>>('/api/v1/companies/following', {
        signal,
        params: {
          pageNumber: params?.pageNumber ?? 1,
          pageSize: params?.pageSize ?? 50,
        },
      }),
    )
  },

  async followCompany(companyId: string): Promise<string> {
    return unwrapData(
      apiClient.post<ApiResponse<string>>(`/api/v1/companies/${companyId}/follow`),
    )
  },

  async unfollowCompany(companyId: string): Promise<string> {
    return unwrapData(
      apiClient.delete<ApiResponse<string>>(`/api/v1/companies/${companyId}/follow`),
    )
  },

  async getMyCompanies(signal?: AbortSignal): Promise<MyCompanyDto[]> {
    return unwrapData(
      apiClient.get<ApiResponse<MyCompanyDto[]>>('/api/v1/companies/my-companies', { signal }),
    )
  },

  async searchCompanies(
    params?: {
      searchTerm?: string
      pageNumber?: number
      pageSize?: number
    },
    signal?: AbortSignal,
  ): Promise<PagedApiResponse<CompanySummaryDto>> {
    return unwrapPaged(
      apiClient.get<PagedApiResponse<CompanySummaryDto>>('/api/v1/companies/search', {
        signal,
        params: {
          searchTerm: params?.searchTerm?.trim() || undefined,
          pageNumber: params?.pageNumber ?? 1,
          pageSize: params?.pageSize ?? 10,
        },
      }),
    )
  },

  async requestJoinCompany(companyId: string): Promise<CompanyRequestDto> {
    return unwrapData(
      apiClient.post<ApiResponse<CompanyRequestDto>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/join-requests`,
      ),
    )
  },

  async getMyInvitations(signal?: AbortSignal): Promise<CompanyRequestDto[]> {
    return unwrapData(
      apiClient.get<ApiResponse<CompanyRequestDto[]>>('/api/v1/companies/my-invitations', {
        signal,
      }),
    )
  },

  async respondToInvitation(requestId: string, accept: boolean): Promise<string> {
    return unwrapData(
      apiClient.post<ApiResponse<string>>(
        `/api/v1/companies/invitations/${encodeURIComponent(requestId)}/respond`,
        { accept },
      ),
    )
  },

  async leaveCompany(companyId: string): Promise<string> {
    return unwrapData(
      apiClient.post<ApiResponse<string>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/leave`,
      ),
    )
  },

  async getCompanyInternalArticles(
    companyId: string,
    params?: { pageNumber?: number; pageSize?: number },
    signal?: AbortSignal,
  ): Promise<PagedApiResponse<EditorialArticleDto>> {
    return unwrapPaged(
      apiClient.get<PagedApiResponse<EditorialArticleDto>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/articles`,
        {
          signal,
          params: {
            pageNumber: params?.pageNumber ?? 1,
            pageSize: params?.pageSize ?? 10,
          },
        },
      ),
    )
  },

  async getPublicCompanyProfile(
    idOrCode: string,
    signal?: AbortSignal,
  ): Promise<PublicCompanyDto> {
    return unwrapData(
      apiClient.get<ApiResponse<PublicCompanyDto>>(
        `/api/v1/companies/public/${encodeURIComponent(idOrCode)}`,
        { signal },
      ),
    )
  },

  async createCompany(payload: CreateCompanyPayload): Promise<CreateCompanyResultDto> {
    return unwrapData(
      apiClient.post<ApiResponse<CreateCompanyResultDto>>('/api/v1/companies', payload),
    )
  },

  async updateCompanyProfile(
    companyId: string,
    payload: UpdateCompanyProfilePayload,
  ): Promise<PublicCompanyDto> {
    return unwrapData(
      apiClient.put<ApiResponse<PublicCompanyDto>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/profile`,
        payload,
      ),
    )
  },

  async getPendingEditorialArticles(
    companyId: string,
    params?: { pageNumber?: number; pageSize?: number },
    signal?: AbortSignal,
  ): Promise<PagedApiResponse<EditorialArticleDto>> {
    return unwrapPaged(
      apiClient.get<PagedApiResponse<EditorialArticleDto>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/pending-articles`,
        {
          signal,
          params: {
            pageNumber: params?.pageNumber ?? 1,
            pageSize: params?.pageSize ?? 10,
          },
        },
      ),
    )
  },

  async reviewEditorialArticle(
    companyId: string,
    articleId: string,
    payload: ReviewEditorialArticlePayload,
  ): Promise<string> {
    return unwrapData(
      apiClient.post<ApiResponse<string>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/articles/${encodeURIComponent(articleId)}/review`,
        payload,
      ),
    )
  },

  async getCompanyMembers(
    companyId: string,
    signal?: AbortSignal,
  ): Promise<CompanyMemberDto[]> {
    return unwrapData(
      apiClient.get<ApiResponse<CompanyMemberDto[]>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/members`,
        { signal },
      ),
    )
  },

  async removeCompanyMember(companyId: string, userId: string): Promise<string> {
    return unwrapData(
      apiClient.delete<ApiResponse<string>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/members/${encodeURIComponent(userId)}`,
      ),
    )
  },

  async transferOwnership(companyId: string, newOwnerId: string): Promise<string> {
    return unwrapData(
      apiClient.post<ApiResponse<string>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/transfer-ownership`,
        { newOwnerId },
      ),
    )
  },

  async dissolveCompany(companyId: string): Promise<string> {
    return unwrapData(
      apiClient.delete<ApiResponse<string>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}`,
      ),
    )
  },

  async searchJournalistByEmail(
    companyId: string,
    email: string,
    signal?: AbortSignal,
  ): Promise<JournalistSearchResultDto> {
    return unwrapData(
      apiClient.get<ApiResponse<JournalistSearchResultDto>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/search-journalists`,
        {
          signal,
          params: { email: email.trim() },
        },
      ),
    )
  },

  async inviteJournalist(companyId: string, userId: string): Promise<CompanyRequestDto> {
    return unwrapData(
      apiClient.post<ApiResponse<CompanyRequestDto>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/invitations`,
        { userId },
      ),
    )
  },

  async getCompanyJoinRequests(
    companyId: string,
    signal?: AbortSignal,
  ): Promise<CompanyRequestDto[]> {
    return unwrapData(
      apiClient.get<ApiResponse<CompanyRequestDto[]>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/join-requests`,
        { signal },
      ),
    )
  },

  async respondToJoinRequest(
    companyId: string,
    requestId: string,
    approve: boolean,
  ): Promise<string> {
    return unwrapData(
      apiClient.post<ApiResponse<string>>(
        `/api/v1/companies/${encodeURIComponent(companyId)}/join-requests/${encodeURIComponent(requestId)}/respond`,
        { approve },
      ),
    )
  },
}
