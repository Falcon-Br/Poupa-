import { ChevronLeft, ChevronRight, FileSpreadsheet, Loader2, Upload } from 'lucide-react'
import { useMemo, useState } from 'react'
import { isIncomeKind } from '../../domain/finance'
import type { Category, Transaction } from '../../domain/types'
import {
  buildImportCandidates,
  parseStatementCsv,
  type StatementImportCandidate,
} from './statementImport'

interface StatementImportSuccessSummary {
  importedCount: number
  duplicateCount: number
}

interface StatementImportPanelProps {
  categories: Category[]
  transactions: Transaction[]
  onImport: (candidates: StatementImportCandidate[]) => Promise<void>
  onImportSuccess?: (summary: StatementImportSuccessSummary) => void
}

const importPreviewPageSize = 10

export function StatementImportPanel({ categories, transactions, onImport, onImportSuccess }: StatementImportPanelProps) {
  const [csv, setCsv] = useState('')
  const [fileName, setFileName] = useState<string | null>(null)
  const [message, setMessage] = useState<{ tone: 'success' | 'error'; text: string } | null>(null)
  const [isReading, setIsReading] = useState(false)
  const [isImporting, setIsImporting] = useState(false)
  const [isDragging, setIsDragging] = useState(false)
  const [previewPage, setPreviewPage] = useState(1)

  const rows = useMemo(() => parseStatementCsv(csv), [csv])
  const candidates = useMemo(
    () => buildImportCandidates(rows, categories, transactions),
    [categories, rows, transactions],
  )
  const importableCount = candidates.filter((candidate) => !candidate.duplicate).length
  const duplicateCount = candidates.length - importableCount
  const hasFile = Boolean(fileName)
  const isProcessing = isReading || isImporting
  const previewPageCount = Math.max(1, Math.ceil(candidates.length / importPreviewPageSize))
  const currentPreviewPage = Math.min(previewPage, previewPageCount)
  const previewStart = (currentPreviewPage - 1) * importPreviewPageSize
  const previewCandidates = candidates.slice(previewStart, previewStart + importPreviewPageSize)
  const fileInputId = hasFile ? 'statement-file-replace' : 'statement-file-upload'

  async function handleFile(file: File | undefined) {
    if (!file) return

    setMessage(null)

    if (!file.name.toLowerCase().endsWith('.csv')) {
      resetFileState()
      setMessage({ tone: 'error', text: 'Falha na importação. Selecione um arquivo CSV.' })
      return
    }

    setIsReading(true)
    try {
      const content = await readFileAsText(file)
      setCsv(content)
      setFileName(file.name)
      setPreviewPage(1)
    } catch {
      resetFileState()
      setMessage({ tone: 'error', text: 'Falha na importação. Não foi possível processar o arquivo.' })
    } finally {
      setIsReading(false)
    }
  }

  async function handleFileChange(event: React.ChangeEvent<HTMLInputElement>) {
    await handleFile(event.target.files?.[0])
    event.target.value = ''
  }

  function handleDragOver(event: React.DragEvent<HTMLLabelElement>) {
    event.preventDefault()
    event.dataTransfer.dropEffect = 'copy'
    setIsDragging(true)
  }

  function handleDragLeave(event: React.DragEvent<HTMLLabelElement>) {
    if (!event.currentTarget.contains(event.relatedTarget as Node | null)) {
      setIsDragging(false)
    }
  }

  async function handleDrop(event: React.DragEvent<HTMLLabelElement>) {
    event.preventDefault()
    setIsDragging(false)
    await handleFile(event.dataTransfer.files?.[0])
  }

  async function handleImport() {
    if (importableCount === 0) return

    setMessage(null)
    setIsImporting(true)
    try {
      await onImport(candidates)
      if (onImportSuccess) {
        onImportSuccess({ importedCount: importableCount, duplicateCount })
        resetFileState()
      } else {
        setMessage({ tone: 'success', text: buildSuccessMessage(importableCount, duplicateCount) })
      }
    } catch {
      setMessage({ tone: 'error', text: 'Falha na importação. Não foi possível adicionar os lançamentos.' })
    } finally {
      setIsImporting(false)
    }
  }

  function resetFileState() {
    setCsv('')
    setFileName(null)
    setPreviewPage(1)
  }

  return (
    <section className={`panel import-panel ${hasFile ? 'has-file' : 'is-empty'}`}>
      <div className="panel-heading import-panel-heading">
        <div>
          <p className="eyebrow">Importação</p>
          <h2>Extrato CSV</h2>
        </div>
        {hasFile ? (
          <label className="statement-file-compact-button" htmlFor={fileInputId}>
            <Upload size={16} aria-hidden="true" />
            Trocar CSV
          </label>
        ) : <FileSpreadsheet size={20} />}
      </div>

      <input id={fileInputId} className="statement-file-input" accept=".csv,text/csv" type="file" onChange={handleFileChange} />

      {message ? (
        <p
          className={message.tone === 'success' ? 'form-success' : 'form-error'}
          role={message.tone === 'error' ? 'alert' : 'status'}
        >
          {message.text}
        </p>
      ) : null}

      {!hasFile ? (
        <label
          className={`statement-file-drop${isDragging ? ' is-dragging' : ''}`}
          htmlFor={fileInputId}
          onDragOver={handleDragOver}
          onDragLeave={handleDragLeave}
          onDrop={handleDrop}
        >
          <span className="statement-file-icon"><Upload size={22} aria-hidden="true" /></span>
          <strong>Selecionar arquivo CSV</strong>
          <small>ou arraste o arquivo para cá</small>
          {isReading ? (
            <small className="import-processing compact" role="status">
              <Loader2 size={16} aria-hidden="true" />
              Lendo arquivo
            </small>
          ) : null}
        </label>
      ) : (
        <div className="import-preview" aria-live="polite" aria-busy={isProcessing}>
          <div className="preview-summary">
            <strong>{`${candidates.length} linha${candidates.length === 1 ? '' : 's'} lida${candidates.length === 1 ? '' : 's'}`}</strong>
            <span>{importableCount} nova{importableCount === 1 ? '' : 's'}</span>
          </div>

          <p className="import-file-name">{fileName}</p>

          {isReading ? (
            <div className="import-processing" role="status">
              <Loader2 size={22} aria-hidden="true" />
              <span>Lendo arquivo</span>
            </div>
          ) : candidates.length === 0 ? (
            <p className="muted">Não encontramos lançamentos no arquivo. Confira se ele possui colunas de data, descrição/histórico e valor.</p>
          ) : (
            <>
              <ul className="compact-list import-list">
                {previewCandidates.map((candidate, index) => (
                  <li key={`${candidate.occurredAt}-${candidate.description}-${previewStart + index}`}>
                    <span>
                      {candidate.description}
                      <small>
                        {candidate.occurredAt} · {isIncomeKind(candidate.kind) ? 'Ganho' : 'Gasto'}
                      </small>
                    </span>
                    <strong className={candidate.duplicate ? 'duplicate-tag' : ''}>
                      {candidate.duplicate ? 'Duplicado' : candidate.categoryId ? 'Classificado' : 'Novo'}
                    </strong>
                  </li>
                ))}
              </ul>
              <ImportPreviewPagination
                currentPage={currentPreviewPage}
                from={previewStart + 1}
                onPageChange={setPreviewPage}
                pageCount={previewPageCount}
                to={Math.min(previewStart + importPreviewPageSize, candidates.length)}
                total={candidates.length}
              />
            </>
          )}

          <div className="import-preview-actions">
            <button
              className="primary-action"
              disabled={isProcessing || importableCount === 0}
              type="button"
              onClick={handleImport}
            >
              {isImporting ? <Loader2 size={17} aria-hidden="true" /> : <Upload size={17} aria-hidden="true" />}
              {isImporting ? 'Adicionando' : 'Adicionar novos'}
            </button>
          </div>
        </div>
      )}
    </section>
  )
}

