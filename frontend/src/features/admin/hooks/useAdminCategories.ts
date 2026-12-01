import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from '@/components/ui/toastManager'
import { queryKeys } from '@/lib/queryKeys'
import { toAppClientError } from '@/services/apiClient'
import {
  categoryService,
  type CreateCategoryPayload,
  type UpdateCategoryPayload,
} from '@/services/categoryService'

export function useAdminCategoriesQuery() {
  return useQuery({
    queryKey: queryKeys.categories.all(),
    queryFn: ({ signal }) => categoryService.getCategories(signal),
    staleTime: 60_000,
  })
}

export function useCreateCategoryMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (payload: CreateCategoryPayload) => categoryService.createCategory(payload),
    onSuccess: (created) => {
      toast.success('Đã tạo chuyên mục mới', `Chuyên mục "${created.name}" đã sẵn sàng sử dụng.`)
      void queryClient.invalidateQueries({ queryKey: queryKeys.categories.all() })
      void queryClient.invalidateQueries({ queryKey: queryKeys.admin.analytics() })
    },
    onError: (error) => {
      toast.error('Không thể tạo chuyên mục', toAppClientError(error).message)
    },
  })
}

export function useUpdateCategoryMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: UpdateCategoryPayload }) =>
      categoryService.updateCategory(id, payload),
    onSuccess: (updated) => {
      toast.success('Đã cập nhật chuyên mục', `Đã lưu thay đổi cho "${updated.name}".`)
      void queryClient.invalidateQueries({ queryKey: queryKeys.categories.all() })
      void queryClient.invalidateQueries({ queryKey: queryKeys.admin.analytics() })
    },
    onError: (error) => {
      toast.error('Không thể cập nhật chuyên mục', toAppClientError(error).message)
    },
  })
}

export function useDeleteCategoryMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (id: string) => categoryService.deleteCategory(id),
    onSuccess: (result) => {
      toast.success(result.message || 'Đã xóa chuyên mục thành công.')
      void queryClient.invalidateQueries({ queryKey: queryKeys.categories.all() })
      void queryClient.invalidateQueries({ queryKey: queryKeys.admin.analytics() })
    },
    onError: (error) => {
      toast.error('Không thể xóa chuyên mục', toAppClientError(error).message)
    },
  })
}
