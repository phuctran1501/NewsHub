import { Navigate } from 'react-router-dom'
import { JournalistOverviewPage } from '@/features/journalist'
import { useAuth } from '@/hooks/useAuth'
import { ROUTES } from './paths'

export function CmsIndexRoute() {
  const { roleName } = useAuth()
  if (roleName === 'Admin') {
    return <Navigate to={ROUTES.CMS.ADMIN} replace />
  }
  return <JournalistOverviewPage />
}
