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
| [0006](0006-formato-unico-de-erro-e-excecoes.md) | Formato único de erro (ProblemDetails) e exceções para erro de negócio | Aceito |
| [0007](0007-configuracao-validada-na-subida.md) | Configuração obrigatória validada na subida | Aceito |
| [0008](0008-resiliencia-na-chamada-ao-gemini.md) | Novas tentativas, timeouts e disjuntor no Gemini | Aceito |
| [0009](0009-observabilidade-logs-rastreio-health.md) | Logs em JSON, id da requisição e health checks | Aceito |
| [0010](0010-cancelamento-nas-consultas-pesadas.md) | CancellationToken só nas consultas pesadas | Aceito |
| [0011](0011-divisao-do-agendamento-service.md) | Divisão do AgendamentoService guiada por testes de caracterização | Aceito |
| [0012](0012-front-testes-permissoes-cliente-api.md) | Front: testes, permissões num módulo, cliente de API único e error boundary | Aceito |
| [0013](0013-contrato-tipado-entre-api-e-fronts.md) | Contrato tipado entre a API e os fronts | Aceito |
| [0014](0014-manter-guid-sequencial-como-chave.md) | Manter o GUID sequencial como chave, sem trocar por bigint | Aceito |
| [0015](0015-trava-da-agenda-do-dia.md) | Trava da agenda do dia ao marcar, editar e remarcar | Aceito |
| [0016](0016-pessoa-obrigatoria.md) | Login, paciente e profissional sempre têm Pessoa | Aceito |
