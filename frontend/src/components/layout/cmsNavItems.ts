import {
  BarChart3,
  Building2,
  CheckSquare,
  FileText,
  Flag,
  LayoutDashboard,
  Mail,
  PenLine,
  Tag,
  Users,
  type LucideIcon,
} from 'lucide-react'
import { ROUTES } from '@/routes/paths'
import type { UserRoleName } from '@/types/auth'

export type CmsNavBadgeKey = 'pendingCompanies' | 'pendingReports' | 'pendingContacts'

export interface CmsNavItem {
  label: string
  to: string
  end: boolean
  icon: LucideIcon
  group: 'primary' | 'secondary'
  badgeKey?: CmsNavBadgeKey
}

const JOURNALIST_NAV_ITEMS: ReadonlyArray<CmsNavItem> = [
  { label: 'Tổng quan', to: ROUTES.CMS.ROOT, end: true, icon: LayoutDashboard, group: 'primary' },
  { label: 'Bài viết của tôi', to: ROUTES.CMS.ARTICLES, end: false, icon: FileText, group: 'primary' },
  { label: 'Soạn bài mới', to: ROUTES.CMS.EDITOR, end: false, icon: PenLine, group: 'primary' },
  { label: 'Kết nối Tòa soạn', to: ROUTES.CMS.COMPANIES, end: false, icon: Building2, group: 'primary' },
  { label: 'Duyệt bài Tòa soạn', to: ROUTES.CMS.REVIEW, end: false, icon: CheckSquare, group: 'primary' },
]

const ADMIN_NAV_ITEMS: ReadonlyArray<CmsNavItem> = [
  {
    label: 'Tổng quan hệ thống',
    to: ROUTES.CMS.ADMIN,
    end: true,
    icon: BarChart3,
    group: 'primary',
  },
  {
    label: 'Quản lý Chuyên mục',
    to: ROUTES.CMS.ADMIN_CATEGORIES,
    end: false,
    icon: Tag,
    group: 'primary',
  },
  {
    label: 'Duyệt Tòa soạn',
    to: ROUTES.CMS.ADMIN_COMPANIES,
    end: false,
    icon: Building2,
    group: 'primary',
    badgeKey: 'pendingCompanies',
  },
  {
    label: 'Quản lý Người dùng',
    to: ROUTES.CMS.ADMIN_USERS,
    end: false,
    icon: Users,
    group: 'primary',
  },
  {
    label: 'Báo cáo vi phạm',
    to: ROUTES.CMS.ADMIN_REPORTS,
    end: false,
    icon: Flag,
    group: 'primary',
    badgeKey: 'pendingReports',
  },
  {
    label: 'Hộp thư Liên hệ',
    to: ROUTES.CMS.ADMIN_CONTACTS,
    end: false,
    icon: Mail,
    group: 'primary',
    badgeKey: 'pendingContacts',
  },
  {
    label: 'Bài viết của tôi',
    to: ROUTES.CMS.ARTICLES,
    end: false,
    icon: FileText,
    group: 'secondary',
  },
  {
    label: 'Soạn bài mới',
    to: ROUTES.CMS.EDITOR,
    end: false,
    icon: PenLine,
    group: 'secondary',
  },
]

export function getVisibleCmsNavItems(roleName: UserRoleName | null): ReadonlyArray<CmsNavItem> {
  if (roleName === 'Admin') {
    return ADMIN_NAV_ITEMS
  }
  return JOURNALIST_NAV_ITEMS
}
