export interface CategoryGroupDefinition {
  key: string
  title: string
  slugs: readonly string[]
}

export const CATEGORY_GROUPS: readonly CategoryGroupDefinition[] = [
  {
    key: 'thoi-su-xa-hoi',
    title: 'Thời sự & Xã hội',
    slugs: [
      'thoi-su',
      'the-gioi',
      'phap-luat',
      'moi-truong',
      'ban-doc',
      'chinh-tri',
      'giao-thong',
      'quoc-phong',
    ],
  },
  {
    key: 'kinh-te-cong-nghe',
    title: 'Kinh tế & Công nghệ',
    slugs: [
      'kinh-te',
      'kinh-doanh',
      'nha-dat',
      'khoi-nghiep',
      'nong-nghiep',
      'cong-nghe',
      'khoa-hoc',
      'xe',
      'chung-khoan',
      'tai-chinh-ngan-hang',
      'chuyen-doi-so',
    ],
  },
  {
    key: 'doi-song-tri-thuc',
    title: 'Đời sống & Tri thức',
    slugs: [
      'giao-duc',
      'suc-khoe',
      'doi-song',
      'nhip-song-tre',
      'du-lich',
      'am-thuc',
      'gia-dinh',
      'tam-ly-ky-nang',
    ],
  },
  {
    key: 'van-hoa-the-thao',
    title: 'Văn hóa & Thể thao',
    slugs: [
      'van-hoa',
      'sach-tri-thuc',
      'giai-tri',
      'the-thao',
      'dien-anh',
      'am-nhac',
      'bong-da',
    ],
  },
] as const

export function normalizeVietnameseText(input: string): string {
  return input
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd')
    .replace(/Đ/g, 'D')
    .toLowerCase()
    .trim()
}
