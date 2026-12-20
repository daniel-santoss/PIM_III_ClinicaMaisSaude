# 0009. Observabilidade: logs em JSON, id da requisição e health checks

- **Data:** 20/12/2026
- **Situação:** Aceito

## Contexto
- Os logs saíam em texto, sem um identificador comum entre as linhas da mesma requisição.
- O usuário que via um erro não tinha como apontar qual requisição foi.
- Não havia health check para o orquestrador saber se a API e o banco estão de pé.

## Opções
1. OpenTelemetry com exportador para uma ferramenta de observabilidade.
2. O que o próprio ASP.NET Core oferece: logs JSON com escopos, trace id W3C e health checks.

## Decisão
Opção 2.
- **Logs:** fora de Development, saem em JSON no stdout (`AddJsonConsole`, `IncludeScopes`), com
  `TraceId`, `RequestPath` e o horário com fuso em cada linha. Em Development continuam em texto.
- **Rastreio:** o `RastreioMiddleware` devolve `X-Trace-Id` em toda resposta, exposto ao front pelo
  CORS. É o mesmo id das linhas de log e do `traceId` dos erros. Um `traceparent` recebido é
  reaproveitado pelo ASP.NET Core.
- **Health checks** (públicos, sem detalhes na resposta):
  - `/health/live`: o processo responde;
  - `/health/ready`: também consulta o banco.

## Consequências
- Um erro relatado pelo `traceId` é achado no log.
- O OpenTelemetry fica para quando houver hospedagem e uma ferramenta que receba os dados; hoje não há
  ambiente publicado (Azure desativado em 20/12/2026).
