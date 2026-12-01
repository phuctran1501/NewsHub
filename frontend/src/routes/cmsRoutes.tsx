import type { RouteObject } from 'react-router-dom'
import { CmsLayout } from '@/components/layout/CmsLayout'
import {
  AdminPortalLayout,
  ArticleReportModerationPage,
  CategoryManagementPage,
  CompanyApprovalPage,
  ContactManagementPage,
  LazyAdminAnalyticsPage,
  UserManagementPage,
} from '@/features/admin'
import { CompanyMembersPage, EditorialReviewDashboardPage } from '@/features/company-owner'
import { CompanyHubPage, MyArticlesPage } from '@/features/journalist'
import { LazyArticleEditorPage } from '@/features/journalist/pages/LazyArticleEditorPage'
import { CmsScaffoldPage } from '@/pages/CmsScaffoldPage'
import { CmsIndexRoute } from './CmsIndexRoute'
import { ROUTES } from './paths'
import { ProtectedRoute } from './ProtectedRoute'

export const cmsRoutes: RouteObject = {
  path: ROUTES.CMS.ROOT,
  element: (
    <ProtectedRoute allowedRoles={['Journalist', 'Admin']}>
      <CmsLayout />
    </ProtectedRoute>
  ),
  children: [
    {
      index: true,
      element: <CmsIndexRoute />,
    },
    {
      path: 'articles',
      element: <MyArticlesPage />,
    },
    {
      path: 'editor',
      element: <LazyArticleEditorPage />,
    },
    {
      path: 'editor/:id',
      element: <LazyArticleEditorPage />,
    },
    {
      path: 'companies',
      element: (
        <ProtectedRoute allowedRoles={['Journalist']}>
          <CompanyHubPage />
        </ProtectedRoute>
      ),
    },
    {
      path: 'companies/:id/members',
      element: (
        <ProtectedRoute allowedRoles={['Journalist']}>
          <CompanyMembersPage />
        </ProtectedRoute>
      ),
    },
    {
      path: 'review',
      element: (
        <ProtectedRoute allowedRoles={['Journalist']}>
          <EditorialReviewDashboardPage />
        </ProtectedRoute>
      ),
    },
    {
      path: 'admin',
      element: (
        <ProtectedRoute allowedRoles={['Admin']}>
          <AdminPortalLayout />
        </ProtectedRoute>
      ),
      children: [
        {
          index: true,
          element: <LazyAdminAnalyticsPage />,
        },
        {
          path: 'categories',
          element: <CategoryManagementPage />,
        },
        {
          path: 'companies',
          element: <CompanyApprovalPage />,
        },
        {
          path: 'users',
          element: <UserManagementPage />,
        },
        {
          path: 'reports',
          element: <ArticleReportModerationPage />,
        },
        {
          path: 'contacts',
          element: <ContactManagementPage />,
        },
      ],
    },
    {
      path: '*',
      element: <CmsScaffoldPage />,
    },
  ],
}
