import { ArrowDownCircle, ArrowUpCircle, PlusCircle } from 'lucide-react'
import { useMemo, useState } from 'react'
import { CalendarDatePicker } from '../../components/CalendarPicker'
import { SelectPicker, type SelectPickerOption } from '../../components/SelectPicker'
import type { TransactionInput } from '../../data/db'
import { formatCurrencyInput, maskCurrencyInput, parseCurrencyInput, validateTransactionInput } from '../../data/db'
import type { Category, Transaction, TransactionKind } from '../../domain/types'
import { currentCivilDate, systemClock, type Clock } from '../../time/clock'

interface TransactionFormProps {
  categories: Category[]
  clock?: Clock
  onSubmit: (input: TransactionInput) => Promise<void>
  initialTransaction?: Transaction
  onSaved?: () => void
  variant?: 'split' | 'modal'
}

interface TransactionCardProps {
  categories: Category[]
  clock: Clock
  mode: 'expense' | 'income'
  onSaved?: () => void
  onSubmit: (input: TransactionInput) => Promise<void>
}

export function TransactionForm({ categories, clock = systemClock, initialTransaction, onSaved, onSubmit, variant = 'split' }: TransactionFormProps) {
  if (variant === 'modal') {
    return <UnifiedTransactionForm categories={categories} clock={clock} initialTransaction={initialTransaction} onSaved={onSaved} onSubmit={onSubmit} />
  }

  return (
    <div className="transaction-split" aria-label="Novos lançamentos">
      <TransactionCard categories={categories} clock={clock} mode="expense" onSaved={onSaved} onSubmit={onSubmit} />
      <TransactionCard categories={categories} clock={clock} mode="income" onSaved={onSaved} onSubmit={onSubmit} />
    </div>
  )
}

function TransactionCard({ categories, clock, mode, onSaved, onSubmit }: TransactionCardProps) {
  const [kind, setKind] = useState<TransactionKind>(mode === 'income' ? 'fixed_income' : 'variable_expense')
  const [description, setDescription] = useState('')
  const [details, setDetails] = useState('')
  const [amount, setAmount] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [occurredAt, setOccurredAt] = useState(() => currentCivilDate(clock))
  const [error, setError] = useState<string | null>(null)
  const [isSaving, setIsSaving] = useState(false)
  const isIncome = mode === 'income'
  const effectiveKind = useMemo<TransactionKind>(() => kind, [kind])
  const title = isIncome ? 'Ganhos' : 'Gastos'
  const cardHint = isIncome ? 'Registre entradas confirmadas do período.' : 'Classifique saídas fixas e variáveis.'
  const amountPreview = parseCurrencyInput(amount)
  const descriptionLabel = isIncome ? 'Descrição do ganho' : 'Descrição do gasto'
  const descriptionPlaceholder = isIncome ? 'Ex.: salário, freela' : 'Ex.: mercado, aluguel'
  const categoryOptions = getCategoryOptions(categories)

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()

    const input: TransactionInput = {
      kind: effectiveKind,
      description,
      details,
      amount: parseCurrencyInput(amount),
      categoryId: categoryId || undefined,
      occurredAt,
    }
    const validation = validateTransactionInput(input)

    if (validation) {
      setError(validation)
      return
    }

    setIsSaving(true)
    setError(null)

    try {
      await onSubmit(input)
      setDescription('')
      setDetails('')
      setAmount('')
      setCategoryId('')
      setKind(mode === 'income' ? 'fixed_income' : 'variable_expense')
      setOccurredAt(currentCivilDate(clock))
      onSaved?.()
    } catch {
      setError('Não foi possível salvar agora. Tente novamente.')
    } finally {
      setIsSaving(false)
    }
  }

  return (
    <form className={`transaction-form transaction-card ${mode}`} onSubmit={handleSubmit}>
      <div className="transaction-card-header">
        <div className="form-title">
          {isIncome ? <ArrowUpCircle size={18} /> : <ArrowDownCircle size={18} />}
          <div>
            <h3>{title}</h3>
            <p>{cardHint}</p>
          </div>
        </div>
        <output className="amount-preview" aria-label={`Prévia de ${isIncome ? 'ganho' : 'gasto'}`}>
          {amountPreview > 0 ? `${isIncome ? '+' : '-'} ${amount}` : 'R$ 0,00'}
        </output>
      </div>

      <div className="expense-kind-toggle" role="group" aria-label={isIncome ? 'Tipo de ganho' : 'Tipo de gasto'}>
        {isIncome ? (
          <>
            <button className={kind === 'fixed_income' ? 'active' : ''} type="button" onClick={() => setKind('fixed_income')}>Fixo</button>
            <button className={kind === 'variable_income' ? 'active' : ''} type="button" onClick={() => setKind('variable_income')}>Variável</button>
          </>
        ) : (
          <>
            <button className={kind === 'variable_expense' ? 'active' : ''} type="button" onClick={() => setKind('variable_expense')}>Variável</button>
            <button className={kind === 'fixed_expense' ? 'active' : ''} type="button" onClick={() => setKind('fixed_expense')}>Conta fixa</button>
          </>
        )}
      </div>

      <label>
        Valor
        <input inputMode="decimal" placeholder="0,00" value={amount} onChange={(event) => setAmount(maskCurrencyInput(event.target.value))} />
      </label>

      <label>
        {descriptionLabel}
        <input placeholder={descriptionPlaceholder} value={description} onChange={(event) => setDescription(event.target.value)} />
      </label>

      <label>
        Detalhes
        <textarea rows={3} placeholder="Observações opcionais" value={details} onChange={(event) => setDetails(event.target.value)} />
      </label>

      <div className="form-row transaction-detail-row">
        <SelectPicker label="Categoria" value={categoryId} options={categoryOptions} onChange={setCategoryId} />
        <CalendarDatePicker label="Data" value={occurredAt} onChange={setOccurredAt} />
      </div>

      {error ? <p className="form-error">{error}</p> : null}

      <button className="primary-action" disabled={isSaving} type="submit">
        <PlusCircle size={18} aria-hidden="true" />
        {isSaving ? 'Salvando' : `Adicionar ${isIncome ? 'ganho' : 'gasto'}`}
      </button>
    </form>
  )
}

