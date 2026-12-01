import type { ApiResponse } from '@/types/api'
import type { CategoryResponseDto } from '@/types/category'
import { apiClient, unwrapData } from './apiClient'

export interface CreateCategoryPayload {
  name: string
  description?: string | null
  groupKey?: string | null
}

export interface UpdateCategoryPayload {
  name?: string | null
  description?: string | null
  groupKey?: string | null
}

export const categoryService = {
  async getCategories(signal?: AbortSignal): Promise<CategoryResponseDto[]> {
    return unwrapData(
      apiClient.get<ApiResponse<CategoryResponseDto[]>>('/api/v1/categories', { signal }),
    )
  },

  async getCategoryBySlug(slug: string, signal?: AbortSignal): Promise<CategoryResponseDto> {
    return unwrapData(
      apiClient.get<ApiResponse<CategoryResponseDto>>(
        `/api/v1/categories/${encodeURIComponent(slug)}`,
        { signal },
      ),
    )
  },

  async createCategory(payload: CreateCategoryPayload): Promise<CategoryResponseDto> {
    return unwrapData(
      apiClient.post<ApiResponse<CategoryResponseDto>>('/api/v1/categories', {
        name: payload.name.trim(),
        description: payload.description?.trim() || null,
        groupKey: payload.groupKey?.trim() || null,
      }),
    )
  },

  async updateCategory(
    id: string,
    payload: UpdateCategoryPayload,
  ): Promise<CategoryResponseDto> {
    return unwrapData(
      apiClient.patch<ApiResponse<CategoryResponseDto>>(
        `/api/v1/categories/${encodeURIComponent(id)}`,
        {
          name: payload.name?.trim() || null,
          description: payload.description?.trim() ?? null,
          groupKey: payload.groupKey?.trim() || null,
        },
      ),
    )
  },

  async deleteCategory(id: string): Promise<{ message: string }> {
    return unwrapData(
      apiClient.delete<ApiResponse<{ message: string }>>(
        `/api/v1/categories/${encodeURIComponent(id)}`,
      ),
    )
  },
}
