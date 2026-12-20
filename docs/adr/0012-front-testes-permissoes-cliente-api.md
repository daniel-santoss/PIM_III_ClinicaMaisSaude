# 0012. Front: testes, permissões num módulo, cliente de API único e error boundary

- **Data:** 20/12/2026
- **Situação:** Aceito

## Contexto
O portal web não tinha nenhum teste.
- As regras de "quem vê o quê" estavam repetidas: o menu (`AppLayout`) e as páginas (`App.tsx`)
  decidiam cada um por si, e já divergiam (a aba Violações IA não tinha checagem de perfil na página).
- Havia 80 chamadas `fetch()` espalhadas, cada uma montando o token e tratando o erro do seu jeito.
- Um erro de JavaScript em qualquer tela deixava o portal inteiro em branco.

## Opções
1. Reescrever o acesso a dados de todas as telas de uma vez (ex.: React Query em tudo).
2. Criar os mecanismos e migrar aos poucos, com uma regra que impede o problema de crescer.

## Decisão
Opção 2.
- **Testes:** Vitest + Testing Library (`npm test`), rodando na CI.
- **Permissões:** `src/lib/permissoes.ts` (`abasPermitidas`, `podeVerAba`, `abaInicial`). O menu e as
  páginas usam o mesmo módulo; o `AppLayout` só define rótulo e ícone. A API continua sendo a barreira
  de verdade.
- **Cliente da API:** `src/lib/api.ts`.
  - Põe o token e lança `ApiError` (status, mensagem da API, `traceId`, erros por campo) quando a
    resposta não é 2xx.
  - `mensagemDeErro` dá o texto para o usuário.
  - Uma regra do ESLint proíbe `fetch()` direto em código novo. As chamadas antigas ficaram na linha
    de base (`eslint-suppressions.json`) e migram aos poucos: a primeira foi a tela de Violações IA.
- **Error boundary:**
  - `LimiteDeErro` por tela: o menu continua, e trocar de aba tenta de novo;
  - `LimiteDeErro` geral no `main.tsx`;
  - no app, `TelaDeErro` exportada como `ErrorBoundary` do Expo Router.

## Consequências
- Regra de visibilidade num lugar só e testada. Uma chamada nova à API já nasce com o erro tratado.
- A linha de base de `fetch()` (78 chamadas) só pode diminuir. Ao migrar uma tela, rode
  `npx eslint . --prune-suppressions`.
- No caminho, a lista de usuários deixou de mostrar "Invalid Date": ela acrescentava `Z` a datas que
  já vinham com `-03:00` desde o horário de Brasília. Agora usa `instanteDaApi` (`utils/dates.ts`).
- As checagens de papel dentro das telas (botões de ação) e o contrato tipado com a API (tipos gerados
  do OpenAPI) ficam para os próximos passos.
