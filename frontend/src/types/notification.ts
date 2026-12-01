export type NotificationTypeName =
  | 'SystemBroadcast'
  | 'ArticleStatusChanged'
  | 'AiSummaryCompleted'
  | 'SecurityAlert'
  | 'CompanyInvitation'
  | 'CompanyJoinRequest'
  | 'CompanyMembershipChanged'
  | 'CompanyArticlePublished'

export type RawNotificationType = NotificationTypeName | number | string

const NOTIFICATION_TYPE_BY_ID: Record<number, NotificationTypeName> = {
  1: 'SystemBroadcast',
  2: 'ArticleStatusChanged',
  3: 'AiSummaryCompleted',
  4: 'SecurityAlert',
  5: 'CompanyInvitation',
  6: 'CompanyJoinRequest',
  7: 'CompanyMembershipChanged',
  8: 'CompanyArticlePublished',
}

const VALID_NOTIFICATION_TYPES = new Set<NotificationTypeName>(
  Object.values(NOTIFICATION_TYPE_BY_ID),
)

export function normalizeNotificationType(value: RawNotificationType): NotificationTypeName {
  if (typeof value === 'number') {
    return NOTIFICATION_TYPE_BY_ID[value] ?? 'SystemBroadcast'
  }
  if (VALID_NOTIFICATION_TYPES.has(value as NotificationTypeName)) {
    return value as NotificationTypeName
  }
  const asNum = Number(value)
  if (!Number.isNaN(asNum) && NOTIFICATION_TYPE_BY_ID[asNum]) {
    return NOTIFICATION_TYPE_BY_ID[asNum]
  }
  return 'SystemBroadcast'
}

export const NOTIFICATION_TYPE_LABELS: Record<NotificationTypeName, string> = {
  SystemBroadcast: 'Hệ thống',
  ArticleStatusChanged: 'Trạng thái bài viết',
  AiSummaryCompleted: 'Tóm tắt AI',
  SecurityAlert: 'Bảo mật',
  CompanyInvitation: 'Lời mời tòa soạn',
  CompanyJoinRequest: 'Đơn gia nhập',
  CompanyMembershipChanged: 'Thành viên tòa soạn',
  CompanyArticlePublished: 'Tòa soạn xuất bản',
}

export interface NotificationItemDto {
  id: string
  type: RawNotificationType
  title: string
  message: string
  relatedEntityId: string | null
  targetUrl: string | null
  isRead: boolean
  readAt: string | null
  createdAt: string
}

export interface RealtimeNotificationPayload {
  id: string
  type: RawNotificationType
  title: string
  message: string
  relatedEntityId?: string | null
  targetUrl?: string | null
  createdAt: string
}

export interface UnreadNotificationCountDto {
  unreadCount: number
}

export interface NotificationsQueryParams {
  pageNumber?: number
  pageSize?: number
  isRead?: boolean | null
}

export interface SystemBroadcastPayload {
  title: string
  message: string
  receivedAt: string
}

export function isSafeInternalUrl(url: string | null | undefined): url is string {
  return Boolean(url && url.startsWith('/') && !url.startsWith('//'))
}
