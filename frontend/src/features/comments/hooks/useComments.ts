import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { toast } from '@/components/ui/toastManager'
import { queryKeys } from '@/lib/queryKeys'
import { toAppClientError } from '@/services/apiClient'
import { commentService } from '@/services/commentService'
import type { PagedApiResponse } from '@/types/api'
import type {
  ArticleCommentsQueryParams,
  CommentAuthorDto,
  CommentDto,
  CreateCommentPayload,
  ModerateCommentPayload,
  ModerationCommentsQueryParams,
  ReportCommentPayload,
} from '@/types/comment'

export function useArticleComments(
  articleId: string | undefined,
  params: ArticleCommentsQueryParams = { pageNumber: 1, pageSize: 10 },
  enabled = true,
) {
  return useQuery({
    queryKey: queryKeys.comments.byArticle(articleId ?? '', params),
    queryFn: ({ signal }) => commentService.getArticleComments(articleId ?? '', params, signal),
    enabled: Boolean(articleId) && enabled,
    staleTime: 30 * 1000,
    placeholderData: keepPreviousData,
    retry: 1,
  })
}

export function useCreateComment(
  articleId: string,
  currentAuthor: CommentAuthorDto | null,
  activePageParams: ArticleCommentsQueryParams,
) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (payload: CreateCommentPayload) => commentService.createComment(articleId, payload),
    onMutate: async (payload) => {
      await queryClient.cancelQueries({ queryKey: queryKeys.comments.byArticlePrefix(articleId) })

      const cacheKey = payload.parentCommentId
        ? queryKeys.comments.byArticle(articleId, activePageParams)
        : queryKeys.comments.byArticle(articleId, {
            pageNumber: 1,
            pageSize: activePageParams.pageSize,
          })

      const previousData = queryClient.getQueryData<PagedApiResponse<CommentDto>>(cacheKey)
      const tempId = `temp-${Date.now()}`

      if (previousData && currentAuthor) {
        const optimisticComment: CommentDto = {
          id: tempId,
          articleId,
          parentCommentId: payload.parentCommentId ?? null,
          content: payload.content.trim(),
          status: 'Visible',
          moderationReason: null,
          reportCount: 0,
          author: currentAuthor,
          createdAt: new Date().toISOString(),
          updatedAt: null,
          replies: [],
        }

        if (payload.parentCommentId) {
          const updatedItems = previousData.data.map((root) =>
            root.id === payload.parentCommentId
              ? { ...root, replies: [...root.replies, optimisticComment] }
              : root,
          )
          queryClient.setQueryData<PagedApiResponse<CommentDto>>(cacheKey, {
            ...previousData,
            data: updatedItems,
          })
        } else {
          queryClient.setQueryData<PagedApiResponse<CommentDto>>(cacheKey, {
            ...previousData,
            data: [optimisticComment, ...previousData.data],
            meta: {
              ...previousData.meta,
              totalCount: previousData.meta.totalCount + 1,
            },
          })
        }
      }

      return { previousData, tempId, cacheKey }
    },
    onSuccess: (created, payload, context) => {
      if (context?.cacheKey && context.tempId) {
        const current = queryClient.getQueryData<PagedApiResponse<CommentDto>>(context.cacheKey)
        if (current) {
          if (payload.parentCommentId) {
            queryClient.setQueryData<PagedApiResponse<CommentDto>>(context.cacheKey, {
              ...current,
              data: current.data.map((root) =>
                root.id === payload.parentCommentId
                  ? {
                      ...root,
                      replies: root.replies.map((r) => (r.id === context.tempId ? created : r)),
                    }
                  : root,
              ),
            })
          } else {
            queryClient.setQueryData<PagedApiResponse<CommentDto>>(context.cacheKey, {
              ...current,
              data: current.data.map((item) => (item.id === context.tempId ? created : item)),
            })
          }
        }
      }

      if (created.status === 'PendingModeration') {
        toast.warning(
          'Bình luận đang chờ kiểm duyệt',
          created.moderationReason ?? 'Nội dung sẽ hiển thị công khai sau khi Ban biên tập duyệt.',
        )
      } else {
        toast.success(payload.parentCommentId ? 'Đã gửi phản hồi' : 'Đã đăng bình luận')
      }
    },
    onError: (error, _payload, context) => {
      if (context?.previousData && context.cacheKey) {
        queryClient.setQueryData(context.cacheKey, context.previousData)
      }
      const info = toAppClientError(error)
      if (info.status === 429) {
        toast.warning(
          'Gửi bình luận quá nhanh',
          'Bạn chỉ có thể gửi tối đa 5 bình luận mỗi phút. Vui lòng chờ giây lát.',
        )
        return
      }
      toast.error('Không thể gửi bình luận', info.message)
    },
    onSettled: () => {
      void queryClient.invalidateQueries({
        queryKey: queryKeys.comments.byArticlePrefix(articleId),
      })
    },
  })
}

export function useDeleteComment(articleId?: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (commentId: string) => commentService.deleteComment(commentId),
    onSuccess: (res) => {
      toast.success('Đã xóa bình luận', res.message)
      if (articleId) {
        void queryClient.invalidateQueries({
          queryKey: queryKeys.comments.byArticlePrefix(articleId),
        })
      }
      void queryClient.invalidateQueries({ queryKey: queryKeys.comments.moderationPrefix() })
    },
    onError: (error) => {
      toast.error('Không thể xóa bình luận', toAppClientError(error).message)
    },
  })
}

export function useReportComment(articleId?: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ commentId, payload }: { commentId: string; payload: ReportCommentPayload }) =>
      commentService.reportComment(commentId, payload),
    onSuccess: (res) => {
      toast.success(
        'Đã gửi báo cáo bình luận',
        res.message || 'Ban biên tập sẽ xem xét và xử lý bình luận này.',
      )
      if (articleId) {
        void queryClient.invalidateQueries({
          queryKey: queryKeys.comments.byArticlePrefix(articleId),
        })
      }
      void queryClient.invalidateQueries({ queryKey: queryKeys.comments.moderationPrefix() })
    },
    onError: (error) => {
      const info = toAppClientError(error)
      if (info.status === 429) {
        toast.warning('Giới hạn tần suất', 'Bạn đã gửi quá nhiều báo cáo. Vui lòng thử lại sau 1 phút.')
        return
      }
      toast.error('Không thể gửi báo cáo', info.message)
    },
  })
}

export function useModerationComments(
  params: ModerationCommentsQueryParams = {},
  enabled = true,
) {
  return useQuery({
    queryKey: queryKeys.comments.moderation(params),
    queryFn: ({ signal }) => commentService.getModerationComments(params, signal),
    enabled,
    staleTime: 20 * 1000,
    placeholderData: keepPreviousData,
    retry: 1,
  })
}

export function useModerateComment() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ commentId, payload }: { commentId: string; payload: ModerateCommentPayload }) =>
      commentService.moderateComment(commentId, payload),
    onSuccess: (res) => {
      toast.success('Đã cập nhật kiểm duyệt', res.message)
      void queryClient.invalidateQueries({ queryKey: queryKeys.comments.all() })
    },
    onError: (error) => {
      toast.error('Không thể xử lý kiểm duyệt', toAppClientError(error).message)
    },
  })
}
