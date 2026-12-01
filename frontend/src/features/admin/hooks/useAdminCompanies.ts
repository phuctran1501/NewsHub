import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from '@/components/ui/toastManager'
import { queryKeys } from '@/lib/queryKeys'
import { adminService } from '@/services/adminService'
import { toAppClientError } from '@/services/apiClient'
import { companyService } from '@/services/companyService'
import type { EmergencyAssignOwnerPayload, ReviewCompanyStatusPayload } from '@/types/admin'

export function usePendingCompaniesQuery(pageNumber = 1, pageSize = 10) {
  return useQuery({
    queryKey: queryKeys.admin.pendingCompanies(pageNumber, pageSize),
    queryFn: () => adminService.getPendingCompanies(pageNumber, pageSize),
    placeholderData: (prev) => prev,
  })
}

export function useReviewCompanyStatusMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({
      companyId,
      payload,
    }: {
      companyId: string
      payload: ReviewCompanyStatusPayload
    }) => adminService.reviewCompanyStatus(companyId, payload),
    onSuccess: (message) => {
      toast.success(message || 'Đã cập nhật trạng thái hồ sơ tòa soạn.')
      void queryClient.invalidateQueries({ queryKey: queryKeys.admin.all() })
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.all() })
    },
    onError: (error) => {
      toast.error(toAppClientError(error).message)
    },
  })
}

export function useAdminSearchApprovedCompaniesQuery(searchTerm: string, enabled: boolean) {
  return useQuery({
    queryKey: queryKeys.companies.publicList({
      pageNumber: 1,
      pageSize: 15,
      searchTerm: searchTerm.trim() || undefined,
    }),
    queryFn: () =>
      companyService.getPublicCompanies({
        pageNumber: 1,
        pageSize: 15,
        searchTerm: searchTerm.trim() || undefined,
      }),
    enabled,
    staleTime: 30_000,
  })
}

export function useAdminCompanyMembersQuery(companyId: string | null) {
  return useQuery({
    queryKey: queryKeys.admin.companyMembers(companyId ?? ''),
    queryFn: () => adminService.getCompanyMembers(companyId!),
    enabled: Boolean(companyId),
  })
}

export function useEmergencyAssignOwnerMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({
      companyId,
      payload,
    }: {
      companyId: string
      payload: EmergencyAssignOwnerPayload
    }) => adminService.emergencyAssignOwner(companyId, payload),
    onSuccess: (message, variables) => {
      toast.success(message || 'Đã chỉ định Chủ sở hữu thay thế thành công.')
      void queryClient.invalidateQueries({
        queryKey: queryKeys.admin.companyMembers(variables.companyId),
      })
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.all() })
    },
    onError: (error) => {
      toast.error(toAppClientError(error).message)
    },
  })
}
