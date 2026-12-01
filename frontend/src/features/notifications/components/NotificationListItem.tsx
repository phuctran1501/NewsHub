import { Check, ExternalLink, Trash2 } from 'lucide-react'
import { Badge } from '@/components/common/Badge'
import {
  isSafeInternalUrl,
  NOTIFICATION_TYPE_LABELS,
  normalizeNotificationType,
  type NotificationItemDto,
} from '@/types/notification'
import { cn } from '@/utils/cn'
import { formatRelativeTime } from '@/utils/date'

interface NotificationListItemProps {
  item: NotificationItemDto
  compact?: boolean
  isMarkingRead?: boolean
  isDeleting?: boolean
  onOpen: (item: NotificationItemDto) => void
  onMarkRead: (id: string) => void
  onDelete: (id: string) => void
}

export function NotificationListItem({
  item,
  compact = false,
  isMarkingRead = false,
  isDeleting = false,
  onOpen,
  onMarkRead,
  onDelete,
}: NotificationListItemProps) {
  const normalizedType = normalizeNotificationType(item.type)
  const typeLabel = NOTIFICATION_TYPE_LABELS[normalizedType]
  const hasSafeLink = isSafeInternalUrl(item.targetUrl)

  return (
    <div
      className={cn(
        'group flex items-start gap-3 transition-colors',
        compact ? 'px-3.5 py-3' : 'px-5 py-4',
        !item.isRead
          ? 'bg-secondary-light/25 dark:bg-secondary/5'
          : 'bg-neutral-surface dark:bg-dark-surface',
        'hover:bg-neutral-bg/80 dark:hover:bg-dark-border/40',
      )}
    >
      <div className="mt-1.5 shrink-0" aria-hidden="true">
        <span
          className={cn(
            'block h-2 w-2 rounded-full',
            !item.isRead
              ? 'bg-primary dark:bg-secondary'
              : 'bg-neutral-border dark:bg-dark-border',
          )}
        />
      </div>

      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <Badge className="bg-primary text-white border-transparent dark:bg-secondary dark:text-dark-bg">
            {typeLabel}
          </Badge>
          <span className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
            {formatRelativeTime(item.createdAt)}
          </span>
        </div>

        <button
          type="button"
          onClick={() => onOpen(item)}
          className="mt-1.5 block w-full text-left focus-visible:outline-2 focus-visible:outline-primary rounded cursor-pointer"
        >
          <p
            className={cn(
              'text-sm leading-snug text-neutral-text-main dark:text-dark-text-main',
              !item.isRead ? 'font-semibold' : 'font-medium',
              compact && 'line-clamp-1',
            )}
          >
            {item.title}
          </p>
          <p
            className={cn(
              'mt-1 text-xs leading-relaxed text-neutral-text-muted dark:text-dark-text-muted',
              compact ? 'line-clamp-2' : 'whitespace-pre-line',
            )}
          >
            {item.message}
          </p>
        </button>

        <div className="mt-2.5 flex flex-wrap items-center justify-between gap-2">
          <div>
            {hasSafeLink && (
              <button
                type="button"
                onClick={() => onOpen(item)}
                className="inline-flex items-center gap-1 text-xs font-semibold text-primary dark:text-secondary hover:underline cursor-pointer"
              >
                <span>Xem chi tiết</span>
                <ExternalLink size={12} strokeWidth={1.75} aria-hidden="true" />
              </button>
            )}
          </div>

          <div className="flex items-center gap-1.5">
            {!item.isRead && (
              <button
                type="button"
                disabled={isMarkingRead}
                onClick={() => onMarkRead(item.id)}
                aria-label="Đánh dấu đã đọc"
                title="Đánh dấu đã đọc"
                className="inline-flex items-center gap-1 rounded-md border border-neutral-border dark:border-dark-border px-2 py-1 text-[11px] font-medium text-neutral-text-muted dark:text-dark-text-muted hover:border-primary hover:text-primary dark:hover:border-secondary dark:hover:text-secondary disabled:opacity-50 transition-colors cursor-pointer"
              >
                <Check size={12} strokeWidth={1.75} aria-hidden="true" />
                {!compact && <span>Đã đọc</span>}
              </button>
            )}
            <button
              type="button"
              disabled={isDeleting}
              onClick={() => onDelete(item.id)}
              aria-label="Xóa thông báo"
              title="Xóa thông báo"
              className="inline-flex items-center gap-1 rounded-md border border-neutral-border dark:border-dark-border px-2 py-1 text-[11px] font-medium text-neutral-text-muted dark:text-dark-text-muted hover:border-accent-crimson hover:text-accent-crimson disabled:opacity-50 transition-colors cursor-pointer"
            >
              <Trash2 size={12} strokeWidth={1.75} aria-hidden="true" />
              {!compact && <span>Xóa</span>}
            </button>
          </div>
        </div>
      </div>
    </div>
  )
}
