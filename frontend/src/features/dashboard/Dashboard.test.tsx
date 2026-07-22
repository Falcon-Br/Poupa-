import { cleanup, fireEvent, render, screen, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { FinanceSnapshot } from '../../domain/types'
import { Dashboard } from './Dashboard'

const emptySnapshot: FinanceSnapshot = {
  user: {
    id: 'user-1',
    name: 'Ana',
    email: 'ana@example.com',
    createdAt: '2026-06-01T00:00:00.000Z',
  },
  householdMembers: [],
  categories: [
    { id: 'food', userId: 'user-1', name: 'Alimentacao', color: '#f97316' },
  ],
  transactions: [],
  goals: [],
  budgets: [],
  predictableIncomes: [],
  syncQueue: [],
}

describe('Dashboard', () => {
  afterEach(() => {
    cleanup()
    vi.useRealTimers()
  })

  it('renders the empty chart state and zeroed month summary', () => {
    render(
      <Dashboard
        snapshot={emptySnapshot}
        isOnline
        onAddBudget={vi.fn().mockResolvedValue(undefined)}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteBudget={vi.fn().mockResolvedValue(undefined)}
        onDeleteGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteTransactions={vi.fn().mockResolvedValue(undefined)}
        onLogout={vi.fn()}
        onUpdateBudget={vi.fn().mockResolvedValue(undefined)}
        onUpdateGoal={vi.fn().mockResolvedValue(undefined)}
        categoryTools={<section>Categorias</section>}
        planningTools={<div>Planejamento rapido</div>}
        importTools={<section>Importacao</section>}
        sharingTools={<section>Compartilhamento</section>}
      >
        <button type="button">Novo lancamento</button>
      </Dashboard>,
    )

    expect(screen.getByRole('heading', { name: 'Olá, Ana' })).toBeInTheDocument()
    expect(screen.getByText(/Adicione uma despesa/)).toBeInTheDocument()
    expect(screen.getByText('0 aguardando sync')).toBeInTheDocument()
    const monthSummary = within(screen.getByLabelText('Resumo do mes'))

    expect(monthSummary.getByText('Ganhos')).toBeInTheDocument()
    expect(monthSummary.getAllByText('R$ 0,00')).toHaveLength(3)
  })

  it('selects the local civil month from an injected clock at a UTC month boundary', () => {
    const clock = {
      now: () => new Date('2027-02-01T03:30:00.000Z'),
      timeZone: 'America/Manaus',
    }
    const snapshot: FinanceSnapshot = {
      ...emptySnapshot,
      transactions: [
        {
          id: 'late-january-income',
          userId: 'user-1',
          kind: 'fixed_income',
          description: 'Salário',
          amount: 100,
          occurredAt: '2027-01-31',
          createdAt: '2027-02-01T03:30:00.000Z',
        },
      ],
    }

    render(
      <Dashboard
        clock={clock}
        snapshot={snapshot}
        isOnline
        onAddBudget={vi.fn().mockResolvedValue(undefined)}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteBudget={vi.fn().mockResolvedValue(undefined)}
        onDeleteGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteTransactions={vi.fn().mockResolvedValue(undefined)}
        onLogout={vi.fn()}
        onUpdateBudget={vi.fn().mockResolvedValue(undefined)}
        onUpdateGoal={vi.fn().mockResolvedValue(undefined)}
        categoryTools={<section>Categorias</section>}
        planningTools={<div>Planejamento rapido</div>}
        importTools={<section>Importacao</section>}
        sharingTools={<section>Compartilhamento</section>}
      >
        <button type="button">Novo lancamento</button>
      </Dashboard>,
    )

    expect(screen.getByRole('button', { name: /janeiro de 2027/i })).toBeInTheDocument()
    const incomeCard = within(screen.getByLabelText('Resumo do mes')).getByText('Ganhos').closest('article')
    expect(within(incomeCard as HTMLElement).getByText('R$ 100,00')).toBeInTheDocument()
  })

  it('keeps budget in its own tab and planning tools under settings', () => {
    render(
      <Dashboard
        snapshot={emptySnapshot}
        isOnline
        onAddBudget={vi.fn().mockResolvedValue(undefined)}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteBudget={vi.fn().mockResolvedValue(undefined)}
        onDeleteGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteTransactions={vi.fn().mockResolvedValue(undefined)}
        onLogout={vi.fn()}
        onUpdateBudget={vi.fn().mockResolvedValue(undefined)}
        onUpdateGoal={vi.fn().mockResolvedValue(undefined)}
        categoryTools={<section>Categorias</section>}
        planningTools={<div>Planejamento rapido</div>}
        importTools={<section>Importacao</section>}
        sharingTools={<section>Compartilhamento</section>}
      >
        <button type="button">Novo lancamento</button>
      </Dashboard>,
    )

    expect(screen.getByRole('tab', { name: /orçamento/i })).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: /orçamento mensal/i })).not.toBeInTheDocument()
    expect(screen.queryByText('Planejamento rapido')).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('tab', { name: /orçamento/i }))

    expect(screen.getByRole('heading', { name: /orçamento mensal/i })).toBeInTheDocument()
    expect(screen.queryByText('Planejamento rapido')).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('tab', { name: /ajustes/i }))

    expect(screen.getByText('Planejamento rapido')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: /orçamento mensal/i })).not.toBeInTheDocument()
    expect(screen.queryByLabelText('Resumo do mes')).not.toBeInTheDocument()
  })

  it('opens the new transaction modal from the dashboard top action', () => {
    render(
      <Dashboard
        snapshot={emptySnapshot}
        isOnline
        onAddBudget={vi.fn().mockResolvedValue(undefined)}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteBudget={vi.fn().mockResolvedValue(undefined)}
        onDeleteGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteTransactions={vi.fn().mockResolvedValue(undefined)}
        onLogout={vi.fn()}
        onUpdateBudget={vi.fn().mockResolvedValue(undefined)}
        onUpdateGoal={vi.fn().mockResolvedValue(undefined)}
        categoryTools={<section>Categorias</section>}
        planningTools={<div>Planejamento rapido</div>}
        importTools={<section>Importacao</section>}
        sharingTools={<section>Compartilhamento</section>}
        transactionModal={<form aria-label="Formulário modal">Formulário nova transação</form>}
      >
        <button type="button">Novo lancamento</button>
      </Dashboard>,
    )

    expect(screen.queryByRole('dialog', { name: /nova transação/i })).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: /nova transação/i }))

    expect(screen.getByRole('dialog', { name: /nova transação/i })).toBeInTheDocument()
    expect(screen.getByText('Formulário nova transação')).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: /fechar modal/i }))

    expect(screen.queryByRole('dialog', { name: /nova transação/i })).not.toBeInTheDocument()
  })


  it('replaces the import tab with the goals tab', () => {
    render(
      <Dashboard
        snapshot={emptySnapshot}
        isOnline
        onAddBudget={vi.fn().mockResolvedValue(undefined)}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteBudget={vi.fn().mockResolvedValue(undefined)}
        onDeleteGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteTransactions={vi.fn().mockResolvedValue(undefined)}
        onLogout={vi.fn()}
        onUpdateBudget={vi.fn().mockResolvedValue(undefined)}
        onUpdateGoal={vi.fn().mockResolvedValue(undefined)}
        categoryTools={<section>Categorias</section>}
        planningTools={<div>Planejamento rapido</div>}
        importTools={<section>Importacao</section>}
        sharingTools={<section>Compartilhamento</section>}
      >
        <button type="button">Novo lancamento</button>
      </Dashboard>,
    )

    expect(screen.queryByRole('tab', { name: /importar/i })).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('tab', { name: /metas/i }))

    expect(screen.getByRole('heading', { name: /objetivos financeiros/i })).toBeInTheDocument()
    expect(screen.getByText(/nenhuma meta cadastrada/i)).toBeInTheDocument()
  })

  it('manages budgets with explicit allocation without promising unsupported automation', async () => {
    const onAddBudget = vi.fn().mockResolvedValue(undefined)
    const onDeleteBudget = vi.fn().mockResolvedValue(undefined)
    const snapshot: FinanceSnapshot = {
      ...emptySnapshot,
      budgets: [
        {
          id: 'budget-food',
          userId: 'user-1',
          categoryId: 'food',
          name: 'Mercado',
          color: '#f97316',
          budgetKind: 'expense',
          monthlyAmount: 200,
          limitAmount: 100,
          allocationMode: 'percentage',
          allocationValue: 50,
          preset: 'custom',
          isAutomatic: true,
          period: 'monthly',
          createdAt: '2026-06-01T00:00:00.000Z',
        },
      ],
      transactions: [
        {
          id: 'tx-1',
          userId: 'user-1',
          kind: 'variable_expense',
          description: 'Compra semanal',
          amount: 120,
          categoryId: 'food',
          occurredAt: new Date().toISOString().slice(0, 10),
          createdAt: '2026-06-10T00:00:00.000Z',
        },
      ],
    }

    render(
      <Dashboard
        snapshot={snapshot}
        isOnline
        onAddBudget={onAddBudget}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteBudget={onDeleteBudget}
        onDeleteGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteTransactions={vi.fn().mockResolvedValue(undefined)}
        onLogout={vi.fn()}
        onUpdateBudget={vi.fn().mockResolvedValue(undefined)}
        onUpdateGoal={vi.fn().mockResolvedValue(undefined)}
        categoryTools={<section>Categorias</section>}
        planningTools={<div>Planejamento rapido</div>}
        importTools={<section>Importacao</section>}
        sharingTools={<section>Compartilhamento</section>}
      >
        <button type="button">Novo lancamento</button>
      </Dashboard>,
    )

    fireEvent.click(screen.getByRole('tab', { name: /orçamento/i }))

    expect(screen.getByRole('heading', { name: /orçamento mensal/i })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Mercado' }).closest('article')).toHaveAttribute('data-over-limit', 'true')
    expect(screen.getByText(/acima do limite/i)).toBeInTheDocument()
    expect(screen.queryByText(/^automático$/i)).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: /ações do orçamento mercado/i }))
    fireEvent.click(screen.getByRole('menuitem', { name: /excluir/i }))

    expect(onDeleteBudget).toHaveBeenCalledWith('budget-food')

    fireEvent.click(screen.getByRole('button', { name: /^novo orçamento$/i }))
    expect(screen.queryByRole('checkbox', { name: /orçamento automático/i })).not.toBeInTheDocument()
    fireEvent.change(screen.getByLabelText(/nome da categoria/i), { target: { value: 'Estudos' } })
    fireEvent.change(screen.getByLabelText(/^valor mensal$/i), { target: { value: '50000' } })
    fireEvent.click(screen.getByRole('button', { name: /salvar orçamento/i }))

    expect(onAddBudget).toHaveBeenCalledWith(expect.objectContaining({
      categoryName: 'Estudos',
      budgetKind: 'expense',
      monthlyAmount: 500,
      allocationMode: 'percentage',
      allocationValue: 50,
      isAutomatic: false,
      limitAmount: 250,
    }))
  })

  it('counts categorized income exactly once in the matching income budget', () => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date('2026-07-22T12:00:00.000Z'))
    const month = '2026-07'
    const snapshot: FinanceSnapshot = {
      ...emptySnapshot,
      budgets: [
        {
          id: 'budget-income',
          userId: 'user-1',
          categoryId: 'food',
          name: 'Receitas principais',
          color: '#f97316',
          budgetKind: 'income',
          monthlyAmount: 500,
          limitAmount: 500,
          allocationMode: 'fixed',
          allocationValue: 500,
          preset: 'custom',
          isAutomatic: false,
          period: 'monthly',
          createdAt: month + '-01T00:00:00.000Z',
        },
      ],
      transactions: [
        {
          id: 'income-current',
          userId: 'user-1',
          kind: 'fixed_income',
          description: 'Salário',
          amount: 120,
          categoryId: 'food',
          occurredAt: month + '-05',
          createdAt: month + '-05T12:00:00.000Z',
        },
        {
          id: 'expense-current',
          userId: 'user-1',
          kind: 'variable_expense',
          description: 'Compra',
          amount: 80,
          categoryId: 'food',
          occurredAt: month + '-06',
          createdAt: month + '-06T12:00:00.000Z',
        },
        {
          id: 'income-previous',
          userId: 'user-1',
          kind: 'variable_income',
          description: 'Renda anterior',
          amount: 900,
          categoryId: 'food',
          occurredAt: '2020-01-05',
          createdAt: '2020-01-05T12:00:00.000Z',
        },
      ],
    }

    render(
      <Dashboard
        snapshot={snapshot}
        isOnline
        onAddBudget={vi.fn().mockResolvedValue(undefined)}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteBudget={vi.fn().mockResolvedValue(undefined)}
        onDeleteGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteTransactions={vi.fn().mockResolvedValue(undefined)}
        onLogout={vi.fn()}
        onUpdateBudget={vi.fn().mockResolvedValue(undefined)}
        onUpdateGoal={vi.fn().mockResolvedValue(undefined)}
        categoryTools={<section>Categorias</section>}
        planningTools={<div>Planejamento rapido</div>}
        importTools={<section>Importacao</section>}
        sharingTools={<section>Compartilhamento</section>}
      >
        <button type="button">Novo lancamento</button>
      </Dashboard>,
    )

    fireEvent.click(screen.getByRole('tab', { name: /orçamento/i }))

    const summary = within(screen.getByLabelText('Resumo dos orçamentos'))
    expect(summary.getByText('R$ 120,00 realizado no mês')).toBeInTheDocument()
  })

  it('paginates transactions and confirms bulk deletion', async () => {
    const onDeleteTransactions = vi.fn().mockResolvedValue(undefined)
    const currentMonth = new Date().toISOString().slice(0, 7)
    const snapshot: FinanceSnapshot = {
      ...emptySnapshot,
      transactions: Array.from({ length: 25 }, (_, index) => ({
        id: `tx-${index + 1}`,
        userId: 'user-1',
        kind: 'variable_expense',
        description: `Compra ${index + 1}`,
        amount: 10 + index,
        categoryId: 'food',
        occurredAt: `${currentMonth}-${String(index + 1).padStart(2, '0')}`,
        createdAt: `${currentMonth}-${String(index + 1).padStart(2, '0')}T00:00:00.000Z`,
      })),
    }

    render(
      <Dashboard
        snapshot={snapshot}
        isOnline
        onAddBudget={vi.fn().mockResolvedValue(undefined)}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteBudget={vi.fn().mockResolvedValue(undefined)}
        onDeleteGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteTransactions={onDeleteTransactions}
        onLogout={vi.fn()}
        onUpdateBudget={vi.fn().mockResolvedValue(undefined)}
        onUpdateGoal={vi.fn().mockResolvedValue(undefined)}
        categoryTools={<section>Categorias</section>}
        planningTools={<div>Planejamento rapido</div>}
        importTools={<section>Importacao</section>}
        sharingTools={<section>Compartilhamento</section>}
      >
        <button type="button">Novo lancamento</button>
      </Dashboard>,
    )

    expect(screen.getByText('Compra 25')).toBeInTheDocument()
    expect(screen.getByText('Compra 18')).toBeInTheDocument()
    expect(screen.queryByText('Compra 17')).not.toBeInTheDocument()
    expect(screen.queryByText('Compra 1')).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('tab', { name: /transa/i }))

    expect(screen.getAllByText(/p.gina 1 de 3/i).length).toBeGreaterThan(0)
    expect(screen.getByText('Compra 25')).toBeInTheDocument()
    expect(screen.getByText('Mostrando 1 de 10 de 25 registros totais')).toBeInTheDocument()
    expect(screen.queryByText('Compra 1')).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: /pr.xima/i }))

    expect(screen.getAllByText(/p.gina 2 de 3/i).length).toBeGreaterThan(0)
    expect(screen.getByText('Compra 15')).toBeInTheDocument()
    expect(screen.getByText('Mostrando 11 de 20 de 25 registros totais')).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: /pr.xima/i }))

    expect(screen.getAllByText(/p.gina 3 de 3/i).length).toBeGreaterThan(0)
    expect(screen.getByText('Compra 1')).toBeInTheDocument()
    expect(screen.getByText('Mostrando 21 de 25 de 25 registros totais')).toBeInTheDocument()

    fireEvent.click(screen.getByRole('checkbox', { name: /selecionar compra 1$/i }))
    fireEvent.click(screen.getByRole('button', { name: /^excluir$/i }))

    expect(screen.getByRole('dialog', { name: /excluir transa/i })).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: /confirmar/i }))

    expect(onDeleteTransactions).toHaveBeenCalledWith(['tx-1'])
  })


  it('closes transaction row actions when clicking outside the menu', async () => {
    const currentMonth = new Date().toISOString().slice(0, 7)
    const snapshot: FinanceSnapshot = {
      ...emptySnapshot,
      transactions: [{
        id: 'tx-menu',
        userId: 'user-1',
        kind: 'variable_expense',
        description: 'Compra menu',
        amount: 30,
        categoryId: 'food',
        occurredAt: currentMonth + '-10',
        createdAt: currentMonth + '-10T00:00:00.000Z',
      }],
    }

    render(
      <Dashboard
        snapshot={snapshot}
        isOnline
        onAddBudget={vi.fn().mockResolvedValue(undefined)}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteBudget={vi.fn().mockResolvedValue(undefined)}
        onDeleteGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteTransactions={vi.fn().mockResolvedValue(undefined)}
        onLogout={vi.fn()}
        onUpdateBudget={vi.fn().mockResolvedValue(undefined)}
        onUpdateGoal={vi.fn().mockResolvedValue(undefined)}
        onUpdateTransaction={vi.fn().mockResolvedValue(undefined)}
        categoryTools={<section>Categorias</section>}
        planningTools={<div>Planejamento rapido</div>}
        importTools={<section>Importacao</section>}
        sharingTools={<section>Compartilhamento</section>}
      >
        <button type="button">Novo lancamento</button>
      </Dashboard>,
    )

    fireEvent.click(screen.getByRole('tab', { name: /transa/i }))
    fireEvent.click(screen.getByRole('button', { name: /compra menu/i }))

    expect(screen.getByRole('menuitem', { name: /visualizar/i })).toBeInTheDocument()
    expect(screen.getByRole('menuitem', { name: /editar/i })).toBeInTheDocument()
    expect(screen.getByRole('menuitem', { name: /excluir/i })).toBeInTheDocument()

    fireEvent.pointerDown(document.body)

    expect(screen.queryByRole('menuitem', { name: /editar/i })).not.toBeInTheDocument()
  })


  it('opens a read-only transaction view with details and keeps long descriptions compact in the table', async () => {
    const currentMonth = new Date().toISOString().slice(0, 7)
    const longDescription = 'Compra muito longa feita no supermercado com diversos itens para testar limite visual da tabela'
    const snapshot: FinanceSnapshot = {
      ...emptySnapshot,
      transactions: [{
        id: 'tx-view',
        userId: 'user-1',
        kind: 'variable_expense',
        description: longDescription,
        details: 'Observação interna do registro',
        amount: 98.7,
        categoryId: 'food',
        occurredAt: currentMonth + '-12',
        createdAt: currentMonth + '-12T00:00:00.000Z',
      }],
    }

    render(
      <Dashboard
        snapshot={snapshot}
        isOnline
        onAddBudget={vi.fn().mockResolvedValue(undefined)}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteBudget={vi.fn().mockResolvedValue(undefined)}
        onDeleteGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteTransactions={vi.fn().mockResolvedValue(undefined)}
        onLogout={vi.fn()}
        onUpdateBudget={vi.fn().mockResolvedValue(undefined)}
        onUpdateGoal={vi.fn().mockResolvedValue(undefined)}
        onUpdateTransaction={vi.fn().mockResolvedValue(undefined)}
        categoryTools={<section>Categorias</section>}
        planningTools={<div>Planejamento rapido</div>}
        importTools={<section>Importacao</section>}
        sharingTools={<section>Compartilhamento</section>}
      >
        <button type="button">Novo lancamento</button>
      </Dashboard>,
    )

    fireEvent.click(screen.getByRole('tab', { name: /transa/i }))

    expect(screen.getByText(/Compra muito longa feita no supermercado/).textContent).toMatch(/...$/)
    expect(screen.queryByText(longDescription)).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: /compra muito longa/i }))
    fireEvent.click(screen.getByRole('menuitem', { name: /visualizar/i }))

    expect(screen.getByRole('dialog', { name: /visualizar transação/i })).toBeInTheDocument()
    expect(screen.getByText(longDescription)).toBeInTheDocument()
    expect(screen.getByText('Observação interna do registro')).toBeInTheDocument()
  })

  it('projects the next month from fixed expenses in the selected reference month only', () => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date('2026-06-15T12:00:00.000Z'))
    const snapshot: FinanceSnapshot = {
      ...emptySnapshot,
      predictableIncomes: [{
        id: 'income-1',
        userId: 'user-1',
        description: 'Salário',
        amount: 1000,
        frequency: 'monthly',
      }],
      transactions: [
        {
          id: 'historical-fixed',
          userId: 'user-1',
          kind: 'fixed_expense',
          description: 'Conta histórica',
          amount: 300,
          occurredAt: '2026-05-10',
          createdAt: '2026-05-10T12:00:00.000Z',
        },
        {
          id: 'reference-fixed',
          userId: 'user-1',
          kind: 'fixed_expense',
          description: 'Conta de junho',
          amount: 450,
          occurredAt: '2026-06-10',
          createdAt: '2026-06-10T12:00:00.000Z',
        },
      ],
    }

    render(
      <Dashboard
        snapshot={snapshot}
        isOnline
        onAddBudget={vi.fn().mockResolvedValue(undefined)}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteBudget={vi.fn().mockResolvedValue(undefined)}
        onDeleteGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteTransactions={vi.fn().mockResolvedValue(undefined)}
        onLogout={vi.fn()}
        onUpdateBudget={vi.fn().mockResolvedValue(undefined)}
        onUpdateGoal={vi.fn().mockResolvedValue(undefined)}
        categoryTools={<section>Categorias</section>}
        planningTools={<div>Planejamento rapido</div>}
        importTools={<section>Importacao</section>}
        sharingTools={<section>Compartilhamento</section>}
      >
        <button type="button">Novo lancamento</button>
      </Dashboard>,
    )

    const projectionPanel = screen.getByRole('heading', { name: /próximo mês/i }).closest('section')

    expect(projectionPanel).not.toBeNull()
    expect(within(projectionPanel!).getByText('R$ 550,00')).toBeInTheDocument()
  })

  it('compares complete current and previous calendar months in financial insights', () => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date('2026-01-15T12:00:00.000Z'))
    const currentMonth = '2026-01'
    const previousMonth = '2025-12'
    const snapshot: FinanceSnapshot = {
      ...emptySnapshot,
      transactions: [
        {
          id: 'previous-expense',
          userId: 'user-1',
          kind: 'variable_expense',
          description: 'Despesa anterior',
          amount: 300,
          occurredAt: `${previousMonth}-10`,
          createdAt: `${previousMonth}-10T12:00:00.000Z`,
        },
        {
          id: 'current-expense',
          userId: 'user-1',
          kind: 'variable_expense',
          description: 'Despesa atual',
          amount: 450,
          occurredAt: `${currentMonth}-10`,
          createdAt: `${currentMonth}-10T12:00:00.000Z`,
        },
      ],
    }

    render(
      <Dashboard
        snapshot={snapshot}
        isOnline
        onAddBudget={vi.fn().mockResolvedValue(undefined)}
        onAddGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteBudget={vi.fn().mockResolvedValue(undefined)}
        onDeleteGoal={vi.fn().mockResolvedValue(undefined)}
        onDeleteTransactions={vi.fn().mockResolvedValue(undefined)}
        onLogout={vi.fn()}
        onUpdateBudget={vi.fn().mockResolvedValue(undefined)}
        onUpdateGoal={vi.fn().mockResolvedValue(undefined)}
        categoryTools={<section>Categorias</section>}
        planningTools={<div>Planejamento rapido</div>}
        importTools={<section>Importacao</section>}
        sharingTools={<section>Compartilhamento</section>}
      >
        <button type="button">Novo lancamento</button>
      </Dashboard>,
    )

    fireEvent.click(screen.getByRole('tab', { name: /análises/i }))

    expect(screen.getByText('Gastos subiram R$ 150,00 em relação ao mês anterior.')).toBeInTheDocument()
  })
})
