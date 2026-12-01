import { useState, type FormEvent } from 'react'
import { Button } from '@/components/common/Button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { SelectDropdown } from '@/components/ui/select'
import {
  CATEGORY_GROUPS,
  resolveCategoryGroupKey,
} from '@/features/categories/constants/categoryGroups'
import type { CategoryResponseDto } from '@/types/category'
import { useCreateCategoryMutation, useUpdateCategoryMutation } from '../hooks/useAdminCategories'

const GROUP_OPTIONS = CATEGORY_GROUPS.map((g) => ({
  value: g.key,
  label: g.title,
}))

interface CategoryFormModalProps {
  open: boolean
  editingCategory: CategoryResponseDto | null
  onClose: () => void
}

const MAX_NAME = 100
const MAX_DESCRIPTION = 500

function CategoryFormContent({
  editingCategory,
  onClose,
}: {
  editingCategory: CategoryResponseDto | null
  onClose: () => void
}) {
  const [name, setName] = useState(editingCategory?.name ?? '')
  const [groupKey, setGroupKey] = useState<string>(
    editingCategory
      ? (resolveCategoryGroupKey(editingCategory.slug, editingCategory.groupKey) ??
          CATEGORY_GROUPS[0].key)
      : CATEGORY_GROUPS[0].key,
  )
  const [description, setDescription] = useState(editingCategory?.description ?? '')

  const createMutation = useCreateCategoryMutation()
  const updateMutation = useUpdateCategoryMutation()

  const isEdit = Boolean(editingCategory)
  const isPending = createMutation.isPending || updateMutation.isPending
  const trimmedName = name.trim()
  const isValid =
    trimmedName.length > 0 &&
    trimmedName.length <= MAX_NAME &&
    Boolean(groupKey) &&
    description.length <= MAX_DESCRIPTION

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!isValid || isPending) return

    if (editingCategory) {
      await updateMutation.mutateAsync({
        id: editingCategory.id,
        payload: {
          name: trimmedName,
          description: description.trim() || null,
          groupKey,
        },
      })
    } else {
      await createMutation.mutateAsync({
        name: trimmedName,
        description: description.trim() || null,
        groupKey,
      })
    }
    onClose()
  }

  return (
    <form onSubmit={(e) => void handleSubmit(e)} className="mt-4 space-y-4">
      <div className="space-y-1.5">
        <div className="flex items-center justify-between gap-2">
          <label
            htmlFor="category-name"
            className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
          >
            Tên chuyên mục (bắt buộc)
          </label>
          <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
            {name.length}/{MAX_NAME}
          </span>
        </div>
        <input
          id="category-name"
          type="text"
          maxLength={MAX_NAME}
          required
          value={name}
          onChange={(e) => setName(e.target.value)}
          placeholder="Ví dụ: Trí tuệ nhân tạo, Năng lượng xanh..."
          className="w-full h-10 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors"
        />
        <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
          Đường dẫn thân thiện (slug) sẽ được hệ thống tự động tạo chuẩn SEO tiếng Việt.
        </p>
      </div>

      <div className="space-y-1.5">
        <span className="block text-xs font-semibold text-neutral-text-main dark:text-dark-text-main">
          Chuyên mục lớn (Nhóm hiển thị trên Menu)
        </span>
        <SelectDropdown
          value={groupKey}
          options={GROUP_OPTIONS}
          onValueChange={setGroupKey}
          ariaLabel="Chọn chuyên mục lớn"
          className="w-full h-10"
        />
        <p className="text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
          Quy định vị trí hiển thị của chuyên mục này trong Mega Menu và bộ lọc chuyên mục.
        </p>
      </div>

      <div className="space-y-1.5">
        <div className="flex items-center justify-between gap-2">
          <label
            htmlFor="category-description"
            className="text-xs font-semibold text-neutral-text-main dark:text-dark-text-main"
          >
            Mô tả ngắn (tùy chọn)
          </label>
          <span className="text-[11px] tabular-nums text-neutral-text-muted dark:text-dark-text-muted">
            {description.length}/{MAX_DESCRIPTION}
          </span>
        </div>
        <textarea
          id="category-description"
          rows={3}
          maxLength={MAX_DESCRIPTION}
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          placeholder="Tóm tắt nội dung và phạm vi tin tức thuộc chuyên mục này..."
          className="w-full rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-bg px-3 py-2 text-sm text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted/70 focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors resize-none"
        />
      </div>

      <DialogFooter>
        <Button type="button" variant="outline" size="sm" disabled={isPending} onClick={onClose}>
          Hủy bỏ
        </Button>
        <Button type="submit" variant="primary" size="sm" isLoading={isPending} disabled={!isValid}>
          {isEdit ? 'Lưu thay đổi' : 'Tạo chuyên mục'}
        </Button>
      </DialogFooter>
    </form>
  )
}

export function CategoryFormModal({ open, editingCategory, onClose }: CategoryFormModalProps) {
  return (
    <Dialog open={open} onOpenChange={(nextOpen) => !nextOpen && onClose()}>
      <DialogContent className="max-w-lg">
        <DialogHeader>
          <DialogTitle>
            {editingCategory ? 'Chỉnh sửa chuyên mục' : 'Tạo chuyên mục mới'}
          </DialogTitle>
          <DialogDescription>
            {editingCategory
              ? 'Cập nhật tên hiển thị hoặc mô tả của chuyên mục. Thay đổi sẽ tự động làm mới bộ đệm Redis.'
              : 'Thêm chuyên mục tin tức mới vào hệ sinh thái NewsHub để nhà báo phân loại bài viết.'}
          </DialogDescription>
        </DialogHeader>

        {open && (
          <CategoryFormContent
            key={editingCategory?.id ?? 'new'}
            editingCategory={editingCategory}
            onClose={onClose}
          />
        )}
      </DialogContent>
    </Dialog>
  )
}
