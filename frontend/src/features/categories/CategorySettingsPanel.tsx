import { Palette, Pencil, Trash2, X } from 'lucide-react'
import { useState } from 'react'
import type { CategoryInput } from '../../data/db'
import { categoryColorPalette, validateCategoryInput } from '../../data/db'
import type { Category, Household } from '../../domain/types'

interface CategorySettingsPanelProps {
  categories: Category[]
  household?: Household
  onAddCategory: (input: CategoryInput) => Promise<void>
  onUpdateCategory: (categoryId: string, input: CategoryInput) => Promise<void>
  onDeleteCategory: (categoryId: string) => Promise<void>
}

const categoryColors = categoryColorPalette
const defaultColor = '#176b5b'

function saveErrorMessage(error: unknown) {
  if (error instanceof Error && error.message === 'CATEGORY_IN_USE') {
    return 'Esta categoria está em uso por transações ou orçamentos e não pode ser excluída.'
  }
  if (error instanceof Error && error.message === 'CATEGORY_NOT_FOUND') {
    return 'A categoria não foi encontrada. Atualize a página e tente novamente.'
  }
  return 'Não foi possível salvar a categoria agora.'
}

export function CategorySettingsPanel({
  categories,
  household,
  onAddCategory,
  onUpdateCategory,
  onDeleteCategory,
}: CategorySettingsPanelProps) {
  const [name, setName] = useState('')
  const [color, setColor] = useState(defaultColor)
  const [shareWithHousehold, setShareWithHousehold] = useState(false)
  const [editingCategoryId, setEditingCategoryId] = useState<string | null>(null)
  const [pendingDeleteId, setPendingDeleteId] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [isSaving, setIsSaving] = useState(false)
  const [deletingCategoryId, setDeletingCategoryId] = useState<string | null>(null)
  const editingCategory = categories.find((category) => category.id === editingCategoryId)

  function resetForm() {
    setName('')
    setColor(defaultColor)
    setShareWithHousehold(false)
    setEditingCategoryId(null)
  }

  function startEditing(category: Category) {
    setName(category.name)
    setColor(category.color)
    setShareWithHousehold(Boolean(category.householdId))
    setEditingCategoryId(category.id)
    setPendingDeleteId(null)
    setError(null)
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const input: CategoryInput = {
      name,
      color,
      householdId: editingCategory?.householdId ?? (shareWithHousehold ? household?.id : undefined),
    }
    const validation = validateCategoryInput(input)

    if (validation) {
      setError(validation)
      return
    }

    setIsSaving(true)
    setError(null)
    try {
      if (editingCategoryId) {
        await onUpdateCategory(editingCategoryId, input)
      } else {
        await onAddCategory(input)
      }
      resetForm()
    } catch (caughtError) {
      setError(saveErrorMessage(caughtError))
    } finally {
      setIsSaving(false)
    }
  }

  async function confirmDelete(category: Category) {
    setDeletingCategoryId(category.id)
    setError(null)
    try {
      await onDeleteCategory(category.id)
      setPendingDeleteId(null)
      if (editingCategoryId === category.id) resetForm()
    } catch (caughtError) {
      setError(saveErrorMessage(caughtError))
    } finally {
      setDeletingCategoryId(null)
    }
  }

  return (
    <section className="category-settings-panel" aria-label="Gerenciamento de categorias">
      <form className="compact-form" onSubmit={handleSubmit}>
        <div className="form-title">
          <Palette size={18} />
          <h3>{editingCategoryId ? 'Editar categoria' : 'Nova categoria'}</h3>
        </div>
        <label>
          Nome
          <input value={name} onChange={(event) => setName(event.target.value)} placeholder="Ex.: estudos" />
        </label>
        <fieldset className="color-field">
          <legend>Cor</legend>
          <div className="color-preset-grid">
            {categoryColors.map((preset) => (
              <button
                aria-label={`Usar cor ${preset}`}
                className={color.toLowerCase() === preset.toLowerCase() ? 'color-preset active' : 'color-preset'}
                key={preset}
                style={{ background: preset }}
                title={preset}
                type="button"
                onClick={() => setColor(preset)}
              />
            ))}
          </div>
          <label className="custom-color-field">
            Personalizada
            <input type="color" value={color} onChange={(event) => setColor(event.target.value)} />
          </label>
        </fieldset>
        {editingCategory ? (
          <p className="muted">Escopo: {editingCategory.householdId ? 'Grupo' : 'Pessoal'}</p>
        ) : household ? (
          <label className="checkbox-field">
            <input
              type="checkbox"
              checked={shareWithHousehold}
              onChange={(event) => setShareWithHousehold(event.target.checked)}
            />
            Compartilhar com grupo
          </label>
        ) : null}
        {error ? <p className="form-error" role="alert">{error}</p> : null}
        <div className="category-form-actions">
          <button className="secondary-action" disabled={isSaving} type="submit">
            {isSaving ? 'Salvando' : editingCategoryId ? 'Salvar alterações' : 'Salvar categoria'}
          </button>
          {editingCategoryId ? (
            <button className="ghost-action" disabled={isSaving} type="button" onClick={resetForm}>
              <X size={16} />
              Cancelar edição
            </button>
          ) : null}
        </div>
      </form>

      <div className="category-settings-list">
        <p className="eyebrow">Categorias atuais</p>
        {categories.length === 0 ? (
          <p className="muted">Nenhuma categoria cadastrada.</p>
        ) : (
          <ul className="compact-list category-list">
            {categories.map((category) => (
              <li className="category-list-item" key={category.id}>
                <div className="category-list-summary">
                  <span className="color-swatch" style={{ background: category.color }} aria-hidden="true" />
                  <span>{category.name}</span>
                  <strong>{category.householdId ? 'Grupo' : 'Pessoal'}</strong>
                </div>
                <div className="category-list-actions">
                  <button
                    aria-label={`Editar ${category.name}`}
                    className="category-icon-action"
                    type="button"
                    onClick={() => startEditing(category)}
                  >
                    <Pencil size={16} />
                  </button>
                  <button
                    aria-label={`Excluir ${category.name}`}
                    className="category-icon-action danger"
                    type="button"
                    onClick={() => {
                      setPendingDeleteId(category.id)
                      setError(null)
                    }}
                  >
                    <Trash2 size={16} />
                  </button>
                </div>
                {pendingDeleteId === category.id ? (
                  <div className="category-delete-confirmation" role="group" aria-label={`Confirmar exclusão de ${category.name}`}>
                    <span>Excluir “{category.name}”?</span>
                    <button
                      aria-label={`Confirmar exclusão de ${category.name}`}
                      className="danger-action"
                      disabled={deletingCategoryId === category.id}
                      type="button"
                      onClick={() => void confirmDelete(category)}
                    >
                      {deletingCategoryId === category.id ? 'Excluindo' : 'Confirmar'}
                    </button>
                    <button className="ghost-action" type="button" onClick={() => setPendingDeleteId(null)}>
                      Cancelar
                    </button>
                  </div>
                ) : null}
              </li>
            ))}
          </ul>
        )}
      </div>
    </section>
  )
}
