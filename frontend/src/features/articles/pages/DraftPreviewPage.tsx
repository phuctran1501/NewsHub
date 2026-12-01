import { Check, Copy, Link2 } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { Button } from '@/components/common/Button'
import { EmptyState } from '@/components/common/EmptyState'
import { Skeleton } from '@/components/common/Skeleton'
import { toast } from '@/components/ui/toastManager'
import { buildShortPreviewPath, ROUTES } from '@/routes/paths'
import { toAppClientError } from '@/services/apiClient'
import { articleService } from '@/services/articleService'
import { formatPublishedDate } from '@/utils/date'
import { ArticleAuthorBar } from '../components/ArticleAuthorBar'
import { ArticleRichContent } from '../components/ArticleRichContent'
import { ImageLightboxModal } from '../components/ImageLightboxModal'
import { useDraftPreview } from '../hooks/useArticleDetail'

async function copyTextToClipboard(text: string): Promise<boolean> {
  try {
    if (navigator.clipboard?.writeText) {
      await navigator.clipboard.writeText(text)
      return true
    }
  } catch {
    // Fallback below
  }

  try {
    const textarea = document.createElement('textarea')
    textarea.value = text
    textarea.setAttribute('readonly', '')
    textarea.style.position = 'fixed'
    textarea.style.opacity = '0'
    document.body.appendChild(textarea)
    textarea.select()
    const copied = document.execCommand('copy')
    textarea.remove()
    return copied
  } catch {
    return false
  }
}

