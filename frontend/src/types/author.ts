export interface PublicAuthorDto {
  id: string
  fullName: string
  avatarUrl: string | null
  bio: string | null
  publishedArticleCount: number
  primaryCompanyName: string | null
  primaryCompanyCode: string | null
}

export interface AuthorAffiliatedCompanyDto {
  id: string
  name: string
  code: string
  avatarUrl: string | null
  role: string
}

export interface PublicAuthorProfileDto {
  id: string
  fullName: string
  avatarUrl: string | null
  bio: string | null
  publishedArticleCount: number
  totalViews: number
  joinedAt: string
  companies: AuthorAffiliatedCompanyDto[]
}
