import type { ArticleSortBy } from './article'

export interface TagSummaryDto {
  id: string
  name: string
  slug: string
}

export interface TagDetailDto {
  id: string
  name: string
  slug: string
  usageCount: number
  publishedArticleCount: number
}

export interface TrendingTagDto {
  id: string
  name: string
  slug: string
  usageCount: number
  recentArticleCount: number
}

export interface TagArticlesQueryParams {
  pageNumber?: number
  pageSize?: number
  sortBy?: ArticleSortBy
}
