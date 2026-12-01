import { ExternalLink, Plus, Search, Tag } from 'lucide-react'
import { useMemo, useState } from 'react'
import { Button } from '@/components/common/Button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { buildCategoryPath } from '@/routes/paths'
import { getCategoryGroupTitle } from '@/features/categories/constants/categoryGroups'
import type { CategoryResponseDto } from '@/types/category'
import { CategoryFormModal } from '../components/CategoryFormModal'
import { useAdminCategoriesQuery, useDeleteCategoryMutation } from '../hooks/useAdminCategories'

function formatDate(dateString: string): string {
  return new Intl.DateTimeFormat('vi-VN', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  }).format(new Date(dateString))
}

export function CategoryManagementPage() {
  const [searchInput, setSearchInput] = useState('')
  const [isFormOpen, setIsFormOpen] = useState(false)
  const [editingCategory, setEditingCategory] = useState<CategoryResponseDto | null>(null)
  const [deletingCategory, setDeletingCategory] = useState<CategoryResponseDto | null>(null)

  const categoriesQuery = useAdminCategoriesQuery()
  const deleteMutation = useDeleteCategoryMutation()

  const categories = useMemo(() => categoriesQuery.data ?? [], [categoriesQuery.data])

  const filteredCategories = useMemo(() => {
    const keyword = searchInput.trim().toLowerCase()
    if (!keyword) return categories
    return categories.filter(
      (cat) =>
        cat.name.toLowerCase().includes(keyword) ||
        cat.slug.toLowerCase().includes(keyword) ||
        (cat.description ?? '').toLowerCase().includes(keyword),
    )
  }, [categories, searchInput])

  function openCreateModal() {
    setEditingCategory(null)
    setIsFormOpen(true)
  }

  function openEditModal(category: CategoryResponseDto) {
    setEditingCategory(category)
    setIsFormOpen(true)
  }

  function closeFormModal() {
    setIsFormOpen(false)
    setEditingCategory(null)
  }

  async function handleConfirmDelete() {
    if (!deletingCategory || deleteMutation.isPending) return
    await deleteMutation.mutateAsync(deletingCategory.id)
    setDeletingCategory(null)
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="relative flex-1 max-w-sm">
          <Search
            size={14}
            strokeWidth={1.75}
            className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-neutral-text-muted dark:text-dark-text-muted"
          />
          <input
            type="text"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            placeholder="Tìm chuyên mục theo tên hoặc slug..."
            aria-label="Tìm chuyên mục"
            className="w-full h-9 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface pl-8 pr-3 text-xs text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors"
          />
        </div>

        <div className="flex items-center gap-3">
          <span className="text-xs font-semibold tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
            {filteredCategories.length} / {categories.length} chuyên mục
          </span>
          <Button type="button" variant="primary" size="sm" onClick={openCreateModal}>
            <Plus size={15} strokeWidth={1.75} />
            <span>Tạo chuyên mục mới</span>
          </Button>
        </div>
      </div>

      <div className="overflow-hidden rounded-2xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface">
        {categoriesQuery.isLoading ? (
          <div className="p-6 space-y-3">
            {[1, 2, 3, 4].map((row) => (
              <div
                key={row}
                className="h-14 rounded-xl bg-neutral-bg dark:bg-dark-border/50 animate-pulse"
              />
            ))}
          </div>
        ) : categoriesQuery.isError ? (
          <div className="p-8 text-center space-y-3">
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Không thể tải danh sách chuyên mục.
            </p>
            <Button
              type="button"
              variant="secondary"
              size="sm"
              onClick={() => void categoriesQuery.refetch()}
            >
              Thử lại
            </Button>
          </div>
        ) : filteredCategories.length === 0 ? (
          <div className="p-12 text-center space-y-2">
            <Tag
              size={28}
              strokeWidth={1.5}
              className="mx-auto text-neutral-text-muted dark:text-dark-text-muted"
            />
            <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
              Không tìm thấy chuyên mục phù hợp
            </p>
            <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted">
              Hãy thử từ khóa khác hoặc bấm &ldquo;Tạo chuyên mục mới&rdquo; để bổ sung.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="border-b border-neutral-border dark:border-dark-border bg-neutral-bg/70 dark:bg-dark-bg/60 text-neutral-text-muted dark:text-dark-text-muted">
                <tr>
                  <th className="px-4 py-3 font-semibold">Chuyên mục &amp; Đường dẫn</th>
                  <th className="px-4 py-3 font-semibold">Chuyên mục lớn</th>
                  <th className="px-4 py-3 font-semibold">Mô tả</th>
                  <th className="px-4 py-3 font-semibold text-right">Số bài viết</th>
                  <th className="px-4 py-3 font-semibold">Ngày tạo</th>
                  <th className="px-4 py-3 font-semibold text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-neutral-border dark:divide-dark-border">
                {filteredCategories.map((category) => {
                  const hasArticles = category.articleCount > 0
                  return (
                    <tr
                      key={category.id}
                      className="hover:bg-neutral-bg/50 dark:hover:bg-dark-border/25 transition-colors"
                    >
                      <td className="px-4 py-3.5 align-top whitespace-nowrap">
                        <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
                          {category.name}
                        </p>
                        <a
                          href={buildCategoryPath(category.slug)}
                          target="_blank"
                          rel="noreferrer"
                          className="mt-0.5 inline-flex items-center gap-1 font-mono text-[11px] text-primary dark:text-secondary hover:underline"
                        >
                          <span>/{category.slug}</span>
                          <ExternalLink size={10} strokeWidth={1.75} />
                        </a>
                      </td>

                      <td className="px-4 py-3.5 align-top whitespace-nowrap">
                        <span className="inline-flex rounded-md border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-2 py-0.5 text-[11px] font-semibold text-neutral-text-main dark:text-dark-text-main">
                          {getCategoryGroupTitle(category.slug, category.groupKey)}
                        </span>
                      </td>

                      <td className="px-4 py-3.5 align-top max-w-md">
                        <p className="text-xs text-neutral-text-muted dark:text-dark-text-muted line-clamp-2 leading-relaxed">
                          {category.description || 'Chưa có mô tả'}
                        </p>
                      </td>

                      <td className="px-4 py-3.5 align-top text-right whitespace-nowrap">
                        <span className="inline-flex rounded-full border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg px-2.5 py-0.5 text-[11px] font-semibold tabular-nums text-neutral-text-main dark:text-dark-text-main">
                          {category.articleCount} bài
                        </span>
                      </td>

                      <td className="px-4 py-3.5 align-top tabular-nums text-neutral-text-muted dark:text-dark-text-muted whitespace-nowrap">
                        {formatDate(category.createdAt)}
                      </td>

                      <td className="px-4 py-3.5 align-top text-right whitespace-nowrap">
                        <div className="inline-flex items-center gap-2">
                          <Button
                            type="button"
                            variant="secondary"
                            size="sm"
                            onClick={() => openEditModal(category)}
                          >
                            Sửa
                          </Button>
                          <Button
                            type="button"
                            variant="outline"
                            size="sm"
                            disabled={hasArticles}
                            title={
                              hasArticles
                                ? 'Không thể xóa chuyên mục đang chứa bài viết'
                                : 'Xóa chuyên mục này'
                            }
                            onClick={() => setDeletingCategory(category)}
                          >
                            Xóa
                          </Button>
                        </div>
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <CategoryFormModal
        open={isFormOpen}
        editingCategory={editingCategory}
        onClose={closeFormModal}
      />

      <Dialog
        open={Boolean(deletingCategory)}
        onOpenChange={(open) => !open && !deleteMutation.isPending && setDeletingCategory(null)}
      >
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle>Xác nhận xóa chuyên mục</DialogTitle>
            <DialogDescription>
              Hành động này sẽ xóa vĩnh viễn chuyên mục khỏi hệ thống và làm mới bộ đệm điều hướng.
            </DialogDescription>
          </DialogHeader>

          {deletingCategory && (
            <div className="mt-3 rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-bg dark:bg-dark-bg/70 p-3.5 text-xs space-y-1">
              <p className="text-sm font-semibold text-neutral-text-main dark:text-dark-text-main">
                {deletingCategory.name}
              </p>
              <p className="font-mono text-neutral-text-muted dark:text-dark-text-muted">
                /{deletingCategory.slug}
              </p>
            </div>
          )}

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={deleteMutation.isPending}
              onClick={() => setDeletingCategory(null)}
            >
              Hủy bỏ
            </Button>
            <Button
              type="button"
              variant="primary"
              size="sm"
              isLoading={deleteMutation.isPending}
              onClick={() => void handleConfirmDelete()}
            >
              Xác nhận xóa
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  )
}
