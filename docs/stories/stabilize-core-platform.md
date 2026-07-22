# Story: Stabilize Core Platform

## Status

InProgress

## OpenSpec Change

`openspec/changes/stabilize-core-platform`

## Executor Assignment

- Executor: `@dev`
- Quality gate: `@qa`
- Quality gate tools: testes unitários, integração PostgreSQL, testes de arquitetura, Vitest, E2E, auditorias de dependência e smoke tests.

## Story

**As a** Poupa+ user,
**I want** the existing account, financial and offline flows to be secure, consistent and recoverable,
**so that** I can trust my data before the product receives new features.

## Scope and Context

Esta é a story guarda-chuva da mudança de estabilização. Ela consolida os achados do levantamento de front-end, back-end, arquitetura, segurança e bugs e deve ser executada pelas tarefas ordenadas em `openspec/changes/stabilize-core-platform/tasks.md`.

O produto permanece um monólito implantável. O back-end será organizado em API, Application, Domain e Infrastructure, mantendo PostgreSQL/Npgsql. A PWA continuará offline-first, mas passará a usar identidade autenticada no servidor e sincronização bidirecional confiável.

## Non-Goals

- Criar automações financeiras, integrações bancárias, novos relatórios, notificações ou funcionalidades sociais.
- Adotar microserviços, CQRS/MediatR, event sourcing ou trocar PostgreSQL/ORM.
- Criar uma API pública/mobile ou armazenar JWT no navegador.
- Fazer mudanças destrutivas de schema antes da janela expand/contract e dos testes de restauração.

## Acceptance Criteria

- [x] AC1. Endpoints protegidos derivam a identidade de sessão server-side e não confiam em `userId` enviado pelo cliente.
- [ ] AC2. Login, senha, reset, antiforgery, rate limits e autorização por proprietário/papel atendem aos cenários negativos das specs.
- [ ] AC3. O back-end respeita as dependências API → Application → Domain e Infrastructure → Application/Domain, com controllers finos, use cases e repositories específicos.
- [ ] AC4. O schema é alterado somente por migrações versionadas; tipos financeiros, `details`, ownership e metadados de sync sobrevivem a round trip e backfill validados.
- [ ] AC5. Comparação mensal, projeção, orçamento de renda, datas locais, ordenação recente, importação CSV e categorias produzem resultados determinísticos cobertos por regressão.
- [ ] AC6. Um dispositivo com cache vazio reconstrói os dados suportados via pull, e pushes repetidos são idempotentes, limitados e protegidos contra conflito silencioso.
- [ ] AC7. A UI nunca informa sincronização completa com falhas, preserva trabalho offline pendente e apresenta caminhos de retry/descarte explícitos.
- [ ] AC8. Formulários e dialogs existentes possuem estados assíncronos consistentes, sem duplo submit, e navegação por teclado/foco acessível.
- [ ] AC9. Produção falha fechada sem configuração obrigatória, aplica headers de segurança, separa liveness/readiness, usa runtime não-root e credencial de banco sem DDL.
- [ ] AC10. Lint, typecheck, builds, testes .NET/front-end/integração/arquitetura/E2E, migrações, auditorias e smoke tests passam antes do rollout.
- [ ] AC11. Nenhuma nova feature de produto é incluída nesta estabilização.
- [ ] AC12. A checklist, as evidências e a File List desta story permanecem atualizadas até o handoff para QA.

## Risks and Mitigations

- Migração de identidade pode quebrar a PWA antiga: deploy coordenado e adaptação temporária sem identidade controlada pelo cliente.
- Backfill pode mudar totais: precheck, backup, comparação de contagens/somas e rollback de aplicação com schema expandido.
- Sync pode duplicar/sobrescrever dados: idempotência, versões, tombstones e testes multi-dispositivo.
- Refatoração ampla pode esconder regressões: fatias verticais pequenas e testes de caracterização antes de mover comportamento.
- Logout pode apagar trabalho offline: bloqueio/aviso explícito quando houver fila pendente.

## Implementation Checklist

