import type { ApiResponse, PagedApiResponse } from '@/types/api'
import type {
  ArticleCommentsQueryParams,
  CommentDto,
  CreateCommentPayload,
  ModerateCommentPayload,
  ModerationCommentDto,
  ModerationCommentsQueryParams,
  ReportCommentPayload,
} from '@/types/comment'
import { apiClient } from './apiClient'

export const commentService = {
  async getArticleComments(
    articleId: string,
    params: ArticleCommentsQueryParams = {},
    signal?: AbortSignal,
  ): Promise<PagedApiResponse<CommentDto>> {
    const response = await apiClient.get<PagedApiResponse<CommentDto>>(
      `/api/v1/articles/${encodeURIComponent(articleId)}/comments`,
      {
        params: {
          pageNumber: params.pageNumber ?? 1,
          pageSize: params.pageSize ?? 10,
        },
        signal,
      },
    )
    return response.data
  },

  async createComment(articleId: string, payload: CreateCommentPayload): Promise<CommentDto> {
    const response = await apiClient.post<ApiResponse<CommentDto>>(
      `/api/v1/articles/${encodeURIComponent(articleId)}/comments`,
      payload,
    )
    return response.data.data
  },

  async deleteComment(commentId: string): Promise<{ message: string }> {
    const response = await apiClient.delete<ApiResponse<{ message: string }>>(
      `/api/v1/comments/${encodeURIComponent(commentId)}`,
    )
    return response.data.data
  },

  async reportComment(
    commentId: string,
    payload: ReportCommentPayload,
  ): Promise<{ message: string }> {
    const response = await apiClient.post<ApiResponse<{ message: string }>>(
      `/api/v1/comments/${encodeURIComponent(commentId)}/report`,
      payload,
    )
    return response.data.data
  },

  async getModerationComments(
    params: ModerationCommentsQueryParams = {},
    signal?: AbortSignal,
  ): Promise<PagedApiResponse<ModerationCommentDto>> {
    const response = await apiClient.get<PagedApiResponse<ModerationCommentDto>>(
      '/api/v1/comments/moderation',
      {
        params: {
          pageNumber: params.pageNumber ?? 1,
          pageSize: params.pageSize ?? 15,
          status: params.status,
          companyId: params.companyId || undefined,
        },
        signal,
      },
    )
    return response.data
  },

  async moderateComment(
    commentId: string,
    payload: ModerateCommentPayload,
  ): Promise<{ message: string }> {
    const response = await apiClient.patch<ApiResponse<{ message: string }>>(
      `/api/v1/comments/${encodeURIComponent(commentId)}/moderate`,
      payload,
    )
    return response.data.data
  },
}
