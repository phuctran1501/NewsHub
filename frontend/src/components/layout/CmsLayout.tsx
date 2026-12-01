import { useQuery } from '@tanstack/react-query'
import { Bell, Menu } from 'lucide-react'
import { useState } from 'react'
import { NavLink, Outlet, ScrollRestoration, useLocation, useNavigate } from 'react-router-dom'
import { Button } from '@/components/common/Button'
import { Logo } from '@/components/common/Logo'
import { PageTransition } from '@/components/common/PageTransition'
import { ThemeToggle } from '@/components/common/ThemeToggle'
import { UserAvatar } from '@/components/common/UserAvatar'
import { Sheet, SheetContent, SheetDescription, SheetTitle } from '@/components/ui/sheet'
import { useAuth } from '@/hooks/useAuth'
import { queryKeys } from '@/lib/queryKeys'
import { ROUTES } from '@/routes/paths'
import { adminService } from '@/services/adminService'
import { cn } from '@/utils/cn'
import { getVisibleCmsNavItems, type CmsNavBadgeKey } from './cmsNavItems'
import { Sidebar } from './Sidebar'

export function CmsLayout() {
  const navigate = useNavigate()
  const location = useLocation()
  const { user, roleName, logout } = useAuth()
  const [isCollapsed, setIsCollapsed] = useState(false)
  const [isMobileDrawerOpen, setIsMobileDrawerOpen] = useState(false)

  const isAdmin = roleName === 'Admin'
  const navItems = getVisibleCmsNavItems(roleName)
  const primaryItems = navItems.filter((item) => item.group === 'primary')
  const secondaryItems = navItems.filter((item) => item.group === 'secondary')
  const isAdminRoute = location.pathname.startsWith(ROUTES.CMS.ADMIN)

  const pendingCompaniesCountQuery = useQuery({
    queryKey: queryKeys.admin.pendingCompanies(1, 1),
    queryFn: () => adminService.getPendingCompanies(1, 1),
    enabled: isAdmin,
    staleTime: 60_000,
  })

  const pendingReportsCountQuery = useQuery({
    queryKey: queryKeys.admin.reports({ pageNumber: 1, pageSize: 1, status: 'Pending' }),
    queryFn: () => adminService.getArticleReports({ pageNumber: 1, pageSize: 1, status: 'Pending' }),
    enabled: isAdmin,
    staleTime: 60_000,
  })

  const pendingContactsCountQuery = useQuery({
    queryKey: queryKeys.admin.contacts({ pageNumber: 1, pageSize: 1, status: 'Pending' }),
    queryFn: () => adminService.getContactMessages({ pageNumber: 1, pageSize: 1, status: 'Pending' }),
    enabled: isAdmin,
    staleTime: 60_000,
  })

  const badgeCounts: Partial<Record<CmsNavBadgeKey, number>> = isAdmin
    ? {
        pendingCompanies: pendingCompaniesCountQuery.data?.meta.totalCount ?? 0,
        pendingReports: pendingReportsCountQuery.data?.meta.totalCount ?? 0,
        pendingContacts: pendingContactsCountQuery.data?.meta.totalCount ?? 0,
      }
    : {}

  return (
    <div className="min-h-screen flex bg-neutral-bg dark:bg-dark-bg text-neutral-text-main dark:text-dark-text-main">
      <ScrollRestoration />
      <Sidebar
        isCollapsed={isCollapsed}
        onToggleCollapse={() => setIsCollapsed((prev) => !prev)}
        badgeCounts={badgeCounts}
      />

      <Sheet open={isMobileDrawerOpen} onOpenChange={setIsMobileDrawerOpen}>
        <SheetContent side="left" className="space-y-6">
          <SheetTitle className="sr-only">Điều hướng Bàn làm việc Tòa soạn</SheetTitle>
          <SheetDescription className="sr-only">
            Chọn phân mục quản trị bài viết hoặc hệ thống.
          </SheetDescription>

          <Logo variant="horizontal" size="sm" />

          <nav className="space-y-4 text-xs font-medium">
            <div className="space-y-1">
              {primaryItems.map((item) => {
                const IconComponent = item.icon
                const count = item.badgeKey ? (badgeCounts[item.badgeKey] ?? 0) : 0
                return (
                  <NavLink
                    key={item.to}
                    to={item.to}
                    end={item.end}
                    onClick={() => setIsMobileDrawerOpen(false)}
                    className={({ isActive }) =>
                      cn(
                        'flex items-center justify-between gap-2 px-3 py-2.5 rounded-[10px] transition-colors',
                        isActive
                          ? 'bg-sidebar-active dark:bg-dark-border font-semibold text-primary dark:text-secondary'
                          : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
                      )
                    }
                  >
                    <span className="flex items-center gap-3 min-w-0">
                      <IconComponent size={16} strokeWidth={1.75} className="shrink-0" />
                      <span className="truncate">{item.label}</span>
                    </span>
                    {count > 0 && (
                      <span className="inline-flex min-w-5 items-center justify-center rounded-full bg-secondary px-1.5 py-0.5 text-[11px] font-semibold tabular-nums text-primary shrink-0">
                        {count}
                      </span>
                    )}
                  </NavLink>
                )
              })}
            </div>

            {secondaryItems.length > 0 && (
              <div className="pt-3 border-t border-neutral-border dark:border-dark-border space-y-1">
                {secondaryItems.map((item) => {
                  const IconComponent = item.icon
                  return (
                    <NavLink
                      key={item.to}
                      to={item.to}
                      end={item.end}
                      onClick={() => setIsMobileDrawerOpen(false)}
                      className={({ isActive }) =>
                        cn(
                          'flex items-center gap-3 px-3 py-2.5 rounded-[10px] transition-colors',
                          isActive
                            ? 'bg-sidebar-active dark:bg-dark-border font-semibold text-primary dark:text-secondary'
                            : 'text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main',
                        )
                      }
                    >
                      <IconComponent size={16} strokeWidth={1.75} className="shrink-0" />
                      <span>{item.label}</span>
                    </NavLink>
                  )
                })}
              </div>
            )}
          </nav>

          {user && (
            <div className="mt-auto border-t border-neutral-border dark:border-dark-border pt-4 space-y-2">
              <NavLink
                to={ROUTES.PROFILE}
                onClick={() => setIsMobileDrawerOpen(false)}
                className="flex items-center gap-2.5 rounded-[10px] px-2 py-2 text-xs hover:bg-neutral-bg dark:hover:bg-dark-border/50 transition-colors"
              >
                <UserAvatar fullName={user.fullName} avatarUrl={user.avatarUrl} size="sm" />
                <div className="min-w-0">
                  <p className="truncate font-semibold text-neutral-text-main dark:text-dark-text-main">
                    {user.fullName}
                  </p>
                  <p className="truncate text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                    Hồ sơ cá nhân
                  </p>
                </div>
              </NavLink>
              <Button
                type="button"
                variant="danger"
                size="sm"
                fullWidth
                onClick={() => {
                  setIsMobileDrawerOpen(false)
                  void logout()
                }}
              >
                Đăng xuất
              </Button>
            </div>
          )}
        </SheetContent>
      </Sheet>

      <div className="flex-1 flex flex-col min-w-0">
        <header className="sticky top-0 z-30 h-16 border-b border-neutral-border dark:border-dark-border bg-neutral-surface/95 dark:bg-dark-surface/95 backdrop-blur-md px-6 flex items-center justify-between gap-4">
          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={() => setIsMobileDrawerOpen(true)}
              aria-label="Mở menu điều hướng"
              className="inline-flex md:hidden items-center justify-center w-9 h-9 rounded-[10px] border border-neutral-border dark:border-dark-border text-neutral-text-muted dark:text-dark-text-muted"
            >
              <Menu size={16} strokeWidth={1.75} />
            </button>

            <h1 className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              {isAdminRoute ? 'Cổng Quản trị Hệ thống' : 'Bàn làm việc Tòa soạn'}
            </h1>
          </div>

          <div className="flex items-center gap-2.5">
            <Button variant="primary" size="sm" onClick={() => navigate(ROUTES.CMS.EDITOR)}>
              Viết bài mới
            </Button>
            <ThemeToggle />
            <button
              type="button"
              onClick={() => navigate(ROUTES.NOTIFICATIONS)}
              aria-label="Thông báo"
              className="inline-flex items-center justify-center w-9 h-9 rounded-[10px] border border-neutral-border dark:border-dark-border text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main transition-colors cursor-pointer"
            >
              <Bell size={16} strokeWidth={1.75} />
            </button>
          </div>
        </header>

        <main className="flex-1 p-6 lg:p-8 mx-auto w-full max-w-7xl">
          <PageTransition>
            <Outlet />
          </PageTransition>
        </main>
      </div>
    </div>
  )
}
