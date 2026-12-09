export type SearchMode = 'ai' | 'keyword'

export type SearchTab = 'articles' | 'categories' | 'authors' | 'companies'

export interface SemanticSearchResultDto {
  articleId: string
  title: string
  slug: string
  similarityScore: number
  publishedAt: string | null
}

export interface DiscoverCategoryItemDto {
  id: string
  name: string
  slug: string
  description: string | null
  groupKey: string | null
}

export interface DiscoverAuthorItemDto {
  id: string
  fullName: string
  avatarUrl: string | null
  bio: string | null
  publishedArticleCount: number
}

export interface DiscoverCompanyItemDto {
  id: string
  name: string
  code: string
  avatarUrl: string | null
  publishedArticleCount: number
}

export interface DiscoverEntitiesDto {
  categories: DiscoverCategoryItemDto[]
  authors: DiscoverAuthorItemDto[]
  companies: DiscoverCompanyItemDto[]
}
