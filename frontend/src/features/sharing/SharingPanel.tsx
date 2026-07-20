import { Home, Palette, Target, UserPlus, Users } from 'lucide-react'
import { useState } from 'react'
import type { HouseholdInput, HouseholdMemberInput } from '../../data/db'
import { validateHouseholdInput, validateHouseholdMemberInput } from '../../data/db'
import type { Category, Goal, Household, HouseholdMember } from '../../domain/types'

interface SharingPanelProps {
  household?: Household
  members: HouseholdMember[]
  categories: Category[]
  goals: Goal[]
  onCreateHousehold: (input: HouseholdInput) => Promise<void>
  onAddMember: (input: HouseholdMemberInput) => Promise<void>
}

interface SharedPlanningItems {
  categories: Category[]
  goals: Goal[]
}

export function SharingPanel({
  household,
  members,
  categories,
  goals,
  onCreateHousehold,
  onAddMember,
}: SharingPanelProps) {
  const sharedItems: SharedPlanningItems = household
    ? {
        categories: categories.filter((category) => category.householdId === household.id),
        goals: goals.filter((goal) => goal.householdId === household.id),
      }
    : { categories: [], goals: [] }

  return (
    <section className="panel sharing-panel">
      <div className="panel-heading">
        <div>
          <p className="eyebrow">Compartilhamento</p>
          <h2>Casal ou família</h2>
        </div>
        <Users size={20} />
      </div>

      {!household ? (
        <HouseholdForm onSubmit={onCreateHousehold} />
      ) : (
        <div className="sharing-grid">
          <div>
            <div className="household-summary">
              <Home size={18} />
              <div>
                <strong>{household.name}</strong>
                <p className="muted">Grupo local pronto para sincronização futura.</p>
              </div>
            </div>
            <ul className="compact-list member-list">
              {members.map((member) => (
                <li key={member.id}>
                  <span>
                    {member.name}
                    <small>{member.email}</small>
                  </span>
                  <strong>{member.role === 'owner' ? 'Dono' : 'Membro'}</strong>
                </li>
              ))}
            </ul>
            <SharedPlanningList sharedItems={sharedItems} />
          </div>
          <MemberForm onSubmit={onAddMember} />
        </div>
      )}
    </section>
  )
}

function SharedPlanningList({ sharedItems }: { sharedItems: SharedPlanningItems }) {
  const hasSharedItems = sharedItems.categories.length > 0 || sharedItems.goals.length > 0

  return (
    <div className="shared-planning-list" aria-label="Itens compartilhados do grupo">
      <div className="form-title">
        <Users size={18} />
        <h3>Planejamento compartilhado</h3>
      </div>
      {!hasSharedItems ? (
        <p className="muted">Nenhuma categoria ou meta compartilhada ainda.</p>
      ) : (
        <>
          <SharedCategoryList categories={sharedItems.categories} />
          <SharedGoalList goals={sharedItems.goals} />
        </>
      )}
    </div>
  )
}

function SharedCategoryList({ categories }: { categories: Category[] }) {
  if (categories.length === 0) return null

  return (
    <div aria-label="Categorias compartilhadas">
      <p className="shared-list-title">Categorias</p>
      <ul className="compact-list">
        {categories.map((category) => (
          <li key={category.id}>
            <span className="shared-item-label">
              <Palette size={16} />
              {category.name}
            </span>
            <span className="color-swatch" style={{ background: category.color }} aria-hidden="true" />
          </li>
        ))}
      </ul>
    </div>
  )
}

function SharedGoalList({ goals }: { goals: Goal[] }) {
  if (goals.length === 0) return null

  return (
    <div aria-label="Metas compartilhadas">
      <p className="shared-list-title">Metas</p>
      <ul className="compact-list">
        {goals.map((goal) => (
          <li key={goal.id}>
            <span className="shared-item-label">
              <Target size={16} />
              {goal.name}
            </span>
            <strong>{Math.round((goal.currentAmount / goal.targetAmount) * 100)}%</strong>
          </li>
        ))}
      </ul>
    </div>
  )
}

function HouseholdForm({ onSubmit }: { onSubmit: (input: HouseholdInput) => Promise<void> }) {
  const [name, setName] = useState('')
  const [error, setError] = useState<string | null>(null)

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const input = { name }
    const validation = validateHouseholdInput(input)

    if (validation) {
      setError(validation)
      return
    }

    await onSubmit(input)
    setName('')
    setError(null)
  }

  return (
    <form className="compact-form" onSubmit={handleSubmit}>
      <div className="form-title">
        <Home size={18} />
        <h3>Criar grupo</h3>
      </div>
      <label>
        Nome do grupo
        <input value={name} onChange={(event) => setName(event.target.value)} placeholder="Ex.: Casa da Ana e Leo" />
      </label>
      {error ? <p className="form-error">{error}</p> : null}
      <button className="secondary-action" type="submit">Criar grupo</button>
    </form>
  )
}

function MemberForm({ onSubmit }: { onSubmit: (input: HouseholdMemberInput) => Promise<void> }) {
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [role, setRole] = useState<HouseholdMemberInput['role']>('member')
  const [error, setError] = useState<string | null>(null)

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const input: HouseholdMemberInput = {
      name: name.trim(),
      email: email.trim().toLowerCase(),
      role,
    }
    const validation = validateHouseholdMemberInput(input)

    if (validation) {
      setError(validation)
      return
    }

    try {
      await onSubmit(input)
      setName('')
      setEmail('')
      setRole('member')
      setError(null)
    } catch {
      setError('Não foi possível adicionar o membro. Tente novamente.')
    }
  }

  return (
    <form className="compact-form" onSubmit={handleSubmit}>
      <div className="form-title">
        <UserPlus size={18} />
        <h3>Adicionar membro</h3>
      </div>
      <p className="muted">Convide pelo email sem revelar o diretório de contas.</p>
      <label>
        Nome do membro
        <input name="memberName" value={name} onChange={(event) => setName(event.target.value)} required />
      </label>
      <label>
        Email do membro
        <input name="memberEmail" type="email" value={email} onChange={(event) => setEmail(event.target.value)} required />
      </label>
      <label>
        Papel
        <select value={role} onChange={(event) => setRole(event.target.value as HouseholdMemberInput['role'])}>
          <option value="member">Membro</option>
          <option value="owner">Dono</option>
        </select>
      </label>
      {error ? <p className="form-error">{error}</p> : null}
      <button className="secondary-action" type="submit">Adicionar</button>
    </form>
  )
}
