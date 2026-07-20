## Context

O Poupa+ é hoje um monólito .NET com acesso PostgreSQL concentrado na composição da API e uma PWA React offline-first. O levantamento encontrou autenticação apenas nominal, identidade confiada ao cliente, autorização por objeto incompleta, schema duplicado, sincronização somente de envio, divergências entre modelo e banco e cálculos financeiros incorretos. A cobertura automatizada atual protege apenas uma fração da lógica e não há testes de integração de segurança ou persistência.

Esta mudança é transversal e será executada sem liberar novas funcionalidades. A aplicação permanecerá um monólito implantável, com migração incremental para limites internos claros e implantação coordenada de API, front-end e banco.

## Goals / Non-Goals

**Goals:**

- Eliminar os caminhos P0 de acesso não autenticado, IDOR, tomada de conta e vazamento de dados.
- Preservar dados financeiros e produzir cálculos consistentes em todos os dispositivos.
- Implantar sincronização bidirecional e recuperável sem perder a experiência offline-first.
- Estabelecer arquitetura testável com controllers, application services/use cases, domain e repositories específicos.
- Substituir alterações de schema em runtime por migrações versionadas e reversíveis.
- Padronizar contratos HTTP, validação, erros, observabilidade e critérios de produção.
- Melhorar confiabilidade e acessibilidade dos fluxos já existentes.

**Non-Goals:**

- Criar novas automações financeiras, integrações bancárias, relatórios, notificações ou recursos sociais.
- Adotar microserviços, CQRS/MediatR, event sourcing ou um barramento de mensagens.
- Reescrever a persistência em Entity Framework ou trocar PostgreSQL.
- Criar autenticação para clientes públicos/mobile; o alvo desta etapa é a PWA same-origin.
- Implementar criptografia client-side como substituto de controles contra XSS; dados locais serão minimizados, isolados e removidos no encerramento da sessão.

## Decisions

### 1. Monólito modular com dependências direcionais

O back-end será separado em `PoupaPlus.Api`, `PoupaPlus.Application`, `PoupaPlus.Domain` e `PoupaPlus.Infrastructure`, além de projetos de testes unitários, de integração e de arquitetura. `Api` depende de `Application`; `Application` depende de `Domain`; `Infrastructure` implementa contratos de `Application` e conhece `Domain`; `Domain` não depende das demais camadas. A API será o composition root.

Isso mantém uma única implantação e reduz o risco da estabilização, enquanto torna regras e acesso a dados testáveis. Microserviços foram rejeitados por aumentarem custo operacional e consistência distribuída sem necessidade atual.

### 2. Controllers finos, use cases explícitos e repositories específicos

Controllers cuidarão apenas de HTTP, autenticação, binding e tradução de resultados. Application services/use cases orquestrarão autorização, transações e regras. Invariantes ficarão no domínio. Repositories serão definidos por agregado ou consulta (`ITransactionRepository`, `IBudgetRepository`, etc.), com `IUnitOfWork` para fronteiras transacionais.

Um `IRepository<T>` genérico foi rejeitado porque esconderia consultas, limites de propriedade e semântica transacional. O acesso continuará com Npgsql e poderá usar Dapper apenas para mapeamento/consultas; uma troca de ORM não faz parte da estabilização.

### 3. Sessão same-origin em cookie e identidade derivada no servidor

A PWA usará sessão autenticada em cookie `Secure`, `HttpOnly` e `SameSite`, com chaves de Data Protection persistentes e rotação configurada. Endpoints autenticados obterão o usuário exclusivamente das claims. DTOs e rotas user-scoped deixarão de aceitar `userId`. Operações mutáveis exigirão token antiforgery.

JWT armazenado no navegador foi rejeitado por ampliar exposição a XSS e complexidade de renovação. OIDC/JWT poderá ser avaliado quando houver um cliente externo real.

### 4. Credenciais e recuperação endurecidas com migração progressiva

Novas senhas usarão o hasher adaptativo suportado pela plataforma, com parâmetros versionados. Hashes SHA-256 existentes serão atualizados após login válido, sem armazenar ou registrar senha. Recuperação usará tokens aleatórios armazenados somente como hash, uso único, expiração curta, resposta indistinguível para e-mails existentes e inexistentes, invalidação de tokens/sessões anteriores e rate limiting.

### 5. Autorização por recurso e família em todas as fronteiras

Todo acesso será filtrado por usuário proprietário ou associação familiar válida no próprio comando SQL, e não apenas validado após carregar o objeto. Papéis familiares serão políticas explícitas; somente um papel autorizado poderá convidar, alterar papel ou remover membro. Endpoints públicos de diretório de usuários e identidade local serão removidos. Respostas não revelarão a existência de recursos de outro usuário.

### 6. Migrações SQL versionadas como única fonte de schema

O schema embutido em `Program.cs` e o schema manual paralelo serão substituídos por scripts SQL ordenados e uma tabela de histórico, executados por um runner de migração antes da aplicação. O usuário runtime terá apenas DML necessário; um usuário separado executará DDL. Cada alteração de dados terá precheck, backfill, validação e estratégia compatível expand/contract.

Inicialização automática com DDL e falha silenciosa foi rejeitada por tornar deploy e rollback não determinísticos.

### 7. Protocolo de sincronização bidirecional e idempotente

O servidor oferecerá cursor incremental para pull e aceitará push em lotes limitados. Cada item terá `queueItemId`, versão/base conhecida e resultado individual. Uma chave idempotente por usuário impedirá reaplicação. Conflitos usarão versão/`updatedAt` do servidor, retornando estado suficiente para reconciliação; exclusões usarão tombstones durante uma janela definida.