- [x] Fase 1 — Baseline, rastreabilidade e testes de caracterização (tarefas 1.1–1.7).
- [x] Fase 2 — Fundação do monólito modular (tarefas 2.1–2.8).
- [x] Fase 3 — Schema versionado e integridade (tarefas 3.1–3.8).
- [x] Fase 4 — Identidade, autorização e superfície P0 (tarefas 4.1–4.10).
- [x] Fase 5 — Correções financeiras (tarefas 5.1–5.10).
- [ ] Fase 6 — Sincronização bidirecional (tarefas 6.1–6.9).
- [ ] Fase 7 — Confiabilidade e acessibilidade do front-end (tarefas 7.1–7.8).
- [ ] Fase 8 — Hardening operacional, desempenho e dependências (tarefas 8.1–8.8).
- [ ] Fase 9 — Gates, rollout e conclusão (tarefas 9.1–9.8).

## CodeRabbit Integration

**Story Type Analysis**

- Primary type: Security
- Secondary types: Architecture, Database, API, Frontend, Deployment
- Complexity: High — mudança transversal com migração de identidade, dados, sync e contratos.

**Specialized Agent Assignment**

- Primary: `@dev`, `@architect`
- Supporting: `@data-engineer`, `@ux-design-expert`, `@qa`, `@devops`

**Quality Gates**

- [ ] Pre-Commit (`@dev`): revisar mudanças não commitadas, executar testes focados e impedir CRITICAL.
- [ ] Pre-PR (`@devops`): validar compatibilidade, segurança, migrações e suíte completa.
- [ ] Pre-Deployment (`@devops`): validar configuração, secrets, backup/rollback e smoke tests.

**Self-Healing Configuration**

- Primary agent: `@dev` em light mode.
- Maximum iterations: 2.
- Timeout: 15 minutos.
- CRITICAL: auto-fix; HIGH: documentar e encaminhar; MEDIUM/LOW: registrar conforme gate de QA.

**Focus Areas**

- Autenticação, autorização, CSRF, enumeração, IDOR e isolamento de dados.
- Migrações reversíveis, ownership, constraints, índices e least privilege.
- Contratos HTTP, erros sanitizados, cancelamento, limites e idempotência.
- Acessibilidade, estados de erro, ciclo de dados locais e cache PWA.

## Dev Notes

### Authoritative Sources

- Motivação, escopo e capacidades: `openspec/changes/stabilize-core-platform/proposal.md`.
- Decisões arquiteturais, riscos e rollout: `openspec/changes/stabilize-core-platform/design.md`.
- Contratos verificáveis: `openspec/changes/stabilize-core-platform/specs/*/spec.md`.
- Sequência executável: `openspec/changes/stabilize-core-platform/tasks.md`.
- Regras do repositório: `AGENTS.md` e `.aiox-core/constitution.md`.

### Current Source Tree

- API atual: `backend/PoupaPlus.Api/Program.cs`.
- Domínio financeiro existente: `backend/PoupaPlus.Domain/Finance/`.
- Testes .NET existentes: `backend/PoupaPlus.Tests/`.
- PWA: `frontend/src/`, com dados em `frontend/src/data/` e fluxos em `frontend/src/features/`.
- Schema atual: `database/schema.sql`, também duplicado no startup da API.
- Orquestração local: `docker-compose.yml` e `docker-compose.local.yml`.

### Structural Notes

- Os documentos configurados em `docs/framework/` e `docs/architecture/` ainda não existem; esta story usa os artefatos OpenSpec como fonte arquitetural conforme `AGENTS.md`.
- `PoupaPlus.Domain` já existe; a tarefa 2.1 deve preservá-lo e criar somente as camadas/projetos ausentes.
- A integração ClickUp não está disponível nesta sessão; a story é rastreada localmente e no OpenSpec.
- Alterações preexistentes em `.aiox/project-status.yaml` e `.aiox/project-status.yaml.lock` não pertencem a esta story e não devem ser sobrescritas.

## Testing

- Backend: xUnit para domínio/use cases, PostgreSQL descartável para integração, testes de migração e testes de dependência arquitetural.
- Frontend: Vitest + Testing Library para domínio, dados e componentes; E2E para jornadas de identidade, CRUD, importação, sync e logout.
- Segurança: testes negativos de 401/403/404, CSRF, rate limit, IDOR, enumeração, ownership e logs sanitizados.
- Operação: validação de compose/imagens, health/readiness, headers, secrets, backup/restauração e smoke tests.
- Gates obrigatórios: `npm run lint`, `npm run typecheck`, `npm test`, `npm run build`, `dotnet build`, `dotnet test` e auditorias de dependências.

## Change Log

