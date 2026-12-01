import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from '@/components/ui/toastManager'
import { queryKeys } from '@/lib/queryKeys'
import { adminService } from '@/services/adminService'
import { toAppClientError } from '@/services/apiClient'
import type {
  AdminContactsQueryParams,
  ResolveContactPayload,
  SubmitContactPayload,
} from '@/types/admin'

export function useAdminContactsQuery(params: AdminContactsQueryParams) {
  return useQuery({
    queryKey: queryKeys.admin.contacts(params),
    queryFn: () => adminService.getContactMessages(params),
    placeholderData: (prev) => prev,
  })
}

export function useSubmitContactMutation() {
  return useMutation({
    mutationFn: (payload: SubmitContactPayload) => adminService.submitContactMessage(payload),
    onError: (error) => {
      toast.error('Không thể gửi yêu cầu liên hệ', toAppClientError(error).message)
    },
  })
}

export function useResolveContactMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({
      contactId,
      payload,
    }: {
      contactId: string
      payload: ResolveContactPayload
    }) => adminService.resolveContactMessage(contactId, payload),
    onSuccess: () => {
      toast.success('Đã đánh dấu xử lý yêu cầu liên hệ.')
      void queryClient.invalidateQueries({ queryKey: queryKeys.admin.all() })
    },
    onError: (error) => {
      toast.error('Không thể xử lý yêu cầu liên hệ', toAppClientError(error).message)
    },
  })
}
