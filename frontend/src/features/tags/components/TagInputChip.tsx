import { Hash, Plus, Sparkles, X } from 'lucide-react'
import { useEffect, useId, useMemo, useRef, useState } from 'react'
import { cn } from '@/utils/cn'
import { useSearchTags } from '../hooks/useTags'
import { normalizeTagInput, toTagSlug } from '../utils/tagSlug'

interface TagInputChipProps {
  value: string[]
  onChange: (nextTags: string[]) => void
  aiSuggestedTags?: string[]
  maxTags?: number
  disabled?: boolean
}

export function TagInputChip({
  value,
  onChange,
  aiSuggestedTags = [],
  maxTags = 10,
  disabled = false,
}: TagInputChipProps) {
  const inputId = useId()
  const listboxId = useId()
  const containerRef = useRef<HTMLDivElement>(null)
  const inputRef = useRef<HTMLInputElement>(null)

  const [inputValue, setInputValue] = useState('')
  const [debouncedQuery, setDebouncedQuery] = useState('')
  const [isOpen, setIsOpen] = useState(false)
  const [highlightedIndex, setHighlightedIndex] = useState(-1)
  const [validationError, setValidationError] = useState<string | null>(null)

  const isAtLimit = value.length >= maxTags

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setDebouncedQuery(inputValue.trim())
    }, 220)
    return () => window.clearTimeout(timer)
  }, [inputValue])

  useEffect(() => {
    const handleClickOutside = (event: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setIsOpen(false)
        setHighlightedIndex(-1)
      }
    }
    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [])

  const selectedSlugs = useMemo(
    () => new Set(value.map((tag) => toTagSlug(tag)).filter(Boolean)),
    [value],
  )

  const { data: autocompleteItems = [], isFetching: isSearching } = useSearchTags(
    debouncedQuery,
    8,
    isOpen && !disabled && !isAtLimit,
  )

  const filteredSuggestions = useMemo(
    () => autocompleteItems.filter((item) => !selectedSlugs.has(item.slug)),
    [autocompleteItems, selectedSlugs],
  )

  const availableAiTags = useMemo(() => {
    const seen = new Set<string>()
    const result: string[] = []
    for (const raw of aiSuggestedTags) {
      const cleaned = normalizeTagInput(raw)
      const slug = toTagSlug(cleaned)
      if (!slug || selectedSlugs.has(slug) || seen.has(slug)) continue
      seen.add(slug)
      result.push(cleaned)
    }
    return result
  }, [aiSuggestedTags, selectedSlugs])

  const tryAddTag = (raw: string): boolean => {
    if (disabled) return false

    const cleaned = normalizeTagInput(raw)
    if (!cleaned) {
      setValidationError(null)
      return false
    }

    if (value.length >= maxTags) {
      setValidationError(`Mỗi bài viết chỉ gắn tối đa ${maxTags} thẻ sự kiện.`)
      return false
    }

    const slug = toTagSlug(cleaned)
    if (cleaned.length < 2 || !slug) {
      setValidationError('Thẻ sự kiện cần từ 2 đến 50 ký tự chữ hoặc số hợp lệ.')
      return false
    }

    if (selectedSlugs.has(slug)) {
      setValidationError(`Thẻ "#${cleaned}" đã có trong danh sách.`)
      return false
    }

    setValidationError(null)
    onChange([...value, cleaned])
    setInputValue('')
    setHighlightedIndex(-1)
    return true
  }

  const handleRemoveTag = (indexToRemove: number) => {
    if (disabled) return
    setValidationError(null)
    onChange(value.filter((_, index) => index !== indexToRemove))
  }

  const handleInputChange = (nextRaw: string) => {
    setValidationError(null)
    if (nextRaw.includes(',')) {
      const segments = nextRaw.split(',')
      const trailing = segments.pop() ?? ''
      let nextTags = [...value]
      const nextSlugs = new Set(selectedSlugs)

      for (const seg of segments) {
        if (nextTags.length >= maxTags) break
        const cleaned = normalizeTagInput(seg)
        const slug = toTagSlug(cleaned)
        if (cleaned.length >= 2 && slug && !nextSlugs.has(slug)) {
          nextTags = [...nextTags, cleaned]
          nextSlugs.add(slug)
        }
      }

      if (nextTags.length !== value.length) {
        onChange(nextTags)
      }
      setInputValue(trailing)
      setIsOpen(true)
      setHighlightedIndex(-1)
      return
    }

    setInputValue(nextRaw)
    setIsOpen(true)
    setHighlightedIndex(-1)
  }

  const handleKeyDown = (event: React.KeyboardEvent<HTMLInputElement>) => {
    // Bảo vệ bộ gõ tiếng Việt (IME): không chốt chip sớm khi người dùng đang tổ hợp dấu
    if (event.nativeEvent.isComposing) return

    if (event.key === 'ArrowDown') {
      if (filteredSuggestions.length > 0) {
        event.preventDefault()
        setIsOpen(true)
        setHighlightedIndex((prev) => (prev + 1) % filteredSuggestions.length)
      }
      return
    }

    if (event.key === 'ArrowUp') {
      if (filteredSuggestions.length > 0) {
        event.preventDefault()
        setIsOpen(true)
        setHighlightedIndex((prev) =>
          prev <= 0 ? filteredSuggestions.length - 1 : prev - 1,
        )
      }
      return
    }

    if (event.key === 'Escape') {
      setIsOpen(false)
      setHighlightedIndex(-1)
      return
    }

    if (event.key === 'Enter') {
      event.preventDefault()
      if (isOpen && highlightedIndex >= 0 && highlightedIndex < filteredSuggestions.length) {
        const picked = filteredSuggestions[highlightedIndex]
        if (picked) {
          tryAddTag(picked.name)
          setIsOpen(false)
        }
        return
      }
      tryAddTag(inputValue)
      return
    }

    if (event.key === 'Backspace' && inputValue.length === 0 && value.length > 0) {
      handleRemoveTag(value.length - 1)
    }
  }

  const showDropdown = isOpen && !disabled && !isAtLimit && (filteredSuggestions.length > 0 || isSearching)

  return (
    <div
      ref={containerRef}
      className="rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-4 space-y-3"
    >
      <div className="flex items-center justify-between gap-2">
        <label
          htmlFor={inputId}
          className="inline-flex items-center gap-1.5 text-sm font-bold text-neutral-text-main dark:text-dark-text-main"
        >
          <Hash className="h-4 w-4 text-primary dark:text-secondary" aria-hidden="true" />
          Thẻ dòng sự kiện
        </label>
        <span
          className={cn(
            'text-xs font-semibold tabular-nums',
            isAtLimit
              ? 'text-accent-crimson'
              : 'text-neutral-text-muted dark:text-dark-text-muted',
          )}
        >
          {value.length}/{maxTags}
        </span>
      </div>

      {/* Chip container + combobox input */}
      <div className="relative">
        <div
          onClick={() => inputRef.current?.focus()}
          className={cn(
            'min-h-11 w-full rounded-lg border px-2.5 py-2 flex flex-wrap items-center gap-1.5 transition-colors cursor-text',
            'bg-neutral-bg dark:bg-dark-bg',
            validationError
              ? 'border-accent-crimson'
              : 'border-neutral-border dark:border-dark-border focus-within:border-primary dark:focus-within:border-secondary',
            disabled && 'opacity-60 cursor-not-allowed',
          )}
        >
          {value.map((tag, index) => (
            <span
              key={`${toTagSlug(tag)}-${index}`}
              className="inline-flex items-center gap-1 rounded-full border border-primary/20 dark:border-secondary/25 bg-secondary-light/70 dark:bg-secondary/15 px-2.5 py-0.5 text-xs font-semibold text-primary dark:text-secondary"
            >
              <span>#{tag}</span>
              {!disabled && (
                <button
                  type="button"
                  onClick={(event) => {
                    event.stopPropagation()
                    handleRemoveTag(index)
                  }}
                  aria-label={`Xóa thẻ ${tag}`}
                  className="rounded-full p-0.5 text-primary/70 dark:text-secondary/80 hover:bg-primary/10 dark:hover:bg-secondary/20 hover:text-primary dark:hover:text-secondary transition-colors cursor-pointer"
                >
                  <X className="h-3 w-3" aria-hidden="true" />
                </button>
              )}
            </span>
          ))}

          <input
            ref={inputRef}
            id={inputId}
            type="text"
            role="combobox"
            aria-expanded={showDropdown}
            aria-controls={listboxId}
            aria-autocomplete="list"
            value={inputValue}
            disabled={disabled || isAtLimit}
            onFocus={() => setIsOpen(true)}
            onBlur={() => {
              if (inputValue.trim().length > 0) {
                tryAddTag(inputValue)
              }
              setIsOpen(false)
              setHighlightedIndex(-1)
            }}
            onChange={(event) => handleInputChange(event.target.value)}
            onKeyDown={handleKeyDown}
            placeholder={
              isAtLimit
                ? `Đã đạt tối đa ${maxTags} thẻ`
                : value.length === 0
                  ? 'Nhập thẻ (VD: AFFCup, Bão số 3) rồi Enter...'
                  : 'Thêm thẻ...'
            }
            className="min-w-32 flex-1 bg-transparent text-xs text-neutral-text-main dark:text-dark-text-main placeholder:text-neutral-text-muted dark:placeholder:text-dark-text-muted focus:outline-none disabled:cursor-not-allowed"
          />
        </div>

        {/* Autocomplete Dropdown */}
        {showDropdown && (
          <div
            id={listboxId}
            role="listbox"
            className="absolute left-0 right-0 top-full z-30 mt-1.5 max-h-52 overflow-y-auto rounded-lg border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface py-1"
          >
            {isSearching && filteredSuggestions.length === 0 ? (
              <div className="px-3 py-2 text-xs text-neutral-text-muted dark:text-dark-text-muted">
                Đang tìm thẻ có sẵn...
              </div>
            ) : (
              filteredSuggestions.map((item, idx) => (
                <button
                  key={item.id}
                  type="button"
                  role="option"
                  aria-selected={idx === highlightedIndex}
                  onMouseDown={(event) => {
                    event.preventDefault()
                    tryAddTag(item.name)
                    setIsOpen(false)
                  }}
                  onMouseEnter={() => setHighlightedIndex(idx)}
                  className={cn(
                    'flex w-full items-center justify-between gap-2 px-3 py-2 text-left text-xs transition-colors cursor-pointer',
                    idx === highlightedIndex
                      ? 'bg-secondary-light/70 dark:bg-secondary/15 text-primary dark:text-secondary font-semibold'
                      : 'text-neutral-text-main dark:text-dark-text-main hover:bg-neutral-bg dark:hover:bg-dark-bg',
                  )}
                >
                  <span className="inline-flex items-center gap-1.5 truncate">
                    <Hash className="h-3.5 w-3.5 shrink-0 opacity-60" aria-hidden="true" />
                    <span className="truncate">{item.name}</span>
                  </span>
                  <span className="shrink-0 text-[11px] text-neutral-text-muted dark:text-dark-text-muted">
                    /{item.slug}
                  </span>
                </button>
              ))
            )}
          </div>
        )}
      </div>

      {validationError ? (
        <p role="alert" className="text-xs font-medium text-accent-crimson">
          {validationError}
        </p>
      ) : (
        <p className="text-[11px] leading-relaxed text-neutral-text-muted dark:text-dark-text-muted">
          Nhấn <kbd className="rounded border border-neutral-border dark:border-dark-border px-1 py-0.5 font-sans text-[10px]">Enter</kbd> hoặc dấu phẩy <kbd className="rounded border border-neutral-border dark:border-dark-border px-1 py-0.5 font-sans text-[10px]">,</kbd> để tạo thẻ. Tự động sinh slug SEO khi lưu.
        </p>
      )}

      {/* AI ExtractedTags one-tap apply */}
      {availableAiTags.length > 0 && !isAtLimit && !disabled && (
        <div className="border-t border-neutral-border dark:border-dark-border pt-3 space-y-2">
          <div className="inline-flex items-center gap-1.5 text-[11px] font-semibold text-accent-ai">
            <Sparkles className="h-3.5 w-3.5" aria-hidden="true" />
            <span>Gợi ý từ AI (chạm để gắn nhanh)</span>
          </div>
          <div className="flex flex-wrap gap-1.5">
            {availableAiTags.map((tag) => (
              <button
                key={toTagSlug(tag)}
                type="button"
                onClick={() => tryAddTag(tag)}
                className="inline-flex items-center gap-1 rounded-full border border-accent-ai/30 bg-[#f5f3ff] dark:bg-accent-ai/15 px-2.5 py-1 text-[11px] font-semibold text-accent-ai hover:border-accent-ai hover:bg-accent-ai/15 dark:hover:bg-accent-ai/25 transition-colors cursor-pointer"
              >
                <Plus className="h-3 w-3" aria-hidden="true" />
                <span>#{tag}</span>
              </button>
            ))}
          </div>
        </div>
      )}
    </div>
  )
}
