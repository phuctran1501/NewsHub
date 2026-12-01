import type { ReportReasonValue } from './article'

export type CommentStatusValue = 'Visible' | 'PendingModeration' | 'Hidden'

export const COMMENT_STATUS_VALUES = {
  Visible: 1,
  PendingModeration: 2,
  Hidden: 3,
} as const

export const COMMENT_MODERATION_ACTION_VALUES = {
  Approve: 1,
  Hide: 2,
} as const

export type CommentModerationActionValue =
  (typeof COMMENT_MODERATION_ACTION_VALUES)[keyof typeof COMMENT_MODERATION_ACTION_VALUES]

export interface CommentAuthorDto {
  id: string
  fullName: string
  avatarUrl: string | null
}

export interface CommentDto {
  id: string
  articleId: string
  parentCommentId: string | null
  content: string
  status: CommentStatusValue | string
  moderationReason: string | null
  reportCount: number
  author: CommentAuthorDto
  createdAt: string
  updatedAt: string | null
  replies: CommentDto[]
}

export interface ModerationCommentDto {
  id: string
  articleId: string
  articleTitle: string
  articleSlug: string
  companyId: string | null
  parentCommentId: string | null
  content: string
  status: CommentStatusValue | string
  moderationReason: string | null
  reportCount: number
  reportReasons: string[]
  author: CommentAuthorDto
  createdAt: string
}

export interface CreateCommentPayload {
  content: string
  parentCommentId?: string | null
}

export interface ReportCommentPayload {
  reason: ReportReasonValue
  details?: string
}

export interface ModerateCommentPayload {
  action: CommentModerationActionValue
  reason?: string
}

export interface ArticleCommentsQueryParams {
  pageNumber?: number
  pageSize?: number
}

export interface ModerationCommentsQueryParams {
  pageNumber?: number
  pageSize?: number
  status?: number
  companyId?: string
}
