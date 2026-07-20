## Why

O produto possui falhas críticas de autenticação, autorização e sincronização que permitem acesso indevido a dados e perda de consistência entre dispositivos, além de bugs financeiros que podem apresentar valores incorretos ao usuário. A estabilização precisa preceder novas funcionalidades para estabelecer uma base segura, testável e sustentável para a evolução do Poupa+.

## What Changes

- Reestruturar o back-end como monólito modular, separando API, Application, Domain e Infrastructure, com controllers HTTP, application services/use cases e repositories orientados a agregados.
- **BREAKING** substituir a identidade informada pelo cliente (`userId` em query/body) por sessão autenticada em cookie seguro e identidade derivada no servidor.
- **BREAKING** remover ou restringir endpoints inseguros de identidade local, enumeração de usuários e associação arbitrária a famílias; aplicar autorização por proprietário e por papel em toda operação.
- Migrar senhas para KDF apropriada, proteger recuperação de senha, aplicar rate limiting, antiforgery, headers de segurança e respostas de erro padronizadas sem exposição de detalhes internos.
- Tornar o schema evolutivo por migrações versionadas e corrigir a persistência de tipos de transação, detalhes, categorias padrão, vínculos de propriedade e papéis de banco.
- Tornar a sincronização bidirecional, idempotente, limitada e recuperável, com compactação da fila offline, conflitos explícitos e feedback correto de itens pendentes ou falhos.
- Corrigir cálculos e fluxos existentes: comparação mensal, projeção de gastos, orçamento de renda, ordenação de transações, datas locais, importação CSV e estados de formulários.
- Padronizar estados de carregamento, erro e sucesso e completar acessibilidade de modais, formulários, seletores e navegação por teclado.
- Endurecer execução e entrega com health/readiness corretos, limites operacionais, observabilidade, containers e configuração de produção fail-closed, auditoria de dependências e testes automatizados.
- Excluir desta mudança novas funcionalidades de produto, incluindo novas automações financeiras, novos relatórios, integrações e mudanças de proposta de valor; elas serão priorizadas após a estabilização.

## Capabilities

### New Capabilities

- `secure-account-access`: autenticação por sessão, credenciais seguras, recuperação de senha, proteção contra abuso e contratos seguros de conta.
- `tenant-data-authorization`: isolamento de dados por usuário/família e autorização baseada em propriedade e papéis.
- `reliable-offline-sync`: sincronização bidirecional, idempotência, resolução de conflitos, limites de lote e recuperação da fila offline.
- `financial-data-correctness`: persistência e cálculos financeiros consistentes para transações, categorias, orçamentos, projeções, datas e importações.
- `modular-backend-architecture`: limites entre API, Application, Domain e Infrastructure, repositories específicos, migrações e contratos de erro/validação.
- `frontend-reliability-accessibility`: estados previsíveis, formulários resistentes a falhas, acessibilidade de componentes interativos e armazenamento local seguro.
- `production-operational-hardening`: configuração fail-closed, segurança HTTP, health/readiness, limites, observabilidade, containers e gates de dependências.

### Modified Capabilities

Nenhuma. Ainda não há specs estáveis em `openspec/specs/`; esta mudança formaliza os contratos de estabilização sem ampliar o produto.

## Impact

- Back-end: composição da API, autenticação, endpoints, DTOs, domínio, acesso PostgreSQL, schema/migrações, sincronização, health checks e testes.
- Front-end/PWA: sessão, cliente HTTP, IndexedDB, service worker/cache, fila de sincronização, formulários, dashboard, relatórios, importação e componentes acessíveis.
- Banco e operação: migrações compatíveis, backfill de dados, papéis separados para migração/runtime, secrets, proxy/headers, imagens de container e procedimento de rollback.
- Compatibilidade: o front-end e a API precisam ser implantados de forma coordenada; rotas antigas poderão existir apenas como adaptação temporária e sem aceitar identidade fornecida pelo cliente.
- Dependências: atualização de pacotes vulneráveis e possível adoção de componentes mínimos para KDF, migrações, validação e testes de integração.