No cliente, operações consecutivas sobre a mesma entidade serão compactadas; criar e excluir antes do primeiro envio elimina ambas. Itens confirmados serão podados, itens falhos permanecerão visíveis e retentáveis. “Tudo sincronizado” somente será mostrado quando não houver pendências nem falhas.

### 8. Contrato único para dados e cálculos financeiros

Tipos de transação serão persistidos sem colapso entre renda/despesa fixa e variável. `details`, categoria e metadados de sincronização participarão de create, read, pull e import. Comparações mensais receberão o conjunto necessário para mês atual e anterior. A projeção existente usará apenas despesas fixas do mês de referência e rendas previsíveis, nunca a soma acumulada de todos os meses.

Orçamentos de renda manterão categoria, alinhando o formulário ao modelo atual. Categorias padrão terão uma única definição e manutenção com regras referenciais. Datas civis serão criadas por relógio local injetável, sem `toISOString()` como fonte de data do usuário.

### 9. Contratos HTTP e operação previsíveis

A API terá rotas `/api/v1`, validação central, `ProblemDetails`, middleware de exceção sem `exception.Message`, `CancellationToken`, timeout de comandos e limites de body/lote. Agregações de dashboard e relatórios serão executadas no banco. Liveness verificará processo; readiness verificará dependências e responderá status não saudável com HTTP 503.

Uma adaptação temporária das rotas antigas poderá encaminhar para os mesmos use cases durante uma versão, mas nunca continuará aceitando identidade do cliente.

### 10. Front-end modular e acessível sem ampliar o produto

Sessão, API, sync, relógio e persistência serão encapsulados em módulos; páginas e fluxos grandes serão extraídos em componentes testáveis. Um primitivo de dialog cuidará de foco inicial, trap, Escape e restauração. Formulários terão semântica/autocomplete, erros por campo, estado de envio e prevenção de duplo submit. Logout/troca de usuário limparão dados sensíveis, filas e caches daquele contexto.

Protótipos `stitch` deixarão de ser artefatos públicos/precacheados. O fluxo de recuperação existente será concluído contra o contrato seguro, em vez de exibir uma ação que não funciona.

### 11. Entrega protegida por testes e gates

Antes de refatorar, testes de caracterização registrarão os contratos necessários. A suíte final incluirá unitários de domínio/use cases, integração real com PostgreSQL para repositories/migrações/auth/sync, testes de arquitetura, componentes front-end e jornadas E2E críticas. Lint, typecheck, testes, build, auditoria de dependências e smoke tests serão bloqueadores de release.

## Risks / Trade-offs

- [Migração de identidade quebra o front-end antigo] → Implantar API e PWA coordenadamente, manter adaptação curta sem `userId` confiável e invalidar caches antigos do service worker.
- [Backfill de tipos financeiros altera relatórios] → Criar relatório de precheck, regras determinísticas, backup e validação de contagens/somas antes de ativar o novo código.
- [Sincronização bidirecional duplica ou sobrescreve dados] → Chaves idempotentes, versões, tombstones, testes multi-dispositivo e rollout com métricas de conflito.
- [Refatoração ampla mascara regressões] → Fatias verticais por use case, testes de caracterização e proibição de reescrita big-bang.
- [Cookie same-origin exige antiforgery e proxy correto] → Testes de CSRF, CORS restrito, forwarding headers confiáveis e validação de flags em produção.
- [Limpeza de cache no logout remove trabalho offline não enviado] → Bloquear logout com aviso/ação explícita quando houver fila pendente ou oferecer tentativa de sync antes da limpeza.
- [Separar usuário de migração/runtime aumenta configuração] → Documentar bootstrap, validar permissões em CI e falhar o startup de produção quando secrets/papéis estiverem ausentes.
- [Compatibilidade temporária prolonga superfície legada] → Definir data de remoção na mesma mudança, instrumentar uso e remover antes de declarar estabilização concluída.

## Migration Plan

1. Congelar novas features, registrar baseline e criar testes de caracterização para contratos, cálculos, persistência e sync atuais.
2. Criar a estrutura modular, testes de arquitetura e composição compatível; extrair uma fatia vertical por vez.
3. Introduzir o runner de migrações, registrar o baseline do schema e aplicar migrações expand-only para tipos, detalhes, versões, tombstones, idempotência e credenciais.
4. Implementar sessão, KDF, recuperação, autorização e rate limits nas novas camadas; atualizar a PWA e desativar endpoints inseguros.
5. Corrigir persistência/cálculos e executar backfills com validação de contagens e somas.
6. Ativar pull, idempotência e reconciliação; migrar/compactar a fila local e invalidar caches incompatíveis.
7. Concluir estados, acessibilidade e fluxos existentes do front-end; remover protótipos públicos e dados locais obsoletos.
8. Aplicar hardening operacional, separar credenciais de banco, executar suíte completa e smoke tests em ambiente equivalente à produção.
9. Fazer rollout monitorado com backup verificado, métricas de autenticação/sync/conflito e rollback preparado.
10. Remover adaptadores legados após confirmar ausência de uso e somente então considerar a estabilização concluída.

**Rollback:** manter backup e scripts de verificação antes de migrações; preferir rollback de aplicação com schema expandido compatível. Migrações destrutivas/contract só serão aplicadas depois da janela de compatibilidade e exigirão restauração testada em caso de falha.

## Open Questions

- Definir, antes da implementação do sync, a duração operacional da retenção de tombstones com base no maior período offline suportado; o contrato exige retenção suficiente, mas não fixa prazo sem dados de uso.
- Confirmar no ambiente de deploy onde chaves de Data Protection e secrets serão persistidos; produção não poderá iniciar com armazenamento efêmero ou valores padrão.
