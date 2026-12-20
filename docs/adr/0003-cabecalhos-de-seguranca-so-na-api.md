# 0003. Cabeçalhos de segurança aplicados pela API

- **Data:** 20/12/2026
- **Situação:** Aceito

## Contexto
Nenhuma resposta tinha cabeçalhos de segurança (HSTS, CSP, X-Frame-Options, nosniff). O portal e o app
web guardam os tokens no `localStorage`, então um XSS roubaria a sessão. A hospedagem no Azure foi
apagada em 20/12/2026; hoje não existe servidor próprio para os fronts.

## Opções
1. Cabeçalhos só na API, no código.
2. Também nos fronts, com um servidor Node próprio (Express + helmet).

## Decisão
Opção 1. O middleware `CabecalhosSegurancaMiddleware` aplica uma CSP fechada (`default-src 'none'`),
nosniff, `X-Frame-Options: DENY`, `Referrer-Policy` e `Permissions-Policy` em todas as respostas,
inclusive as de erro. O HSTS vem do `UseHsts()`, fora de Development, e o cabeçalho `Server` foi removido.
A CSP não vale para `/swagger`, que só existe em Development.

## Consequências
- A proteção acompanha a API onde ela rodar, sem depender do provedor.
- Os fronts continuam sem CSP. Quando voltarem a ser hospedados, os cabeçalhos devem ser configurados
  no servidor ou na CDN escolhida (decisão a registrar num ADR novo).
