import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from '@/components/ui/toastManager'
import { queryKeys } from '@/lib/queryKeys'
import { toAppClientError } from '@/services/apiClient'
import { articleService } from '@/services/articleService'
import { companyService } from '@/services/companyService'
import type { ReviewEditorialArticlePayload } from '@/types/company'

export function usePendingEditorialArticles(
  companyId: string | undefined,
  params: { pageNumber?: number; pageSize?: number } = {},
) {
  const pageNumber = params.pageNumber ?? 1
  const pageSize = params.pageSize ?? 10

  return useQuery({
    queryKey: queryKeys.companies.pendingArticles(companyId ?? '', { pageNumber, pageSize }),
    queryFn: ({ signal }) =>
      companyService.getPendingEditorialArticles(companyId!, { pageNumber, pageSize }, signal),
    enabled: Boolean(companyId),
    staleTime: 30 * 1000,
  })
}

export function useEditorialArticleDetail(articleId: string | undefined) {
  return useQuery({
    queryKey: queryKeys.articles.editDetail(articleId ?? ''),
    queryFn: ({ signal }) => articleService.getArticleBySlug(articleId!, signal),
    enabled: Boolean(articleId),
    staleTime: 30 * 1000,
  })
}

export function useReviewEditorialArticle() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({
      companyId,
      articleId,
      payload,
    }: {
      companyId: string
      articleId: string
      payload: ReviewEditorialArticlePayload
    }) => companyService.reviewEditorialArticle(companyId, articleId, payload),
    onSuccess: (_message, variables) => {
      const actionLabel =
        variables.payload.action === 'Approve'
          ? 'Đã duyệt và xuất bản bài viết'
          : variables.payload.action === 'RequestChanges'
            ? 'Đã gửi yêu cầu chỉnh sửa tới phóng viên'
            : 'Đã từ chối đăng bài viết'

      const actionDesc =
        variables.payload.action === 'Approve'
          ? 'Bài viết đã xuất hiện công khai và kích hoạt tóm tắt AI cùng thông báo tới độc giả theo dõi.'
          : 'Phóng viên đã nhận được thông báo kèm ghi chú biên tập của bạn.'

      toast.success(actionLabel, actionDesc)
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.all() })
      void queryClient.invalidateQueries({ queryKey: queryKeys.articles.all() })
    },
    onError: (error) => {
      toast.error('Không thể xử lý kiểm duyệt bài viết', toAppClientError(error).message)
    },
  })
}
