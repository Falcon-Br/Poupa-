## 1. Baseline, escopo e rede de segurança

- [x] 1.1 Criar `docs/stories/stabilize-core-platform.md` com escopo, não-objetivos, critérios de aceite, riscos, checklist e file list desta mudança.
- [x] 1.2 Registrar o baseline reproduzível de build, lint, typecheck, testes .NET/front-end, auditorias de dependências e imagens/serviços locais antes das alterações.
- [x] 1.3 Mapear cada requisito das sete specs para pelo menos um teste automatizado ou verificação operacional e classificar os achados em P0, P1 e P2.
- [x] 1.4 Adicionar testes de caracterização para classificação financeira, detalhes, comparação mensal, projeção, orçamento de renda e categorias atuais.
- [x] 1.5 Criar harness de integração do back-end com PostgreSQL descartável, migrações reais, fixtures isoladas por usuário e limpeza determinística.
- [x] 1.6 Adicionar testes de caracterização front-end para fila de sync, datas locais, ordenação recente, importação CSV e estados de erro.
- [x] 1.7 Preparar backup anonimizado/fixture representativa e ensaiar restauração para validar backfills e rollback sem usar dados de produção em testes.

## 2. Fundação do monólito modular

- [x] 2.1 Criar projetos `PoupaPlus.Domain`, `PoupaPlus.Application`, `PoupaPlus.Infrastructure`, `Tests.Unit`, `Tests.Integration` e `Tests.Architecture`, mantendo `PoupaPlus.Api` como composition root.
- [x] 2.2 Configurar referências direcionais e testes de arquitetura que falhem para dependências proibidas entre Domain, Application, Infrastructure e Api.
- [x] 2.3 Definir primitivas de Application para resultados, validação, usuário atual, relógio, unit of work e erros esperados sem dependência HTTP.
- [x] 2.4 Definir repositories específicos e query services para contas, famílias, transações, categorias, metas, orçamentos, rendas e sync; não criar `IRepository<T>` genérico.
- [x] 2.5 Implementar composição Npgsql/Infrastructure com connection factory, transações, cancellation tokens e command timeouts configuráveis.
- [x] 2.6 Configurar middleware global de exceção, ProblemDetails, validação e correlação, garantindo que respostas não incluam mensagens internas ou SQL.
- [x] 2.7 Introduzir controllers `/api/v1` finos e uma adaptação temporária das rotas existentes que invoque os mesmos use cases seguros.
- [x] 2.8 Migrar cada endpoint para uma fatia controller → use case → domain → repository e remover SQL/regra de negócio do `Program.cs` após cobertura equivalente.

## 3. Schema versionado e integridade dos dados

- [x] 3.1 Implementar runner de migrações SQL ordenadas com tabela de histórico, comando explícito e validação da versão requerida pelo runtime.
- [x] 3.2 Converter o schema atual em baseline versionado e remover criação/alteração automática e tratamento silencioso de falhas de schema no startup da API.
- [x] 3.3 Criar precheck, migração, backfill e validação para preservar os quatro tipos de transação, atualizando constraints e índices necessários.
- [x] 3.4 Migrar o campo `details` e metadados de versão, cursor, tombstone e idempotência necessários aos contratos de transação e sync.
- [x] 3.5 Adicionar/validar FKs, ownership, unicidade e índices para impedir registros órfãos, acesso transversal e consultas user-scoped lentas.
- [x] 3.6 Consolidar categorias padrão em uma única fonte e migrar divergências entre categorias criadas no front-end e no servidor sem duplicar registros.
- [x] 3.7 Separar credenciais de migração e runtime, testar que o runtime não possui DDL e documentar bootstrap/rotação sem valores padrão.
- [x] 3.8 Adicionar testes de migração do baseline até a versão atual, rerun idempotente, validação de contagens/somas e compatibilidade de rollback da aplicação.

## 4. Identidade, autorização e superfície P0

