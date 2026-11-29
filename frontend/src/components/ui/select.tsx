import * as DropdownMenu from '@radix-ui/react-dropdown-menu'
import { Check, ChevronDown } from 'lucide-react'
import { cn } from '@/utils/cn'

export interface SelectOption {
  value: string
  label: string
}

interface SelectDropdownProps {
  value: string
  options: ReadonlyArray<SelectOption>
  onValueChange: (value: string) => void
  placeholder?: string
  ariaLabel?: string
  disabled?: boolean
  className?: string
  align?: 'start' | 'center' | 'end'
}

export function SelectDropdown({
  value,
  options,
  onValueChange,
  placeholder = 'Chọn...',
  ariaLabel,
  disabled = false,
  className,
  align = 'start',
}: SelectDropdownProps) {
  const selectedOption = options.find((opt) => opt.value === value)

  return (
    <DropdownMenu.Root>
      <DropdownMenu.Trigger asChild disabled={disabled}>
        <button
          type="button"
          aria-label={ariaLabel}
          disabled={disabled}
          className={cn(
            'inline-flex h-9 items-center justify-between gap-2 rounded-[10px] border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface px-3 text-xs font-semibold text-neutral-text-main dark:text-dark-text-main hover:border-primary dark:hover:border-secondary focus:outline-none focus:border-primary dark:focus:border-secondary transition-colors cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed',
            className,
          )}
        >
          <span className="truncate">{selectedOption?.label ?? placeholder}</span>
          <ChevronDown
            size={14}
            strokeWidth={1.75}
            className="shrink-0 text-neutral-text-muted dark:text-dark-text-muted"
          />
        </button>
      </DropdownMenu.Trigger>

      <DropdownMenu.Portal>
        <DropdownMenu.Content
          align={align}
          sideOffset={6}
          className="z-50 min-w-[var(--radix-dropdown-menu-trigger-width)] max-h-64 overflow-y-auto rounded-xl border border-neutral-border dark:border-dark-border bg-neutral-surface dark:bg-dark-surface p-1 shadow-[0_8px_24px_rgba(15,23,42,0.08)]"
        >
          {options.map((option) => {
            const isSelected = option.value === value
            return (
              <DropdownMenu.Item
                key={option.value}
                onSelect={() => onValueChange(option.value)}
                className={cn(
                  'flex items-center justify-between gap-2 rounded-lg px-2.5 py-2 text-xs outline-none cursor-pointer transition-colors',
                  isSelected
                    ? 'bg-sidebar-active dark:bg-dark-border font-semibold text-primary dark:text-secondary'
                    : 'font-medium text-neutral-text-main dark:text-dark-text-main hover:bg-neutral-bg dark:hover:bg-dark-border/60 focus:bg-neutral-bg dark:focus:bg-dark-border/60',
                )}
              >
                <span className="truncate">{option.label}</span>
                {isSelected && <Check size={14} strokeWidth={2} className="shrink-0" />}
              </DropdownMenu.Item>
            )
          })}
        </DropdownMenu.Content>
      </DropdownMenu.Portal>
    </DropdownMenu.Root>
  )
}
