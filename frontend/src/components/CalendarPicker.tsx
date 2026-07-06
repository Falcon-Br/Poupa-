import { CalendarDays, ChevronLeft, ChevronRight } from 'lucide-react'
import { useEffect, useMemo, useRef, useState, type RefObject } from 'react'
import { DayPicker } from 'react-day-picker'
import { ptBR } from 'date-fns/locale'

interface CalendarDatePickerProps {
  label: string
  value: string
  onChange: (value: string) => void
  placement?: 'bottom' | 'top'
}

interface CalendarMonthPickerProps {
  label: string
  value: string
  onChange: (value: string) => void
}

const dateFormatter = new Intl.DateTimeFormat('pt-BR')
const monthFormatter = new Intl.DateTimeFormat('pt-BR', { month: 'long', year: 'numeric' })
const monthNameFormatter = new Intl.DateTimeFormat('pt-BR', { month: 'short' })
const fullMonthNameFormatter = new Intl.DateTimeFormat('pt-BR', { month: 'long' })

export function CalendarDatePicker({ label, value, onChange, placement = 'bottom' }: CalendarDatePickerProps) {
  const [isOpen, setIsOpen] = useState(false)
  const fieldRef = useRef<HTMLDivElement>(null)
  const selected = useMemo(() => parseIsoDate(value), [value])

  useCloseOnOutsidePointer(isOpen, fieldRef, () => setIsOpen(false))

  return (
    <div className="calendar-field" ref={fieldRef}>
      <span className="field-label-icon"><CalendarDays size={14} /> {label}</span>
      <button
        aria-expanded={isOpen}
        className="calendar-trigger"
        type="button"
        onClick={() => setIsOpen((current) => !current)}
      >
        {selected ? dateFormatter.format(selected) : 'Selecionar data'}
      </button>
      {isOpen ? (
        <div className={`calendar-popover ${placement === 'top' ? 'calendar-popover-up' : ''}`}>
          <DayPicker
            mode="single"
            selected={selected}
            locale={ptBR}
            onSelect={(date) => {
              if (!date) return
              onChange(toIsoDate(date))
              setIsOpen(false)
            }}
          />
        </div>
      ) : null}
    </div>
  )
}

export function CalendarMonthPicker({ label, value, onChange }: CalendarMonthPickerProps) {
  const [isOpen, setIsOpen] = useState(false)
  const selected = useMemo(() => parseIsoDate(`${value}-01`), [value])
  const [displayYear, setDisplayYear] = useState(selected?.getFullYear() ?? new Date().getFullYear())
  const fieldRef = useRef<HTMLDivElement>(null)

  useCloseOnOutsidePointer(isOpen, fieldRef, () => setIsOpen(false))

  useEffect(() => {
    if (selected) setDisplayYear(selected.getFullYear())
  }, [selected])

  return (
    <div className="calendar-field calendar-month-field" ref={fieldRef}>
      <span className="field-label-icon"><CalendarDays size={14} /> {label}</span>
      <button
        aria-expanded={isOpen}
        className="calendar-trigger"
        type="button"
        onClick={() => setIsOpen((current) => !current)}
      >
        {selected ? monthFormatter.format(selected) : 'Selecionar mês'}
      </button>
      {isOpen ? (
        <div className="calendar-popover month-popover" role="dialog" aria-label="Selecionar mês">
          <div className="month-popover-header">
            <button type="button" aria-label="Ano anterior" onClick={() => setDisplayYear((year) => year - 1)}>
              <ChevronLeft size={18} />
            </button>
            <strong>{displayYear}</strong>
            <button type="button" aria-label="Próximo ano" onClick={() => setDisplayYear((year) => year + 1)}>
              <ChevronRight size={18} />
            </button>
          </div>
          <div className="month-grid" role="grid" aria-label={`Meses de ${displayYear}`}>
            {Array.from({ length: 12 }, (_, monthIndex) => {
              const optionDate = new Date(displayYear, monthIndex, 1)
              const optionValue = toIsoMonth(optionDate)
              const isSelected = optionValue === value
              return (
                <button
                  aria-pressed={isSelected}
                  className={isSelected ? 'active' : ''}
                  key={optionValue}
                  type="button"
                  onClick={() => {
                    onChange(optionValue)
                    setIsOpen(false)
                  }}
                >
                  <span>{monthNameFormatter.format(optionDate).replace('.', '')}</span>
                  <small>{fullMonthNameFormatter.format(optionDate)}</small>
                </button>
              )
            })}
          </div>
        </div>
      ) : null}
    </div>
  )
}

function useCloseOnOutsidePointer(isOpen: boolean, fieldRef: RefObject<HTMLDivElement | null>, onClose: () => void) {
  useEffect(() => {
    if (!isOpen) return

    function handlePointerDown(event: PointerEvent) {
      if (!fieldRef.current?.contains(event.target as Node)) {
        onClose()
      }
    }

    document.addEventListener('pointerdown', handlePointerDown)
    return () => document.removeEventListener('pointerdown', handlePointerDown)
  }, [fieldRef, isOpen, onClose])
}

function parseIsoDate(value: string) {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value)
  if (!match) return undefined
  const [, year, month, day] = match
  return new Date(Number(year), Number(month) - 1, Number(day))
}

function toIsoDate(date: Date) {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`
}

function toIsoMonth(date: Date) {
  return toIsoDate(date).slice(0, 7)
}