function UnifiedTransactionForm({
  categories,
  clock,
  initialTransaction,
  onSaved,
  onSubmit,
}: Omit<TransactionCardProps, 'mode'> & { initialTransaction?: Transaction }) {
  const [kind, setKind] = useState<TransactionKind>(initialTransaction?.kind ?? 'variable_expense')
  const [description, setDescription] = useState(initialTransaction?.description ?? '')
  const [details, setDetails] = useState(initialTransaction?.details ?? '')
  const [amount, setAmount] = useState(initialTransaction ? formatCurrencyInput(initialTransaction.amount) : '')
  const [categoryId, setCategoryId] = useState(initialTransaction?.categoryId ?? '')
  const [occurredAt, setOccurredAt] = useState(() => initialTransaction?.occurredAt ?? currentCivilDate(clock))
  const [error, setError] = useState<string | null>(null)
  const [isSaving, setIsSaving] = useState(false)
  const isIncome = kind === 'income' || kind === 'fixed_income' || kind === 'variable_income'
  const amountPreview = parseCurrencyInput(amount)
  const categoryOptions = getCategoryOptions(categories)

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()

    const input: TransactionInput = {
      kind,
      description,
      details,
      amount: parseCurrencyInput(amount),
      categoryId: categoryId || undefined,
      occurredAt,
    }
    const validation = validateTransactionInput(input)

    if (validation) {
      setError(validation)
      return
    }

    setIsSaving(true)
    setError(null)

    try {
      await onSubmit(input)
      if (!initialTransaction) {
        setKind('variable_expense')
        setDescription('')
        setDetails('')
        setAmount('')
        setCategoryId('')
        setOccurredAt(currentCivilDate(clock))
      }
      onSaved?.()
    } catch {
      setError('Não foi possível salvar agora. Tente novamente.')
    } finally {
      setIsSaving(false)
    }
  }

  return (
    <form className="transaction-form transaction-modal-form" onSubmit={handleSubmit}>
      <div className="modal-kind-grid" role="group" aria-label="Tipo de lançamento">
        <button className={kind === 'variable_expense' ? 'active' : ''} type="button" onClick={() => setKind('variable_expense')}>
          <ArrowDownCircle size={17} />
          Gasto variável
        </button>
        <button className={kind === 'fixed_expense' ? 'active' : ''} type="button" onClick={() => setKind('fixed_expense')}>
          <ArrowDownCircle size={17} />
          Conta fixa
        </button>
        <button className={kind === 'fixed_income' ? 'active' : ''} type="button" onClick={() => setKind('fixed_income')}>
          <ArrowUpCircle size={17} />
          Ganho fixo
        </button>
        <button className={kind === 'variable_income' ? 'active' : ''} type="button" onClick={() => setKind('variable_income')}>
          <ArrowUpCircle size={17} />
          Ganho variável
        </button>
      </div>

      <div className={`modal-amount-panel ${isIncome ? 'income' : 'expense'}`}>
        <span>{isIncome ? 'Entrada prevista' : 'Saída registrada'}</span>
        <output aria-label="Prévia do valor">{amountPreview > 0 ? `${isIncome ? '+' : '-'} ${amount}` : 'R$ 0,00'}</output>
      </div>

      <label>
        Valor
        <input inputMode="decimal" placeholder="0,00" value={amount} onChange={(event) => setAmount(maskCurrencyInput(event.target.value))} />
      </label>

      <label>
        Descrição
        <input placeholder={isIncome ? 'Ex.: salário, freela' : 'Ex.: compra no mercado'} value={description} onChange={(event) => setDescription(event.target.value)} />
      </label>

      <label>
        Detalhes
        <textarea rows={3} placeholder="Observações opcionais" value={details} onChange={(event) => setDetails(event.target.value)} />
      </label>

      <div className="form-row transaction-detail-row">
        <SelectPicker label="Categoria" value={categoryId} options={categoryOptions} onChange={setCategoryId} />
        <CalendarDatePicker label="Data" value={occurredAt} onChange={setOccurredAt} placement="top" />
      </div>

      {error ? <p className="form-error">{error}</p> : null}

      <button className="primary-action modal-save-action" disabled={isSaving} type="submit">
        <PlusCircle size={18} aria-hidden="true" />
        {isSaving ? 'Salvando' : initialTransaction ? 'Salvar alterações' : 'Salvar transação'}
      </button>
    </form>
  )
}

function getCategoryOptions(categories: Category[]): SelectPickerOption<string>[] {
  return [
    { value: '', label: 'Sem categoria' },
    ...categories.map((category) => ({ value: category.id, label: category.name })),
  ]
}