export interface ReadingHistoryItemDto {
  historyId: string
  articleId: string
  title: string
  slug: string
  coverImageUrl: string | null
  readAt: string
}
