import { Palette } from 'lucide-react'
import { useState } from 'react'
import type { CategoryInput } from '../../data/db'
import { defaultCategoryTemplates, validateCategoryInput } from '../../data/db'
import type { Category, Household } from '../../domain/types'

interface CategorySettingsPanelProps {
  categories: Category[]
  household?: Household
  onAddCategory: (input: CategoryInput) => Promise<void>
}

const fallbackCategoryColors = ['#176b5b', '#f97316', '#2563eb', '#dc2626', '#7c3aed', '#0f766e', '#ca8a04', '#be123c']
const categoryColors = Array.from(new Set([...defaultCategoryTemplates.map((template) => template.color), ...fallbackCategoryColors]))

export function CategorySettingsPanel({ categories, household, onAddCategory }: CategorySettingsPanelProps) {
  const [name, setName] = useState('')
  const [color, setColor] = useState('#176b5b')
  const [shareWithHousehold, setShareWithHousehold] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [isSaving, setIsSaving] = useState(false)

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const input = { name, color, householdId: shareWithHousehold ? household?.id : undefined }
    const validation = validateCategoryInput(input)

    if (validation) {
      setError(validation)
      return
    }

    setIsSaving(true)
    setError(null)
    try {
      await onAddCategory(input)
      setName('')
      setColor('#176b5b')
      setShareWithHousehold(false)
    } catch {
      setError('Não foi possível salvar a categoria agora.')
    } finally {
      setIsSaving(false)
    }
  }

  return (
    <section className="category-settings-panel" aria-label="Gerenciamento de categorias">
      <form className="compact-form" onSubmit={handleSubmit}>
        <div className="form-title">
          <Palette size={18} />
          <h3>Nova categoria</h3>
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
        {household ? (
          <label className="checkbox-field">
            <input
              type="checkbox"
              checked={shareWithHousehold}
              onChange={(event) => setShareWithHousehold(event.target.checked)}
            />
            Compartilhar com grupo
          </label>
        ) : null}
        {error ? <p className="form-error">{error}</p> : null}
        <button className="secondary-action" disabled={isSaving} type="submit">
          {isSaving ? 'Salvando' : 'Salvar categoria'}
        </button>
      </form>

      <div className="category-settings-list">
        <p className="eyebrow">Categorias atuais</p>
        {categories.length === 0 ? (
          <p className="muted">Nenhuma categoria cadastrada.</p>
        ) : (
          <ul className="compact-list category-list">
            {categories.map((category) => (
              <li key={category.id}>
                <span>
                  <span className="color-swatch" style={{ background: category.color }} aria-hidden="true" />
                  {category.name}
                </span>
                <strong>{category.householdId ? 'Grupo' : 'Pessoal'}</strong>
              </li>
            ))}
          </ul>
        )}
      </div>
    </section>
  )
}
