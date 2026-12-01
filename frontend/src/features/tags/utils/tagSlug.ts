const MAX_TAG_NAME_LENGTH = 50
const MAX_TAG_SLUG_LENGTH = 60

/**
 * Chuẩn hóa chuỗi người dùng/AI nhập cho thẻ dòng sự kiện:
 * bỏ tiền tố #, gộp khoảng trắng thừa và giới hạn 50 ký tự.
 */
export function normalizeTagInput(raw: string): string {
  const cleaned = raw.trim().replace(/^#+/, '').trim().replace(/\s+/g, ' ')
  if (cleaned.length > MAX_TAG_NAME_LENGTH) {
    return cleaned.slice(0, MAX_TAG_NAME_LENGTH).trim()
  }
  return cleaned
}

/**
 * Chuyển đổi tên thẻ tiếng Việt có dấu sang SEO slug khớp 1-1 với SlugHelper.cs ở Backend.
 * Ví dụ: "#Bão số 3" -> "bao-so-3", "#AFFCup 2026" -> "affcup-2026".
 */
export function toTagSlug(raw: string, maxLength = MAX_TAG_SLUG_LENGTH): string {
  const normalized = normalizeTagInput(raw)
  if (!normalized) return ''

  const ascii = normalized
    .replace(/đ/g, 'd')
    .replace(/Đ/g, 'd')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()

  let slug = ascii
    .replace(/[^a-z0-9\s-]/g, '-')
    .replace(/[\s-]+/g, '-')
    .replace(/^-+|-+$/g, '')

  if (slug.length > maxLength) {
    slug = slug.slice(0, maxLength).replace(/-+$/g, '')
  }

  return slug
}
