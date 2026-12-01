import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from '@/components/ui/toastManager'
import { queryKeys } from '@/lib/queryKeys'
import { adminService } from '@/services/adminService'
import { toAppClientError } from '@/services/apiClient'

export function useAdminAnalyticsQuery() {
  return useQuery({
    queryKey: queryKeys.admin.analytics(),
    queryFn: () => adminService.getAnalyticsOverview(false),
    staleTime: 60_000,
  })
}

export function useForceRefreshAdminAnalyticsMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: () => adminService.getAnalyticsOverview(true),
    onSuccess: (freshData) => {
      queryClient.setQueryData(queryKeys.admin.analytics(), freshData)
      toast.success('Đã làm mới số liệu tổng quan trực tiếp từ cơ sở dữ liệu.')
    },
    onError: (error) => {
      toast.error(toAppClientError(error).message)
    },
  })
}
