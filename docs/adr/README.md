# Registros de decisão de arquitetura (ADR)

Cada arquivo registra **uma** decisão: o contexto, as opções, o que foi decidido e as consequências.
O objetivo é guardar o "porquê", que o código sozinho não conta.

- Nome: `NNNN-titulo-curto.md`, numeração sequencial.
- Uma decisão nunca é apagada. Se mudar, um ADR novo a substitui e o antigo recebe "Substituído por NNNN".

| ADR | Decisão | Situação |
|---|---|---|
| [0001](0001-login-obrigatorio-por-padrao.md) | Toda rota exige login, exceto as marcadas com `[AllowAnonymous]` | Aceito |
| [0002](0002-refresh-token-guardado-como-hash.md) | Refresh token guardado só como SHA-256 | Aceito |
| [0003](0003-cabecalhos-de-seguranca-so-na-api.md) | Cabeçalhos de segurança aplicados pela API | Aceito |
| [0004](0004-testes-com-sql-server-real.md) | Testes que dependem do banco rodam em SQL Server real | Aceito |
| [0005](0005-qualidade-garantida-pela-ci.md) | Regras de qualidade verificadas pela CI | Aceito |
