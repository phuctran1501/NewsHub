import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from '@/components/ui/toastManager'
import { queryKeys } from '@/lib/queryKeys'
import { toAppClientError } from '@/services/apiClient'
import { companyService } from '@/services/companyService'

export function useCompanyMembers(companyId: string | undefined) {
  return useQuery({
    queryKey: queryKeys.companies.members(companyId ?? ''),
    queryFn: ({ signal }) => companyService.getCompanyMembers(companyId!, signal),
    enabled: Boolean(companyId),
    staleTime: 30 * 1000,
  })
}

export function useCompanyJoinRequests(companyId: string | undefined) {
  return useQuery({
    queryKey: queryKeys.companies.joinRequests(companyId ?? ''),
    queryFn: ({ signal }) => companyService.getCompanyJoinRequests(companyId!, signal),
    enabled: Boolean(companyId),
    staleTime: 30 * 1000,
  })
}

export function useSearchJournalistByEmail() {
  return useMutation({
    mutationFn: ({ companyId, email }: { companyId: string; email: string }) =>
      companyService.searchJournalistByEmail(companyId, email),
  })
}

export function useInviteJournalist() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ companyId, userId }: { companyId: string; userId: string }) =>
      companyService.inviteJournalist(companyId, userId),
    onSuccess: (result) => {
      toast.success(
        'Đã gửi lời mời gia nhập',
        `Lời mời đã được gửi tới phóng viên ${result.journalistName}.`,
      )
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.all() })
    },
    onError: (error) => {
      toast.error('Không thể gửi lời mời', toAppClientError(error).message)
    },
  })
}

export function useRespondToJoinRequest() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({
      companyId,
      requestId,
      approve,
    }: {
      companyId: string
      requestId: string
      approve: boolean
    }) => companyService.respondToJoinRequest(companyId, requestId, approve),
    onSuccess: (_message, variables) => {
      toast.success(
        variables.approve ? 'Đã duyệt đơn gia nhập' : 'Đã từ chối đơn gia nhập',
        variables.approve
          ? 'Phóng viên đã chính thức trở thành thành viên của Tòa soạn.'
          : 'Đơn xin gia nhập đã được từ chối và thông báo tới phóng viên.',
      )
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.members(variables.companyId) })
      void queryClient.invalidateQueries({
        queryKey: queryKeys.companies.joinRequests(variables.companyId),
      })
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.all() })
    },
    onError: (error) => {
      toast.error('Không thể xử lý đơn gia nhập', toAppClientError(error).message)
    },
  })
}

export function useRemoveCompanyMember() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ companyId, userId }: { companyId: string; userId: string }) =>
      companyService.removeCompanyMember(companyId, userId),
    onSuccess: (_message, variables) => {
      toast.success(
        'Đã xóa thành viên khỏi Tòa soạn',
        'Các bài nháp và bài chờ duyệt của thành viên này đã được chuyển về cá nhân.',
      )
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.members(variables.companyId) })
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.all() })
    },
    onError: (error) => {
      toast.error('Không thể xóa thành viên', toAppClientError(error).message)
    },
  })
}

export function useTransferOwnership() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ companyId, newOwnerId }: { companyId: string; newOwnerId: string }) =>
      companyService.transferOwnership(companyId, newOwnerId),
    onSuccess: () => {
      toast.success(
        'Đã chuyển giao quyền Chủ sở hữu',
        'Bạn hiện là Thành viên của Tòa soạn. Quyền quản trị đã chuyển sang Chủ sở hữu mới.',
      )
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.all() })
    },
    onError: (error) => {
      toast.error('Không thể chuyển quyền Chủ sở hữu', toAppClientError(error).message)
    },
  })
}

export function useDissolveCompany() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (companyId: string) => companyService.dissolveCompany(companyId),
    onSuccess: () => {
      toast.success(
        'Đã giải thể Tòa soạn thành công',
        'Toàn bộ bài nháp của bạn đã được chuyển về chế độ cá nhân.',
      )
      void queryClient.invalidateQueries({ queryKey: queryKeys.companies.all() })
      void queryClient.invalidateQueries({ queryKey: queryKeys.articles.all() })
    },
    onError: (error) => {
      toast.error('Không thể giải thể Tòa soạn', toAppClientError(error).message)
    },
  })
}
