import { ChevronDown } from 'lucide-react'
import { useEffect, useMemo, useRef, useState } from 'react'

export interface SelectPickerOption<T extends string> {
  value: T
  label: string
}

interface SelectPickerProps<T extends string> {
  label: string
  value: T
  options: SelectPickerOption<T>[]
  onChange: (value: T) => void
}

export function SelectPicker<T extends string>({ label, value, options, onChange }: SelectPickerProps<T>) {
  const [isOpen, setIsOpen] = useState(false)
  const fieldRef = useRef<HTMLDivElement>(null)
  const selected = useMemo(
    () => options.find((option) => option.value === value) ?? options[0],
    [options, value],
  )

  useEffect(() => {
    if (!isOpen) return

    function handlePointerDown(event: PointerEvent) {
      if (!fieldRef.current?.contains(event.target as Node)) {
        setIsOpen(false)
      }
    }

    document.addEventListener('pointerdown', handlePointerDown)
    return () => document.removeEventListener('pointerdown', handlePointerDown)
  }, [isOpen])

  return (
    <div className="select-picker-field" ref={fieldRef}>
      <span className="select-picker-label">{label}</span>
      <button
        aria-expanded={isOpen}
        className="select-picker-trigger"
        type="button"
        onClick={() => setIsOpen((current) => !current)}
      >
        <span>{selected?.label ?? 'Selecionar'}</span>
        <ChevronDown size={16} aria-hidden="true" />
      </button>
      {isOpen ? (
        <div className="select-picker-popover" role="listbox" aria-label={label}>
          {options.map((option) => (
            <button
              aria-selected={option.value === value}
              className={option.value === value ? 'active' : ''}
              key={option.value}
              role="option"
              type="button"
              onClick={() => {
                onChange(option.value)
                setIsOpen(false)
              }}
            >
              {option.label}
            </button>
          ))}
        </div>
      ) : null}
    </div>
  )
}
