import DOMPurify from 'dompurify'
import { useMemo, type MouseEvent } from 'react'

interface ArticleRichContentProps {
  html: string
  onImageClick: (src: string, alt?: string) => void
}

const ALLOWED_INLINE_STYLE_PROPERTIES = new Set([
  'color',
  'font-size',
  'font-family',
  'text-align',
])

function filterSafeInlineStyles(rawHtml: string): string {
  return rawHtml.replace(/\sstyle=(["'])(.*?)\1/gi, (_match, _quote: string, declarations: string) => {
    const safeParts: string[] = []

    for (const part of declarations.split(';')) {
      const colonIdx = part.indexOf(':')
      if (colonIdx === -1) continue

      const prop = part.slice(0, colonIdx).trim().toLowerCase()
      const val = part.slice(colonIdx + 1).trim()

      if (!ALLOWED_INLINE_STYLE_PROPERTIES.has(prop) || !val) continue
      if (/url\s*\(|expression\s*\(|javascript:|@import/i.test(val)) continue

      safeParts.push(`${prop}: ${val}`)
    }

    return safeParts.length > 0 ? ` style="${safeParts.join('; ')}"` : ''
  })
}

export function ArticleRichContent({ html, onImageClick }: ArticleRichContentProps) {
  const sanitizedHtml = useMemo(() => {
    const clean = DOMPurify.sanitize(html, {
      USE_PROFILES: { html: true },
      FORBID_TAGS: ['script', 'style', 'iframe', 'object', 'embed', 'form'],
      FORBID_ATTR: ['onerror', 'onload', 'onclick', 'onmouseover'],
      ADD_ATTR: ['target', 'rel', 'width', 'height', 'data-list-style'],
    })

    const withSafeStyles = filterSafeInlineStyles(clean)

    // Chuẩn hóa rel an toàn cho các liên kết ngoài mở tab mới
    return withSafeStyles.replace(
      /<a\s+([^>]*target=["']_blank["'][^>]*)>/gi,
      (match) => (match.includes('rel=') ? match : match.replace('>', ' rel="noopener noreferrer">')),
    )
  }, [html])

  function handleContentClick(event: MouseEvent<HTMLDivElement>) {
    const target = event.target as HTMLElement | null
    if (target && target.tagName === 'IMG') {
      const img = target as HTMLImageElement
      if (img.src) {
        onImageClick(img.src, img.alt || undefined)
      }
    }
  }

  return (
    <div
      onClick={handleContentClick}
      className="nh-article-prose text-neutral-text-main dark:text-dark-text-main"
      dangerouslySetInnerHTML={{ __html: sanitizedHtml }}
    />
  )
}
