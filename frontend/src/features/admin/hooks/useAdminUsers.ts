import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from '@/components/ui/toastManager'
import { queryKeys } from '@/lib/queryKeys'
import { adminService } from '@/services/adminService'
import { toAppClientError } from '@/services/apiClient'
import type { AdminUsersQueryParams, ToggleUserStatusPayload } from '@/types/admin'

export function useAdminUsersQuery(params: AdminUsersQueryParams) {
  return useQuery({
    queryKey: queryKeys.admin.users(params),
    queryFn: () => adminService.getUsers(params),
    placeholderData: (prev) => prev,
  })
}

export function useToggleUserStatusMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ userId, payload }: { userId: string; payload: ToggleUserStatusPayload }) =>
      adminService.toggleUserStatus(userId, payload),
    onSuccess: (result) => {
      toast.success(result.message)
      void queryClient.invalidateQueries({ queryKey: queryKeys.admin.usersAll() })
    },
    onError: (error) => {
      toast.error(toAppClientError(error).message)
    },
  })
}

export function useApprovePressCardMutation() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ userId, pressCardNumber }: { userId: string; pressCardNumber: string }) =>
      adminService.approvePressCard(userId, pressCardNumber),
    onSuccess: (result) => {
      toast.success(result.message)
    },
    onError: (error) => {
      toast.error(toAppClientError(error).message)
    },
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.admin.usersAll() })
    },
  })
}