- [x] 4.1 Implementar login, logout e `/api/v1/account/me` com sessão em cookie Secure/HttpOnly/SameSite, rotação e Data Protection persistente.
- [x] 4.2 Substituir SHA-256 por hasher adaptativo versionado e implementar upgrade transparente do hash legado após login válido.
- [x] 4.3 Reimplementar recuperação de senha com token aleatório hasheado, expiração, uso único, resposta não enumerável e invalidação de tokens/sessões anteriores.
- [x] 4.4 Configurar antiforgery para mutações, CORS restrito e rate limits distintos para login, registro, recuperação e sincronização.
- [x] 4.5 Remover `userId` de DTOs/queries user-scoped e obter identidade de `ICurrentUser` em todos os use cases e repositories.
- [x] 4.6 Aplicar ownership no SQL e testes negativos a transações, categorias, metas, orçamentos, rendas e quaisquer demais recursos financeiros.
- [x] 4.7 Implementar políticas de papel familiar para leitura, convite, alteração de papel e remoção, com testes de escalada e acesso por não membro.
- [x] 4.8 Remover/restringir `/api/auth/local`, diretório público `/api/users` e associação arbitrária por UUID, preservando apenas fluxos autenticados necessários.
- [x] 4.9 Remover `frontend/public/stitch`, referências a scripts remotos e entradas de precache; versionar o service worker para purgar caches antigos.
- [x] 4.10 Cobrir autenticação, CSRF, enumeração, IDOR, reset, rate limit e isolamento familiar com testes de integração e E2E negativos.

## 5. Correção dos dados e cálculos financeiros

- [x] 5.1 Atualizar domínio, DTOs, mappings e repositories para round trip dos quatro tipos financeiros e de `details`, incluindo create/update/read/import/sync.
- [x] 5.2 Corrigir insights para consultar e comparar conjuntos completos do mês atual e anterior com timezone/calendário definidos.
- [x] 5.3 Corrigir a projeção existente para usar rendas previsíveis e despesas fixas do período de referência, eliminando a soma de todo histórico.
- [x] 5.4 Manter categoria em lançamentos de renda aplicáveis e alinhar formulário, API e cálculo de realizado dos orçamentos de renda.
- [x] 5.5 Criar helper de data civil com relógio injetável e substituir defaults baseados em `toISOString()` ou data capturada no carregamento do módulo.
- [x] 5.6 Corrigir ordenação/double reverse para que listas recentes usem data decrescente e desempate estável.
- [x] 5.7 Corrigir feedback de CSV para manter erros visíveis e incluir direção/tipo na chave de duplicidade, com testes de renda e despesa iguais.
- [x] 5.8 Completar manutenção de categorias já prevista, incluindo update/delete e regra referencial explícita para categorias em uso.
- [x] 5.9 Remover ou renomear controles que prometem automação inexistente, sem implementar uma nova automação nesta mudança.
- [x] 5.10 Adicionar testes unitários, de integração e componentes para cada regressão financeira e validar contagens/somas após migração.

## 6. Sincronização offline bidirecional

- [ ] 6.1 Definir e implementar contratos versionados de push/pull com `queueItemId`, cursor opaco, versão de entidade, tombstones e resultados por item.
- [ ] 6.2 Implementar pull inicial e incremental user-scoped para reconstruir em cache vazio todos os dados suportados pelo modo offline.
- [ ] 6.3 Implementar push idempotente por usuário/item com lote, body e timeout limitados, mantendo transação e resposta explícitas por item.
- [ ] 6.4 Implementar detecção de versão obsoleta e resposta de conflito com estado autoritativo, sem sobrescrita silenciosa.
- [ ] 6.5 Compactar a fila no cliente, cancelar create+delete não enviados, podar confirmações e manter falhas/conflitos com retry ou descarte explícito.
- [ ] 6.6 Integrar bootstrap, push, pull e reconciliação ao ciclo de sessão/reconexão sem misturar filas ou dados de usuários diferentes.
- [ ] 6.7 Corrigir o modelo de status para contabilizar pending, in-flight, failed e conflicts e impedir “Tudo sincronizado” quando houver erro.
- [ ] 6.8 Definir retenção de tombstones com base no período offline suportado e adicionar limpeza segura que não quebre cursores ativos.
- [ ] 6.9 Criar testes multi-dispositivo, retry após resposta perdida, conflito concorrente, cache limpo, lote misto, limites e troca de usuário.

