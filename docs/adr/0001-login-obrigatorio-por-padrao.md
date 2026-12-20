# 0001. Login obrigatório por padrão

- **Data:** 20/12/2026
- **Situação:** Aceito

## Contexto
Uma rota era pública a menos que alguém lembrasse de colocar `[Authorize]`. Os controllers `Auth` e
`AutoCadastro` misturavam ações públicas e protegidas, sem atributo na classe. Todas as rotas públicas
eram intencionais, mas a próxima ação criada sem o atributo nasceria aberta.

## Opções
1. Manter como estava e revisar cada ação nova.
2. `FallbackPolicy` exigindo usuário autenticado e `[AllowAnonymous]` explícito nas rotas públicas.

## Decisão
Opção 2. O `[AllowAnonymous]` vai sempre **na ação**, nunca na classe, porque na classe ele venceria
até o `[Authorize]` de uma ação nova. O teste `RotasAnonimasTests` trava a lista das rotas públicas e
exige rate limit em toda rota pública que recebe dados.

## Consequências
- Tornar uma rota pública passa a ser uma decisão visível: muda o código e o teste.
- Esquecer o `[Authorize]` deixa de abrir a rota; o pior caso vira um 401 indevido, fácil de notar.
