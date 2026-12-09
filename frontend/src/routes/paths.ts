import type { SearchMode, SearchTab } from '@/types/search'

export const ROUTES = {
  HOME: '/',
  CATEGORY: '/categories/:slug',
  TAG: '/tags/:slug',
  SEARCH: '/search',
  AUTHOR_PROFILE: '/authors/:id',
  ARTICLE_PREVIEW: '/articles/preview',
  ARTICLE_PREVIEW_SHORT: '/p/:code',
  ARTICLE_DETAIL: '/articles/:slug',
  COMPANY_PROFILE: '/companies/:idOrCode',
  PROFILE: '/me/profile',
  DASHBOARD: '/me/dashboard',
  NOTIFICATIONS: '/me/notifications',
  CONTACT: '/contact',
  AUTH: {
    ROOT: '/auth',
    LOGIN: '/auth/login',
    REGISTER: '/auth/register',
  },
  CMS: {
    ROOT: '/cms',
    ARTICLES: '/cms/articles',
    EDITOR: '/cms/editor',
    EDITOR_EDIT: '/cms/editor/:id',
    COMPANIES: '/cms/companies',
    COMPANY_MEMBERS: '/cms/companies/:id/members',
    REVIEW: '/cms/review',
    ADMIN: '/cms/admin',
    ADMIN_CATEGORIES: '/cms/admin/categories',
    ADMIN_COMPANIES: '/cms/admin/companies',
    ADMIN_USERS: '/cms/admin/users',
    ADMIN_REPORTS: '/cms/admin/reports',
    ADMIN_CONTACTS: '/cms/admin/contacts',
  },
} as const

export function buildCompanyProfilePath(idOrCode: string): string {
  return `/companies/${encodeURIComponent(idOrCode)}`
}

export function buildAuthorProfilePath(authorId: string): string {
  return `/authors/${encodeURIComponent(authorId)}`
}

export function buildCmsCompanyMembersPath(companyId: string): string {
  return `/cms/companies/${encodeURIComponent(companyId)}/members`
}

export function buildCmsEditorPath(articleId?: string): string {
  return articleId ? `/cms/editor/${encodeURIComponent(articleId)}` : ROUTES.CMS.EDITOR
}

export function buildCategoryPath(slug: string): string {
  return `/categories/${encodeURIComponent(slug)}`
}

export function buildTagPath(slug: string): string {
  return `/tags/${encodeURIComponent(slug)}`
}

export function buildArticleDetailPath(slug: string): string {
  return `/articles/${encodeURIComponent(slug)}`
}

export function buildDraftPreviewPath(token: string): string {
  return `${ROUTES.ARTICLE_PREVIEW}?token=${encodeURIComponent(token)}`
}

export function buildShortPreviewPath(code: string): string {
  return `/p/${encodeURIComponent(code)}`
}

export function buildDashboardPath(tab?: 'bookmarks' | 'history' | 'following'): string {
  return tab ? `${ROUTES.DASHBOARD}?tab=${tab}` : ROUTES.DASHBOARD
}

export function buildSearchPath(
  query?: string,
  mode: SearchMode = 'ai',
  tab?: SearchTab,
): string {
  const params = new URLSearchParams()
  const clean = query?.trim()
  if (clean) {
    params.set('q', clean)
  }
  if (tab && tab !== 'articles') {
    params.set('tab', tab)
  } else if (mode !== 'ai') {
    params.set('mode', mode)
  }
  const qs = params.toString()
  return qs ? `${ROUTES.SEARCH}?${qs}` : ROUTES.SEARCH
}
