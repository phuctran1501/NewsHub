/**
 * Chuẩn hóa chuỗi tiếng Việt về dạng chữ thường không dấu để tìm kiếm/lọc linh hoạt.
 */
export function normalizeVietnameseText(input: string): string {
  return input
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd')
    .replace(/Đ/g, 'd')
    .toLowerCase()
    .trim()
}