| Date | Version | Description | Author |
| --- | --- | --- | --- |
| 2026-07-15 | 1.0 | Story de estabilização criada a partir da mudança OpenSpec validada. | River (`@sm`) |
| 2026-07-15 | 1.0.1 | Desenvolvimento iniciado; status Approved → InProgress. | Dex (`@dev`) |
| 2026-07-15 | 1.1 | Fundação modular e migrações 001–003 implementadas e validadas. | Dex (`@dev`) |

| 2026-07-15 | 1.2 | Integridade, categorias canônicas, separação de roles e ciclo completo de migração concluídos. | Dex (`@dev`) |
| 2026-07-15 | 1.3 | Sessão server-side, cookie seguro, logout revogável e Data Protection persistente implementados. | Dex (`@dev`) |
| 2026-07-15 | 1.4 | Hash adaptativo com migração legada e recuperação segura com revogação de sessões concluídos. | Dex (`@dev`) |
| 2026-07-15 | 1.5 | Antiforgery autenticado, CORS restrito e rate limits por fluxo sensível implementados. | Dex (`@dev`) |
| 2026-07-20 | 1.6 | Identidade server-side, isolamento IDOR e políticas familiares de leitura e gestão concluídos. | Dex (`@dev`) |
| 2026-07-20 | 1.7 | Superfícies legadas de identidade/diretório removidas e convites familiares desacoplados de UUIDs de conta. | Dex (`@dev`) |
| 2026-07-20 | 1.8 | Assets públicos inseguros removidos; precache e upgrade do service worker protegidos por gate automatizado. | Dex (`@dev`) |
| 2026-07-22 | 1.9 | Fase 4 concluída com cobertura E2E HTTP negativa para identidade, CSRF, enumeração, IDOR, reset, rate limit e isolamento familiar. | Dex (`@dev`) |
| 2026-07-22 | 1.10 | Round trip dos quatro tipos financeiros e de `details` concluído em create, update, read, import e sync. | Dex (`@dev`) |
| 2026-07-22 | 1.11 | Insights corrigidos para comparar os conjuntos completos do mês civil atual e anterior, incluindo a virada de ano. | Dex (`@dev`) |
| 2026-07-22 | 1.12 | Projeção corrigida para usar rendas previsíveis e despesas fixas somente do período civil de referência selecionado. | Dex (`@dev`) |
| 2026-07-22 | 1.13 | Categorias de renda preservadas da criação/edição ao sync e PostgreSQL; realizado do orçamento de renda alinhado por categoria, tipo e mês. | Dex (`@dev`) |
| 2026-07-22 | 1.14 | Datas civis centralizadas em relógio injetável; defaults do formulário e mês do dashboard corrigidos para timezone local e virada de meia-noite. | Dex (`@dev`) |
| 2026-07-22 | 1.15 | Transações recentes ordenadas deterministicamente por ocorrência, criação e ID antes do limite e da paginação. | Dex (`@dev`) |
| 2026-07-22 | 1.16 | Importação CSV mantém erros acessíveis durante reset/cancelamento e distingue duplicidades por tipo financeiro. | Dex (`@dev`) |
| 2026-07-22 | 1.17 | Ciclo de categorias concluído com update/delete, bloqueio referencial atômico e manutenção offline acessível. | Dex (`@dev`) |
| 2026-07-22 | 1.18 | Promessa de orçamento automático inexistente removida; distribuição permanece explícita e o marcador legado é desativado nas gravações. | Dex (`@dev`) |
| 2026-07-22 | 1.19 | Fase 5 concluída com matriz de regressão financeira, ordenação unitária direta e contagens/somas pós-migração por classificação. | Dex (`@dev`) |

## Dev Agent Record

### Agent Model Used

Codex / GPT-5

### Debug Log References

