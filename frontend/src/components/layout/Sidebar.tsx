import { PanelLeftClose, PanelLeftOpen } from 'lucide-react'
import { NavLink, useNavigate } from 'react-router-dom'
import { Button } from '@/components/common/Button'
import { Logo } from '@/components/common/Logo'
import { UserAvatar } from '@/components/common/UserAvatar'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { useAuth } from '@/hooks/useAuth'
import { ROUTES } from '@/routes/paths'
import { cn } from '@/utils/cn'
import { getVisibleCmsNavItems, type CmsNavBadgeKey } from './cmsNavItems'

interface SidebarProps {
  isCollapsed: boolean
  onToggleCollapse: () => void
  badgeCounts?: Partial<Record<CmsNavBadgeKey, number>>
}

export function Sidebar({ isCollapsed, onToggleCollapse, badgeCounts }: SidebarProps) {
  const { user, roleName, logout } = useAuth()
  const navigate = useNavigate()
  const navItems = getVisibleCmsNavItems(roleName)
  const primaryItems = navItems.filter((item) => item.group === 'primary')
  const secondaryItems = navItems.filter((item) => item.group === 'secondary')

  async function handleLogout() {
    await logout()
    navigate(ROUTES.AUTH.LOGIN, { replace: true })
  }

  return (
    <aside
      aria-label="Thanh điều hướng bàn làm việc"
      className={cn(
        'hidden md:flex sticky top-0 h-screen flex-col justify-between border-r border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface shrink-0 transition-[width] duration-200 ease-out overflow-hidden',
        isCollapsed ? 'w-17' : 'w-64',
      )}
    >
      <div className="p-3.5 space-y-5 overflow-y-auto">
        <div
          className={cn(
            'flex items-center',
            isCollapsed ? 'justify-center' : 'justify-between px-1.5',
          )}
        >
          <NavLink to={ROUTES.HOME} aria-label="Về trang chủ NewsHub">
            <Logo variant={isCollapsed ? 'mark' : 'horizontal'} size="sm" />
          </NavLink>

          {!isCollapsed && (
            <button
              type="button"
              onClick={onToggleCollapse}
              aria-label="Thu gọn thanh bên"
              className="p-1.5 rounded-lg text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main hover:bg-neutral-bg dark:hover:bg-dark-border/50 transition-colors cursor-pointer"
            >
              <PanelLeftClose size={16} strokeWidth={1.75} />
            </button>
          )}
        </div>

        {isCollapsed ? (
          <div className="flex justify-center">
            <Tooltip>
              <TooltipTrigger asChild>
                <button
                  type="button"
                  onClick={onToggleCollapse}
                  aria-label="Mở rộng thanh bên"
                  className="inline-flex items-center justify-center w-9 h-9 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main hover:border-primary dark:hover:border-secondary transition-colors cursor-pointer"
                >
                  <PanelLeftOpen size={16} strokeWidth={1.75} />
                </button>
              </TooltipTrigger>
              <TooltipContent side="right">Mở rộng thanh bên</TooltipContent>
            </Tooltip>
          </div>
        ) : (
          <nav className="space-y-4">
            <div className="space-y-1">
              {primaryItems.map((item) => {
                const IconComponent = item.icon
                const count = item.badgeKey ? (badgeCounts?.[item.badgeKey] ?? 0) : 0

                return (
                  <NavLink
                    key={item.to}
                    to={item.to}
                    end={item.end}
                    className={({ isActive }) =>
                      cn(
                        'flex items-center justify-between gap-2 px-3 py-2.5 rounded-[10px] text-xs transition-colors duration-150',
                        isActive
                          ? 'bg-sidebar-active dark:bg-dark-border font-semibold text-primary dark:text-secondary'
                          : 'font-medium text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main hover:bg-neutral-bg dark:hover:bg-dark-border/50',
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
                      className={({ isActive }) =>
                        cn(
                          'flex items-center gap-3 px-3 py-2.5 rounded-[10px] text-xs transition-colors duration-150',
                          isActive
                            ? 'bg-sidebar-active dark:bg-dark-border font-semibold text-primary dark:text-secondary'
                            : 'font-medium text-neutral-text-muted dark:text-dark-text-muted hover:text-neutral-text-main dark:hover:text-dark-text-main hover:bg-neutral-bg dark:hover:bg-dark-border/50',
                        )
                      }
                    >
                      <IconComponent size={16} strokeWidth={1.75} className="shrink-0" />
                      <span className="truncate">{item.label}</span>
                    </NavLink>
                  )
                })}
              </div>
            )}
          </nav>
        )}
      </div>

      <div className="p-3.5 border-t border-neutral-border dark:border-dark-border space-y-2">
        <NavLink
          to={ROUTES.PROFILE}
          title="Hồ sơ cá nhân"
          className={cn(
            'flex items-center rounded-[10px] py-1.5 text-xs hover:bg-neutral-bg dark:hover:bg-dark-border/50 transition-colors',
            isCollapsed ? 'justify-center' : 'gap-2.5 px-1.5',
          )}
        >
          <UserAvatar fullName={user?.fullName} avatarUrl={user?.avatarUrl} size="sm" />
          {!isCollapsed && (
            <div className="min-w-0">
              <p className="font-semibold text-neutral-text-main dark:text-dark-text-main truncate">
                {user ? user.fullName : 'Chế độ xem khung CMS'}
              </p>
              <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted truncate">
                {roleName ?? 'Chưa đăng nhập'}
              </p>
            </div>
          )}
        </NavLink>

        {!isCollapsed && user && (
          <Button
            type="button"
            variant="danger"
            size="sm"
            fullWidth
            onClick={() => void handleLogout()}
          >
            Đăng xuất
          </Button>
        )}
      </div>
    </aside>
  )
}
