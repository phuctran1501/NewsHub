import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from '@/components/ui/toastManager'
import { queryKeys } from '@/lib/queryKeys'
import { adminService } from '@/services/adminService'
import { toAppClientError } from '@/services/apiClient'
import type {
  AdminReportsQueryParams,
  ResolveArticleReportPayload,
  SendSystemBroadcastPayload,
} from '@/types/admin'

export function useAdminReportsQuery(params: AdminReportsQueryParams) {
  return useQuery({
    queryKey: queryKeys.admin.reports(params),
    queryFn: () => adminService.getArticleReports(params),
    placeholderData: (prev) => prev,
  })
}

export function useResolveArticleReportMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({
      reportId,
      payload,
    }: {
      reportId: string
      payload: ResolveArticleReportPayload
    }) => adminService.resolveArticleReport(reportId, payload),
    onSuccess: (_, variables) => {
      toast.success(
        variables.payload.status === 'Resolved'
          ? variables.payload.archiveArticle
            ? 'Đã xử lý báo cáo và gỡ bài viết sang Lưu trữ.'
            : 'Đã đánh dấu xử lý báo cáo vi phạm.'
          : 'Đã bác bỏ báo cáo vi phạm.',
      )
      void queryClient.invalidateQueries({ queryKey: queryKeys.admin.all() })
      void queryClient.invalidateQueries({ queryKey: queryKeys.articles.all() })
    },
    onError: (error) => {
      toast.error(toAppClientError(error).message)
    },
  })
}

export function useSendSystemBroadcastMutation() {
  return useMutation({
    mutationFn: (payload: SendSystemBroadcastPayload) =>
      adminService.sendSystemBroadcast(payload),
    onSuccess: (result) => {
      toast.success(result.message || 'Đã phát sóng thông báo khẩn cấp tới toàn hệ thống.')
    },
    onError: (error) => {
      toast.error(toAppClientError(error).message)
    },
  })
}
