# 0006. Formato único de erro e exceções para erros de negócio

- **Data:** 20/12/2026
- **Situação:** Aceito

## Contexto
A API devolvia erro em 5 formatos:
1. o JSON do `GlobalExceptionHandler`;
2. o `ValidationProblemDetails` do ASP.NET, com título em inglês;
3. texto puro dos `BadRequest("...")` nos controllers;
4. texto puro do middleware de conta bloqueada;
5. respostas sem corpo (401/403 do `[Authorize]`, 404 de rota, 429 do rate limit).

O portal e o app tinham de adivinhar onde estava a mensagem. Alguns services devolvem um resultado
(`resultado.Sucesso`/`Mensagem`) e outros lançam exceção.

## Opções
1. Manter, tratando cada formato no front.
2. Um formato só, ProblemDetails (RFC 9457), escrito por um ponto central.
3. Trocar exceções por um tipo Result em toda a aplicação.

## Decisão
Opção 2, com exceções como o jeito padrão de sinalizar erro de negócio esperado.
- Todo erro passa pelo `IProblemDetailsService`, customizado pelo `ErroPadrao`: `application/problem+json`
  com `title`, `status`, `detail`, `traceId` e `message` (cópia do `detail`, o campo que os clientes já
  liam). A validação inclui `errors` (campo → mensagens). Os títulos e textos padrão estão em português.
- Fontes: `GlobalExceptionHandler` (exceções), `[ApiController]` (validação), `UseStatusCodePages`
  (respostas sem corpo) e `ContaBloqueadaMiddleware`.
- Controllers não montam erro: lançam `ValidationException`, `BusinessRuleException`,
  `NotFoundException`, `ForbiddenException`, `UnauthorizedException` ou `ConflictException`. Onde um
  service devolve resultado, o controller converte a falha em `BusinessRuleException`.
- Exceção não mapeada vira 500 com texto genérico, sem vazar detalhe interno. Cancelamento pelo
  cliente vira 499, sem corpo e sem log de erro.

## Consequências
- Front e app leem sempre o mesmo campo. Nenhum cliente precisou mudar: todos já liam `message`,
  `detail`, `title` ou `errors`.
- Os services que devolvem resultado continuam assim; a conversão para exceção acontece quando forem
  mexidos. A opção 3 foi descartada: o projeto inteiro já usa exceções e o handler central.