export function DraftPreviewPage() {
  const { code } = useParams<{ code?: string }>()
  const [searchParams] = useSearchParams()
  const navigate = useNavigate()
  const queryToken = searchParams.get('token')
  const effectiveToken = code?.trim() || queryToken?.trim() || null

  const [lightboxImage, setLightboxImage] = useState<{ src: string; alt?: string } | null>(null)
  const [shortUrl, setShortUrl] = useState<string | null>(null)
  const [isShortening, setIsShortening] = useState(false)
  const [isCopied, setIsCopied] = useState(false)

  const { data: article, isLoading, isError, error } = useDraftPreview(effectiveToken)

  const resolvedShareUrl = code
    ? `${window.location.origin}${buildShortPreviewPath(code)}`
    : shortUrl

  // Chặn công cụ tìm kiếm lập chỉ mục & không rò rỉ token qua Referrer
  useEffect(() => {
    const robotsMeta = document.createElement('meta')
    robotsMeta.name = 'robots'
    robotsMeta.content = 'noindex, nofollow'

    const referrerMeta = document.createElement('meta')
    referrerMeta.name = 'referrer'
    referrerMeta.content = 'no-referrer'

    document.head.appendChild(robotsMeta)
    document.head.appendChild(referrerMeta)

    return () => {
      robotsMeta.remove()
      referrerMeta.remove()
    }
  }, [])

  useEffect(() => {
    if (!isCopied) return
    const timer = window.setTimeout(() => setIsCopied(false), 2000)
    return () => window.clearTimeout(timer)
  }, [isCopied])

  const handleShortenAndCopy = async () => {
    if (!effectiveToken || isShortening) return

    // Nếu đã có URL rút gọn sẵn (đang ở /p/:code hoặc đã rút gọn trước đó), copy ngay
    if (resolvedShareUrl) {
      const ok = await copyTextToClipboard(resolvedShareUrl)
      if (ok) {
        setIsCopied(true)
        toast.success('Đã sao chép liên kết')
      } else {
        toast.error('Không thể tự động sao chép', 'Vui lòng sao chép thủ công từ thanh địa chỉ.')
      }
      return
    }

    setIsShortening(true)
    try {
      const res = await articleService.shortenDraftPreviewUrl(effectiveToken)
      const targetUrl = res.shortPath
        ? `${window.location.origin}${res.shortPath}`
        : window.location.href

      if (res.shortPath) {
        setShortUrl(targetUrl)
        window.history.replaceState(null, '', res.shortPath)
      }

      const ok = await copyTextToClipboard(targetUrl)
      if (ok) {
        setIsCopied(true)
        toast.success('Đã sao chép liên kết')
      } else {
        toast.error('Không thể tự động sao chép', 'Vui lòng sao chép thủ công từ thanh địa chỉ.')
      }
    } catch (err) {
      const info = toAppClientError(err)
      toast.error('Không thể rút gọn liên kết', info.message)
    } finally {
      setIsShortening(false)
    }
  }

  if (!effectiveToken) {
    return (
      <div className="w-full px-4 py-16 sm:px-6 lg:px-10 xl:px-14">
        <div className="mx-auto max-w-2xl">
          <EmptyState
            title="Thiếu mã xác thực xem trước bản nháp"
            description="Đường dẫn xem thử không chứa mã token hợp lệ. Vui lòng tạo lại liên kết xem trước từ bàn làm việc nhà báo."
            actionLabel="Quay lại trang chủ"
            onAction={() => navigate(ROUTES.HOME)}
          />
        </div>
      </div>
    )
  }

  if (isLoading) {
    return (
      <div className="w-full bg-neutral-surface dark:bg-dark-surface py-10">
        <div className="mx-auto max-w-3xl px-4 sm:px-6 space-y-6">
          <Skeleton className="h-10 w-full" />
          <Skeleton className="h-14 w-full rounded-xl" />
          <Skeleton className="aspect-video w-full rounded-xl" />
          <div className="space-y-3">
            <Skeleton className="h-4 w-full" />
            <Skeleton className="h-4 w-5/6" />
            <Skeleton className="h-4 w-4/5" />
          </div>
        </div>
      </div>
    )
  }

  if (isError || !article) {
    const info = toAppClientError(error)
    return (
      <div className="w-full px-4 py-16 sm:px-6 lg:px-10 xl:px-14">
        <div className="mx-auto max-w-2xl">
          <EmptyState
            title="Liên kết xem trước không hợp lệ hoặc đã hết hạn"
            description={
              info.message ||
              'Liên kết xem thử bản nháp chỉ có hiệu lực tối đa 2 giờ kể từ thời điểm tạo.'
            }
            actionLabel="Quay lại trang chủ"
            onAction={() => navigate(ROUTES.HOME)}
          />
        </div>
      </div>
    )
  }

  return (
    <div className="w-full">
      {/* Internal Draft Preview Warning Banner */}
      <div
        role="status"
        className="w-full border-b border-amber-500/40 bg-amber-50 dark:bg-amber-950/40"
      >
        <div className="flex w-full flex-wrap items-center justify-between gap-3 px-4 py-3 sm:px-6 lg:px-10 xl:px-14 text-xs">
          <div className="flex flex-wrap items-center gap-2.5 text-amber-900 dark:text-amber-200">
            <span className="rounded-full bg-amber-600 px-2.5 py-0.5 text-[10px] font-bold uppercase tracking-wider text-white">
              {article.status}
            </span>
            <span className="font-semibold">
              Chế độ xem trước nội bộ · Giới hạn 2 giờ
            </span>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            {resolvedShareUrl && (
              <span className="hidden sm:inline-block rounded-lg border border-amber-500/35 bg-white/80 dark:bg-dark-surface/80 px-2.5 py-1.5 font-mono text-[11px] text-neutral-text-main dark:text-dark-text-main">
                {resolvedShareUrl}
              </span>
            )}

            <Button
              type="button"
              variant="primary"
              size="sm"
              isLoading={isShortening}
              onClick={() => void handleShortenAndCopy()}
            >
              {isCopied ? (
                <>
                  <Check size={14} strokeWidth={1.75} aria-hidden="true" />
                  <span>Đã sao chép</span>
                </>
              ) : resolvedShareUrl ? (
                <>
                  <Copy size={14} strokeWidth={1.75} aria-hidden="true" />
                  <span>Sao chép link rút gọn</span>
                </>
              ) : (
                <>
                  <Link2 size={14} strokeWidth={1.75} aria-hidden="true" />
                  <span>Rút gọn & Sao chép link</span>
                </>
              )}
            </Button>
          </div>
        </div>
      </div>

      <div className="w-full bg-neutral-surface dark:bg-dark-surface py-8 lg:py-12">
        <article className="mx-auto max-w-3xl px-4 sm:px-6 space-y-6">
          <div className="flex flex-wrap items-center gap-2 text-xs text-neutral-text-muted dark:text-dark-text-muted tabular-nums">
            {article.categories.map((cat) => (
              <span
                key={cat.id}
                className="rounded-full bg-secondary-light dark:bg-secondary/15 px-2.5 py-0.5 font-semibold text-primary dark:text-secondary"
              >
                {cat.name}
              </span>
            ))}
            <span>{article.readingTimeMinutes} phút đọc</span>
            <span aria-hidden="true">•</span>
            <span>Tạo lúc {formatPublishedDate(article.createdAt)}</span>
          </div>

          <h1 className="text-3xl sm:text-4xl font-extrabold tracking-tight leading-[1.2] text-neutral-text-main dark:text-dark-text-main">
            {article.title}
          </h1>

          <ArticleAuthorBar
            article={article}
            isBookmarked={false}
            isBookmarkPending={false}
            onToggleBookmark={() => {}}
            onOpenReport={() => {}}
            isPreviewMode
          />

          {article.coverImage?.url && (
            <figure className="space-y-2">
              <button
                type="button"
                onClick={() =>
                  setLightboxImage({
                    src: article.coverImage!.url,
                    alt: article.title,
                  })
                }
                className="block w-full overflow-hidden rounded-xl border border-neutral-border dark:border-dark-border cursor-zoom-in"
              >
                <img
                  src={article.coverImage.url}
                  alt={article.title}
                  className="aspect-video w-full object-cover"
                />
              </button>
            </figure>
          )}

          <ArticleRichContent
            html={article.contentHtml}
            onImageClick={(src, alt) => setLightboxImage({ src, alt })}
          />

          {article.tags && article.tags.length > 0 && (
            <div className="flex flex-wrap items-center gap-2 border-t border-neutral-border dark:border-dark-border pt-5">
              <span className="text-xs font-semibold text-neutral-text-muted dark:text-dark-text-muted mr-1">
                Thẻ sự kiện:
              </span>
              {article.tags.map((tag) => (
                <span
                  key={tag.id}
                  className="inline-flex items-center rounded-full border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-3 py-1 text-xs font-medium text-neutral-text-main dark:text-dark-text-main"
                >
                  #{tag.name}
                </span>
              ))}
            </div>
          )}
        </article>
      </div>

      <ImageLightboxModal image={lightboxImage} onClose={() => setLightboxImage(null)} />
    </div>
  )
}
