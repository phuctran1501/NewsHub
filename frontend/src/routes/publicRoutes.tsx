import type { RouteObject } from 'react-router-dom'
import { RootLayout } from '@/components/layout/RootLayout'
import { ArticleDetailPage, DraftPreviewPage } from '@/features/articles'
import { ProfilePage } from '@/features/auth'
import { AuthorProfilePage } from '@/features/authors'
import { CategoryPage } from '@/features/categories'
import { CompanyProfilePage } from '@/features/companies'
import { NotificationsPage } from '@/features/notifications'
import { UserDashboardPage } from '@/features/reader'
import { SearchPage } from '@/features/search'
import { TagArticlesPage } from '@/features/tags'
import { ContactPage } from '@/pages/ContactPage'
import { HomePage } from '@/pages/HomePage'
import { NotFoundPage } from '@/pages/NotFoundPage'
import { ROUTES } from './paths'
import { ProtectedRoute } from './ProtectedRoute'

export const publicRoutes: RouteObject = {
  element: <RootLayout />,
  children: [
    {
      path: ROUTES.HOME,
      element: <HomePage />,
    },
    {
      path: ROUTES.CATEGORY,
      element: <CategoryPage />,
    },
    {
      path: ROUTES.TAG,
      element: <TagArticlesPage />,
    },
    {
      path: ROUTES.SEARCH,
      element: <SearchPage />,
    },
    {
      path: ROUTES.AUTHOR_PROFILE,
      element: <AuthorProfilePage />,
    },
    {
      path: ROUTES.ARTICLE_PREVIEW,
      element: <DraftPreviewPage />,
    },
    {
      path: ROUTES.ARTICLE_PREVIEW_SHORT,
      element: <DraftPreviewPage />,
    },
    {
      path: ROUTES.ARTICLE_DETAIL,
      element: <ArticleDetailPage />,
    },
    {
      path: ROUTES.COMPANY_PROFILE,
      element: <CompanyProfilePage />,
    },
    {
      path: ROUTES.CONTACT,
      element: <ContactPage />,
    },
    {
      path: ROUTES.PROFILE,
      element: (
        <ProtectedRoute>
          <ProfilePage />
        </ProtectedRoute>
      ),
    },
    {
      path: ROUTES.DASHBOARD,
      element: (
        <ProtectedRoute>
          <UserDashboardPage />
        </ProtectedRoute>
      ),
    },
    {
      path: ROUTES.NOTIFICATIONS,
      element: (
        <ProtectedRoute>
          <NotificationsPage />
        </ProtectedRoute>
      ),
    },
    {
      path: '*',
      element: <NotFoundPage />,
    },
  ],
}
