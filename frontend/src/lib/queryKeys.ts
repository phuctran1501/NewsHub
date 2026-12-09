import type {
  AdminContactsQueryParams,
  AdminReportsQueryParams,
  AdminUsersQueryParams,
} from '@/types/admin'
import type { MyArticlesQueryParams, PublishedArticlesQueryParams } from '@/types/article'
import type { ArticleCommentsQueryParams, ModerationCommentsQueryParams } from '@/types/comment'
import type { NotificationsQueryParams } from '@/types/notification'
import type { SearchMode } from '@/types/search'
import type { TagArticlesQueryParams } from '@/types/tag'

export const queryKeys = {
  account: {
    me: () => ['account', 'me'] as const,
  },
  categories: {
    all: () => ['categories', 'all'] as const,
    bySlug: (slug: string) => ['categories', 'slug', slug] as const,
  },
  tags: {
    all: () => ['tags'] as const,
    trending: (limit = 10) => ['tags', 'trending', limit] as const,
    search: (q: string, limit = 10) => ['tags', 'search', { q, limit }] as const,
    detail: (slug: string) => ['tags', 'detail', slug] as const,
    articles: (slug: string, params: TagArticlesQueryParams = {}) =>
      ['tags', 'articles', slug, params] as const,
  },
  comments: {
    all: () => ['comments'] as const,
    byArticle: (articleId: string, params: ArticleCommentsQueryParams = {}) =>
      ['comments', 'article', articleId, params] as const,
    byArticlePrefix: (articleId: string) => ['comments', 'article', articleId] as const,
    moderation: (params: ModerationCommentsQueryParams = {}) =>
      ['comments', 'moderation', params] as const,
    moderationPrefix: () => ['comments', 'moderation'] as const,
  },
  articles: {
    all: () => ['articles'] as const,
    published: (params: PublishedArticlesQueryParams) =>
      ['articles', 'published', params] as const,
    myArticles: (params: MyArticlesQueryParams) => ['articles', 'my-articles', params] as const,
    detail: (slug: string) => ['articles', 'detail', slug] as const,
    editDetail: (id: string) => ['articles', 'edit-detail', id] as const,
    aiSummary: (articleId: string) => ['articles', 'ai-summary', articleId] as const,
    aiSummaryReadonly: (articleId: string) =>
      ['articles', 'ai-summary-readonly', articleId] as const,
    related: (articleId: string, limit = 4) => ['articles', 'related', articleId, limit] as const,
    preview: (token: string) => ['articles', 'preview', token] as const,
  },
  bookmarks: {
    all: () => ['bookmarks'] as const,
    list: (pageNumber = 1, pageSize = 50) => ['bookmarks', 'list', { pageNumber, pageSize }] as const,
  },
  readingHistory: {
    all: () => ['reading-history'] as const,
    list: (pageNumber = 1, pageSize = 10) =>
      ['reading-history', 'list', { pageNumber, pageSize }] as const,
  },
  notifications: {
    all: () => ['notifications'] as const,
    list: (params: NotificationsQueryParams = {}) => ['notifications', 'list', params] as const,
    unreadCount: () => ['notifications', 'unread-count'] as const,
  },
  search: {
    all: () => ['search'] as const,
    discover: (q: string, limit = 5) => ['search', 'discover', { q, limit }] as const,
    ai: (q: string, limit: number) => ['search', 'ai', { q, limit }] as const,
    keyword: (params: {
      q: string
      pageNumber: number
      pageSize: number
      sortBy: string
      mode: SearchMode
    }) => ['search', 'keyword', params] as const,
  },
  authors: {
    all: () => ['authors'] as const,
    list: (params: { pageNumber?: number; pageSize?: number; searchTerm?: string }) =>
      ['authors', 'list', params] as const,
    profile: (id: string) => ['authors', 'profile', id] as const,
  },
  companies: {
    all: () => ['companies'] as const,
    publicList: (params: { pageNumber?: number; pageSize?: number; searchTerm?: string }) =>
      ['companies', 'public', params] as const,
    following: (pageNumber = 1, pageSize = 50) =>
      ['companies', 'following', { pageNumber, pageSize }] as const,
    myCompanies: () => ['companies', 'my-companies'] as const,
    search: (params: { searchTerm?: string; pageNumber?: number; pageSize?: number }) =>
      ['companies', 'search', params] as const,
    myInvitations: () => ['companies', 'my-invitations'] as const,
    internalArticles: (companyId: string, params: { pageNumber?: number; pageSize?: number }) =>
      ['companies', 'internal-articles', companyId, params] as const,
    publicProfile: (idOrCode: string) => ['companies', 'public-profile', idOrCode] as const,
    pendingArticles: (companyId: string, params: { pageNumber?: number; pageSize?: number }) =>
      ['companies', 'pending-articles', companyId, params] as const,
    members: (companyId: string) => ['companies', 'members', companyId] as const,
    joinRequests: (companyId: string) => ['companies', 'join-requests', companyId] as const,
  },
  media: {
    myMedia: (params?: { pageNumber?: number; pageSize?: number; folder?: string }) =>
      ['media', 'my-media', params ?? {}] as const,
  },
  utility: {
    weather: () => ['utility', 'weather', 'vn-8-cities'] as const,
    marketTicker: () => ['utility', 'market-ticker'] as const,
  },
  admin: {
    all: () => ['admin'] as const,
    analytics: () => ['admin', 'analytics'] as const,
    usersAll: () => ['admin', 'users'] as const,
    users: (params: AdminUsersQueryParams = {}) => ['admin', 'users', params] as const,
    pendingCompanies: (pageNumber = 1, pageSize = 10) =>
      ['admin', 'pending-companies', { pageNumber, pageSize }] as const,
    companyMembers: (companyId: string) => ['admin', 'company-members', companyId] as const,
    reports: (params: AdminReportsQueryParams = {}) => ['admin', 'reports', params] as const,
    contacts: (params: AdminContactsQueryParams = {}) => ['admin', 'contacts', params] as const,
  },
} as const