- `dotnet build backend/PoupaPlus.slnx -m:1 -v:minimal`: aprovado; permanece o aviso NU1903 registrado para a tarefa 8.7.
- `dotnet test backend/PoupaPlus.Tests.Integration/PoupaPlus.Tests.Integration.csproj`: 71 testes aprovados com PostgreSQL 17 descartável, incluindo o E2E HTTPS de round trip dos quatro tipos financeiros, `details` e categorias aplicáveis de renda em create, update via sync, read e import.
- `dotnet test backend/PoupaPlus.Tests/PoupaPlus.Tests.csproj` e arquitetura: 73 testes unitários/API e 5 testes de arquitetura aprovados.
- Gates front-end aprovados: lint, typecheck, 77 testes Vitest e build Vite/PWA; permanece o warning de chunk de 864,35 kB para otimização posterior.
- Regressões encontradas e corrigidas: reader aberto no rollback de reset, ordem da constraint no backfill e empacotamento do fixture anonimizado.
- Regressão de componente confirma que orçamentos não exibem status nem controle de automação inexistente e que novas gravações desativam o campo legado.
- Matriz da fase 5 auditada em unit/application, integração/migração e componente; o ciclo baseline→atual preserva contagens e somas globais e por classificação presente.
- Gate PWA aprovado no build: precache reduzido de 32 para 8 entradas; verificação do bundle e simulação de upgrade confirmam exclusão/purga de `stitch` e Tailwind remoto, preservando caches seguros.
- CodeRabbit indisponível porque o serviço WSL configurado retornou `E_ACCESSDENIED`; o pre-commit aplicou degradação graciosa para revisão manual e gates locais completos.
- Verificação visual responsiva dos painéis CSV e categorias não pôde ser automatizada porque o runtime do navegador integrado falhou ao inicializar; o servidor local respondeu HTTP 200 e as regressões de componente cobrem alerta, cancelamento e seleção corrigida.

### Completion Notes List

- Fundação modular concluída com Domain, Application, Infrastructure, controllers `/api/v1`, adaptadores legados e repositories específicos; `Program.cs` não contém SQL nem regras financeiras.
- Endpoints de autenticação, sync, famílias, categorias, transações, importação, metas, rendas, resumo e projeção usam os mesmos use cases testáveis.
- Schema duplicado substituído por migrações SQL embutidas, ordenadas e checksummed, comando explícito `migrate`, lock consultivo e validação obrigatória da versão no startup.
- Backfill de `income` para `fixed_income` preserva contagens/somas; os quatro tipos são persistidos distintamente e um trigger temporário mantém rollback compatível ao normalizar escritas legadas.
- Schema expandido com `details`, versões, timestamps, tombstones, recibos de idempotência e `sync_changes` ordenado por cursor.
- Ownership, unicidade, integridade referencial composta e índices user-scoped são validados por prechecks atômicos e constraints reais.
- O catálogo de 20 categorias padrão passou a ter fonte única no servidor, com reconciliação de `Casa`/`Moradia` e referências locais preservadas.
- Migrações usam role separada; a API recebe somente DML/sequence usage, e o ciclo baseline→atual, rerun e rollback da aplicação foi testado.
- Login e registro em `/api/v1` emitem cookie `__Host-` Secure/HttpOnly/SameSite=Strict; `/account/me` usa claims protegidas e logout revoga a sessão persistida no PostgreSQL.
- Senhas novas usam PBKDF2-SHA256 versionado com salt aleatório; hashes legados são promovidos após login válido, e o reset usa token hasheado, curto, de uso único e revoga tokens/sessões anteriores.
- Todos os recursos protegidos derivam o proprietário de `ICurrentUser`; DTOs, queries, comandos e envelopes de sync não aceitam identidade do cliente.
- Upserts financeiros rejeitam colisões cross-user, deletes estrangeiros são indistinguíveis de recursos ausentes e o payload de sync ignora identidade forjada.
- Proprietários canônicos e membros `owner` gerenciam convites, papéis e remoções; membros comuns só leem, externos não recebem dados e o proprietário canônico é imutável.
- Mutações com sessão exigem `X-CSRF-TOKEN`; CORS de produção é allowlist HTTPS com credenciais, e login, registro, recuperação e sync possuem limites independentes com resposta 429/Retry-After.
- A superfície P0 foi exercitada fim a fim por processo HTTPS real com certificado efêmero fixado: respostas não enumeráveis, tokens de reset expirados/reutilizados, revogação de sessão, CSRF sem mutação, 429 antes de validar credenciais, IDOR e escalada familiar permanecem bloqueados.
- Transações preservam `fixed_income`, `variable_income`, `fixed_expense`, `variable_expense` e `details` do DTO ao domínio/SQL e de volta; importação e updates por sync usam o mesmo contrato, e os controllers `/api/v1` aceitam enums textuais do frontend.
- Insights financeiros recebem o snapshot completo do usuário ativo, em vez do subconjunto filtrado da tela, e comparam mês atual/anterior por calendário civil `YYYY-MM`, incluindo a virada dezembro→janeiro sem conversão por `Date`/UTC.
- A projeção usa todas as rendas previsíveis e somente despesas fixas do mês civil selecionado; UI, endpoints v1/legado, use case e domínio compartilham `year`/`month`, com consulta user-scoped limitada no repository e regressões de componente/aplicação/domínio.
- Formulários de criação e edição permitem categoria opcional também para rendas fixas/variáveis; a associação atravessa IndexedDB, sync, API, use case e PostgreSQL, e o orçamento soma uma única vez apenas rendas da categoria e do mês selecionados, sem misturar despesas.
- Datas civis usam um relógio front-end injetável e o calendário local do usuário; o formulário recalcula o default após salvar e cruzar meia-noite, enquanto o dashboard seleciona o mês local mesmo quando a data UTC já avançou.
- Transações são ordenadas sem mutar o snapshot por data de ocorrência decrescente, `createdAt` decrescente e ID crescente; o mesmo contrato protege a leitura do IndexedDB, os oito itens recentes e toda a paginação do dashboard.
- A importação CSV mantém feedback de arquivo inválido visível e anunciado mesmo após reset ou cancelamento do seletor; a chave de duplicidade inclui o tipo financeiro, preservando receitas e despesas semanticamente distintas com mesma data, descrição e valor.
- Categorias agora possuem update/delete em controller, use cases, repository e sync; a exclusão bloqueia atomicamente referências de transações/orçamentos com `409 CATEGORY_IN_USE`, enquanto o IndexedDB replica a regra e oferece confirmação e erro acessíveis.
- O orçamento deixou de exibir Automático/Manual e de oferecer o toggle sem comportamento; porcentagem, valor fixo e predefinições continuam explícitos, e create/update gravam isAutomatic como false por compatibilidade de contrato.
- A fase 5 possui cobertura rastreada para cada regressão; o ordenador recente tem teste unitário imutável direto e as migrações validam contagem/soma total, contagens por tipo e somas por classificação financeira presente.
- As rotas `/api/auth/local` e `/api/users`, seus use cases e operações de repositório foram removidos; convites familiares usam nome/email e nunca associam uma conta por UUID informado pelo cliente.
- Protótipos `frontend/public/stitch` deixaram o artefato público; screenshots documentais foram movidos para `docs/assets`, o cache Workbox foi versionado e o upgrade remove caches legados contendo protótipos ou scripts de styling executáveis remotos.