## 7. Confiabilidade e acessibilidade do front-end

- [ ] 7.1 Centralizar cliente HTTP, sessão e antiforgery, remover identidade enviada pelo cliente e tratar 401/403/409/422/429 com ações coerentes.
- [ ] 7.2 Concluir o fluxo existente de solicitar e redefinir senha contra o contrato seguro, com resultado não enumerável e estados de expiração/reuso.
- [ ] 7.3 Padronizar loading/empty/error/success/submitting em formulários e páginas existentes e impedir duplo submit de renda, família e demais mutações.
- [ ] 7.4 Criar primitivo acessível de dialog com nome, foco inicial, focus trap, Escape e restauração, migrando todos os modais atuais.
- [ ] 7.5 Corrigir labels, `name`, `required`, autocomplete, associação de erros e navegação por teclado de selects, calendário e tabs.
- [ ] 7.6 Isolar IndexedDB, fila e caches por usuário; remover credenciais reutilizáveis e implementar logout/troca de usuário com proteção para trabalho pendente.
- [ ] 7.7 Extrair sessão, API, sync, persistência e relógio de páginas/componentes grandes e dividir dashboard/formulários em limites testáveis.
- [ ] 7.8 Adicionar testes de componentes para falhas/teclado/foco e jornadas E2E de login, recuperação, CRUD financeiro, importação, sync e logout.

## 8. Hardening operacional, desempenho e dependências

- [ ] 8.1 Validar configuração de produção no startup e falhar sem secrets, origins, proxy confiável, chaves persistentes ou conexão explícita; remover fallbacks de desenvolvimento.
- [ ] 8.2 Configurar CSP, HSTS, nosniff, Referrer-Policy, Permissions-Policy, cookies e forwarding headers e verificar os headers em smoke test.
- [ ] 8.3 Separar liveness/readiness e retornar HTTP 503 quando banco, migração requerida ou outra dependência obrigatória não estiver pronta.
- [ ] 8.4 Sanitizar logs e métricas, adicionar correlação/latência/resultado e sinais agregados de auth/sync sem PII financeira, tokens, links ou secrets.
- [ ] 8.5 Mover agregações, filtros e paginação de dashboard/relatórios para queries no banco e medir planos/latência com volume representativo.
- [ ] 8.6 Configurar limites de body/lote, timeouts, cancellation e graceful shutdown e testar sobrecarga e cancelamento.
- [ ] 8.7 Atualizar Microsoft.OpenApi e demais dependências vulneráveis/outdated, executar auditorias .NET/npm e registrar qualquer exceção temporária aprovada.
- [ ] 8.8 Endurecer imagens para usuário não-root, reduzir artefatos/capabilities e separar rede de produção sem publicar PostgreSQL externamente.

## 9. Gates, rollout e conclusão

- [ ] 9.1 Executar migrações e backfills em cópia representativa, comparar contagens/somas/tipos/detalhes e medir duração antes da janela de rollout.
- [ ] 9.2 Executar lint, typecheck, testes front-end, testes .NET unitários/integrados/arquitetura/E2E e builds com zero falha e tratar flakiness.
- [ ] 9.3 Executar revisão de segurança negativa para autenticação, autorização, CSRF, rate limit, headers, secrets, logs, sync e dependências.
- [ ] 9.4 Construir as imagens finais e executar smoke tests de cadastro/login/reset, CRUD, relatório, importação, offline/pull/conflito, health e migração.
- [ ] 9.5 Verificar backup/restauração e ensaiar rollback de aplicação mantendo schema expandido compatível; documentar decisão de abortar rollout.
- [ ] 9.6 Fazer rollout monitorado acompanhando erros, latência, login/reset, 401/403/429, fila, falhas e conflitos de sync antes de ampliar tráfego.
- [ ] 9.7 Remover adaptadores de rotas legadas após confirmar ausência de uso e repetir testes de contrato e segurança.
- [ ] 9.8 Atualizar checklist e file list da story, marcar evidências por requisito, sincronizar as specs estáveis e somente arquivar a mudança após validação final.
