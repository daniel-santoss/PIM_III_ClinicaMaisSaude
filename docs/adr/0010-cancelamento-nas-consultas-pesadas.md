# 0010. CancellationToken só nas consultas pesadas

- **Data:** 20/12/2026
- **Situação:** Aceito

## Contexto
Nenhuma ação repassava o `CancellationToken` da requisição ao banco. Se o usuário fecha a tela no meio
de um relatório, a consulta continua rodando até o fim.

## Opções
1. Passar o token em todas as ações e services (cerca de 100 assinaturas).
2. Passar onde a consulta é pesada, e nas novas a partir de agora.

## Decisão
Opção 2.
- **Onde:** dashboard e relatórios (estatísticas, detalhes do profissional, exportação em Excel e PDF), do
  controller até cada chamada do EF.
- **Tratador:** o `GlobalExceptionHandler` reconhece o cancelamento pelo cliente e responde 499, sem
  corpo e sem registrar erro.

## Consequências
- As consultas mais caras param quando ninguém mais espera por elas.
- As demais seguem sem token: são consultas curtas por chave e paginadas. Código novo com consulta
  não trivial deve receber o token.