## File List

- `backend/PoupaPlus.Api/Authentication/HttpCurrentUser.cs`
- `backend/PoupaPlus.Tests/Api/HttpCurrentUserTests.cs`
- `backend/PoupaPlus.Tests/TestDoubles/CurrentUserStub.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/NpgsqlOwnershipIsolationTests.cs`
- `frontend/src/data/api.test.ts`
- `frontend/src/data/syncEngine.ts`
- `docs/stories/stabilize-core-platform.md`
- `docs/qa/stabilize-core-platform-baseline.md`
- `docs/qa/stabilize-core-platform-traceability.md`
- `database/fixtures/README.md`
- `database/fixtures/stabilization-snapshot.sql`
- `backend/PoupaPlus.slnx`
- `backend/PoupaPlus.Tests/Finance/StabilizationCharacterizationTests.cs`
- `backend/PoupaPlus.Tests.Integration/PoupaPlus.Tests.Integration.csproj`
- `backend/PoupaPlus.Tests.Integration/E2E/ApiProcess.cs`
- `backend/PoupaPlus.Tests.Integration/E2E/SecurityE2EClient.cs`
- `backend/PoupaPlus.Tests.Integration/E2E/SecurityNegativeE2ETests.cs`
- `backend/PoupaPlus.Tests.Integration/E2E/FinancialTransactionRoundTripE2ETests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/CurrentSchemaTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/PostgresFixture.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/RepresentativeRestoreTests.cs`
- `frontend/package.json`
- `frontend/package-lock.json`
- `frontend/src/stabilization.characterization.test.tsx`
- `frontend/src/features/imports/StatementImportPanel.tsx`
- `frontend/src/features/imports/StatementImportPanel.test.tsx`
- `frontend/src/features/imports/statementImport.ts`
- `frontend/src/features/imports/statementImport.test.ts`
- `frontend/src/time/clock.ts`
- `frontend/src/time/clock.test.ts`
- `frontend/src/domain/stabilization.characterization.test.ts`
- `frontend/src/domain/finance.ts`
- `frontend/src/domain/finance.test.ts`
- `frontend/src/domain/transactions.ts`
- `frontend/src/domain/transactions.test.ts`
- `frontend/src/features/dashboard/Dashboard.tsx`
- `frontend/src/features/dashboard/Dashboard.test.tsx`
- `frontend/src/features/transactions/TransactionForm.tsx`
- `frontend/src/features/transactions/TransactionForm.test.tsx`
- `openspec/changes/stabilize-core-platform/proposal.md`
- `openspec/changes/stabilize-core-platform/design.md`
- `openspec/changes/stabilize-core-platform/tasks.md`
- `openspec/changes/stabilize-core-platform/specs/financial-data-correctness/spec.md`
- `openspec/changes/stabilize-core-platform/specs/frontend-reliability-accessibility/spec.md`
- `openspec/changes/stabilize-core-platform/specs/modular-backend-architecture/spec.md`
- `openspec/changes/stabilize-core-platform/specs/production-operational-hardening/spec.md`
- `openspec/changes/stabilize-core-platform/specs/reliable-offline-sync/spec.md`
- `openspec/changes/stabilize-core-platform/specs/secure-account-access/spec.md`
- `openspec/changes/stabilize-core-platform/specs/tenant-data-authorization/spec.md`