function ImportPreviewPagination({
  currentPage,
  from,
  onPageChange,
  pageCount,
  to,
  total,
}: {
  currentPage: number
  from: number
  onPageChange: (page: number) => void
  pageCount: number
  to: number
  total: number
}) {
  if (total === 0) return null

  return (
    <nav className="import-preview-pagination" aria-label="Paginação das linhas importadas">
      <span>{from}-{to} de {total}</span>
      <div>
        <button aria-label="Página anterior da importação" disabled={currentPage === 1} type="button" onClick={() => onPageChange(currentPage - 1)}>
          <ChevronLeft size={16} />
        </button>
        <button aria-label="Próxima página da importação" disabled={currentPage === pageCount} type="button" onClick={() => onPageChange(currentPage + 1)}>
          <ChevronRight size={16} />
        </button>
      </div>
    </nav>
  )
}

function buildSuccessMessage(importedCount: number, duplicateCount: number) {
  const imported = `${importedCount} lançamento${importedCount === 1 ? '' : 's'} importado${importedCount === 1 ? '' : 's'}.`
  if (duplicateCount === 0) return imported
  return `${imported} ${duplicateCount} linha${duplicateCount === 1 ? '' : 's'} duplicada${duplicateCount === 1 ? '' : 's'} não ${duplicateCount === 1 ? 'será' : 'serão'} importada${duplicateCount === 1 ? '' : 's'}.`
}

async function readFileAsText(file: File) {
  if (typeof file.text === 'function') return file.text()
  if (typeof Response !== 'undefined') return new Response(file).text()

  return new Promise<string>((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => resolve(typeof reader.result === 'string' ? reader.result : '')
    reader.onerror = () => reject(reader.error)
    reader.readAsText(file)
  })
}