- `backend/PoupaPlus.Api/ApiAssemblyMarker.cs`
- `backend/PoupaPlus.Api/Contracts/LegacyApiContracts.cs`
- `backend/PoupaPlus.Api/Controllers/V1/AuthenticationController.cs`
- `backend/PoupaPlus.Api/Authentication/SessionAuthentication.cs`
- `backend/PoupaPlus.Api/Controllers/V1/AccountController.cs`
- `backend/PoupaPlus.Api/Controllers/V1/CategoriesController.cs`
- `backend/PoupaPlus.Api/Controllers/V1/FinanceController.cs`
- `backend/PoupaPlus.Api/Controllers/V1/GoalsController.cs`
- `backend/PoupaPlus.Api/Controllers/V1/HealthController.cs`
- `backend/PoupaPlus.Api/Controllers/V1/HouseholdsController.cs`
- `backend/PoupaPlus.Api/Controllers/V1/PredictableIncomesController.cs`
- `backend/PoupaPlus.Api/Controllers/V1/StatementImportsController.cs`
- `backend/PoupaPlus.Api/Controllers/V1/SyncController.cs`
- `backend/PoupaPlus.Api/Controllers/V1/TransactionsController.cs`
- `backend/PoupaPlus.Api/Dockerfile`
- `backend/PoupaPlus.Api/Middleware/CorrelationIdMiddleware.cs`
- `backend/PoupaPlus.Api/Middleware/ExceptionHandlingMiddleware.cs`
- `backend/PoupaPlus.Api/PoupaPlus.Api.csproj`
- `backend/PoupaPlus.Api/Program.cs`
- `backend/PoupaPlus.Api/Services/PasswordResetEmailSender.cs`
- `backend/PoupaPlus.Api/Validation/ValidationEndpointFilter.cs`
- `backend/PoupaPlus.Application/Abstractions/IClock.cs`
- `backend/PoupaPlus.Application/Abstractions/ICurrentUser.cs`
- `backend/PoupaPlus.Application/ApplicationAssemblyMarker.cs`
- `backend/PoupaPlus.Application/Authentication/AuthenticationContracts.cs`
- `backend/PoupaPlus.Application/Authentication/AuthenticationUseCases.cs`
- `backend/PoupaPlus.Application/Budgets/BudgetUseCases.cs`
- `backend/PoupaPlus.Application/Authentication/AccountSessionUseCases.cs`
- `backend/PoupaPlus.Application/Categories/CategoryRequests.cs`
- `backend/PoupaPlus.Application/Categories/CreateCategory.cs`
- `backend/PoupaPlus.Application/Categories/ListCategories.cs`
- `backend/PoupaPlus.Application/Common/ApplicationError.cs`
- `backend/PoupaPlus.Application/Common/Result.cs`
- `backend/PoupaPlus.Application/Common/Validation.cs`
- `backend/PoupaPlus.Application/Finance/FinancialQueryUseCases.cs`
- `backend/PoupaPlus.Domain/Finance/FinanceCalculator.cs`
- `backend/PoupaPlus.Application/Goals/GoalUseCases.cs`
- `backend/PoupaPlus.Application/Health/GetHealthStatus.cs`
- `backend/PoupaPlus.Application/Households/HouseholdUseCases.cs`
- `backend/PoupaPlus.Application/Persistence/IUnitOfWork.cs`
- `backend/PoupaPlus.Application/Persistence/RepositoryContracts.cs`
- `backend/PoupaPlus.Application/PoupaPlus.Application.csproj`
- `backend/PoupaPlus.Application/PredictableIncomes/PredictableIncomeUseCases.cs`
- `backend/PoupaPlus.Application/Sync/PushSyncBatch.cs`
- `backend/PoupaPlus.Application/Transactions/TransactionUseCases.cs`
- `backend/PoupaPlus.Domain/Accounts/Account.cs`
- `backend/PoupaPlus.Domain/Finance/Budget.cs`
- `backend/PoupaPlus.Domain/Finance/TransactionRecord.cs`
- `backend/PoupaPlus.Domain/Accounts/AccountSession.cs`
- `backend/PoupaPlus.Domain/Households/Household.cs`
- `backend/PoupaPlus.Domain/Households/HouseholdMember.cs`
- `backend/PoupaPlus.Domain/Sync/SyncReceipt.cs`
- `backend/PoupaPlus.Infrastructure/Health/PostgresReadinessProbe.cs`
- `backend/PoupaPlus.Infrastructure/InfrastructureAssemblyMarker.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/DatabaseOptions.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/Migrations/Scripts/001_baseline.sql`
- `backend/PoupaPlus.Infrastructure/Persistence/Migrations/Scripts/002_preserve_transaction_kinds.sql`
- `backend/PoupaPlus.Infrastructure/Persistence/Migrations/Scripts/003_add_sync_metadata_and_transaction_details.sql`
- `backend/PoupaPlus.Infrastructure/Persistence/Migrations/SqlMigrationRunner.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/Migrations/Scripts/004_enforce_ownership_integrity.sql`
- `backend/PoupaPlus.Infrastructure/Persistence/Migrations/Scripts/005_consolidate_default_categories.sql`
- `backend/PoupaPlus.Infrastructure/Persistence/Migrations/Scripts/006_support_legacy_income_rollback.sql`
- `backend/PoupaPlus.Infrastructure/Persistence/NpgsqlConnectionFactory.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/Migrations/Scripts/007_add_account_sessions.sql`
- `backend/PoupaPlus.Infrastructure/Persistence/Repositories/NpgsqlAccountSessionRepository.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/NpgsqlUnitOfWork.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/Queries/NpgsqlFinancialQueryService.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/Repositories/NpgsqlAuthenticationRepository.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/Repositories/NpgsqlBudgetRepository.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/Repositories/NpgsqlCategoryRepository.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/Repositories/NpgsqlGoalRepository.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/Repositories/NpgsqlHouseholdRepository.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/Repositories/NpgsqlPredictableIncomeRepository.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/Repositories/NpgsqlSyncRepository.cs`
- `backend/PoupaPlus.Infrastructure/Persistence/Repositories/NpgsqlTransactionRepository.cs`
- `backend/PoupaPlus.Infrastructure/PoupaPlus.Infrastructure.csproj`
- `backend/PoupaPlus.Infrastructure/Security/LegacySha256PasswordHasher.cs`
- `backend/PoupaPlus.Infrastructure/Security/RecoveryTokenGenerator.cs`
- `backend/PoupaPlus.Infrastructure/Time/SystemClock.cs`
- `backend/PoupaPlus.Tests.Architecture/ApplicationBoundaryTests.cs`
- `backend/PoupaPlus.Tests.Architecture/DependencyRulesTests.cs`
- `backend/PoupaPlus.Tests.Architecture/PoupaPlus.Tests.Architecture.csproj`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/NpgsqlAuthenticationRepositoryTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/NpgsqlCategoryRepositoryTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/NpgsqlCompositionTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/NpgsqlHouseholdRepositoryTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/NpgsqlPlanningRepositoryTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/NpgsqlSyncCompositionTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/NpgsqlTransactionRepositoryTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/SqlMigrationRunnerTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/SyncMetadataMigrationTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/TransactionKindMigrationTests.cs`
- `backend/PoupaPlus.Tests/Api/CategoriesControllerTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/DefaultCategoryMigrationTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/FullMigrationLifecycleTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/OwnershipIntegrityMigrationTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/OwnershipIntegrityPrecheckTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/RuntimeDatabasePrivilegesTests.cs`
- `database/bootstrap/provision-runtime-role.sh`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/NpgsqlAccountSessionRepositoryTests.cs`
- `backend/PoupaPlus.Tests/Api/AuthenticationControllerSessionTests.cs`
- `backend/PoupaPlus.Tests/Api/SessionAuthenticationTests.cs`
- `backend/PoupaPlus.Tests/Application/AccountSessionUseCaseTests.cs`
- `backend/PoupaPlus.Tests/Api/MiddlewareTests.cs`
- `backend/PoupaPlus.Tests/Application/AuthenticationUseCaseTests.cs`
- `backend/PoupaPlus.Tests/Application/CategoryUseCaseTests.cs`
- `backend/PoupaPlus.Tests/Application/GetHealthStatusTests.cs`
- `backend/PoupaPlus.Tests/Application/FinancialQueryUseCaseTests.cs`
- `backend/PoupaPlus.Tests/Application/HouseholdUseCaseTests.cs`
- `backend/PoupaPlus.Tests/Application/PlanningUseCaseTests.cs`
- `backend/PoupaPlus.Tests/Application/ResultTests.cs`
- `backend/PoupaPlus.Tests/Application/TransactionUseCaseTests.cs`
- `backend/PoupaPlus.Tests/PoupaPlus.Tests.csproj`
- `docker-compose.yml`
- `openspec/changes/stabilize-core-platform/.openspec.yaml`
- `README.md`
- `docs/operations/database-access.md`
- `frontend/src/App.tsx`
- `frontend/src/data/api.ts`
- `docs/operations/session-keys.md`
- `frontend/src/data/db.ts`
- `frontend/src/data/db.test.ts`
- `frontend/src/data/defaultCategories.test.ts`
- `frontend/src/features/categories/CategorySettingsPanel.tsx`
- `frontend/src/features/categories/CategorySettingsPanel.test.tsx`
- `frontend/src/data/categoryLifecycle.test.ts`
- `frontend/src/styles.css`
- `backend/PoupaPlus.Application/Categories/UpdateCategory.cs`
- `backend/PoupaPlus.Application/Categories/CategoryInputValidation.cs`
- `backend/PoupaPlus.Application/Categories/DeleteCategory.cs`
- `frontend/src/features/planning/PlanningForms.tsx`
- `backend/PoupaPlus.Infrastructure/Security/VersionedPasswordHasher.cs`
- `backend/PoupaPlus.Infrastructure/Security/RecoveryTokenHasher.cs`
- `backend/PoupaPlus.Tests/Infrastructure/VersionedPasswordHasherTests.cs`
- `backend/PoupaPlus.Tests/Infrastructure/RecoverySecurityTests.cs`
- `backend/PoupaPlus.Tests.Integration/Infrastructure/LegacyPasswordUpgradeIntegrationTests.cs`
- `backend/PoupaPlus.Api/Security/ApiRequestSecurity.cs`
- `backend/PoupaPlus.Api/Controllers/V1/AntiforgeryController.cs`
- `backend/PoupaPlus.Tests/Api/RequestSecurityTests.cs`
- `backend/PoupaPlus.Api/PoupaPlus.Api.http`
- `frontend/src/domain/types.ts`
- `frontend/src/features/sharing/SharingPanel.tsx`
- `frontend/src/features/sharing/SharingPanel.test.tsx`
- `database/schema.sql` (removido; substituído por migrações versionadas)

- `frontend/vite.config.ts`
- `frontend/vite.config.js`
- `frontend/public/pwa-cache-migration-v2.js`
- `frontend/scripts/verify-pwa-assets.mjs`
- `frontend/public/stitch/` (removido; screenshots documentais preservados fora de `public`)
- `docs/assets/main-dashboard.png`
- `docs/assets/transactions-screen.png`
- `docs/assets/goals-screen.png`
- `docs/assets/imports-sharing.png`

## QA Results

- Pending implementation and QA review.
