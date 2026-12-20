# 0002. Refresh token guardado só como hash

- **Data:** 20/12/2026
- **Situação:** Aceito

## Contexto
O refresh token vale 7 dias e era gravado em texto claro na tabela `RefreshTokens`, gerado com
`Guid.NewGuid()` duas vezes. Quem lesse o banco ou um backup poderia renovar a sessão de qualquer usuário.

## Opções
1. Manter em texto claro.
2. Guardar só o SHA-256 do token, gerado com `RandomNumberGenerator` (256 bits).
3. HMAC com uma chave fora do banco (pepper).

## Decisão
Opção 2, reaproveitando `CodigoVerificacaoCripto.GerarTokenSecreto()` e `HashTokenHex()`, que já
protegiam os tokens de recuperação de senha. Com 256 bits aleatórios, o SHA-256 sem chave basta: não
existe dicionário para adivinhar o token. O HMAC (opção 3) só seria necessário para segredos curtos,
como o código de 6 caracteres, que já usa HMAC.

## Consequências
- A coluna `Token` continua com o mesmo nome e tamanho e passa a guardar o hash (64 caracteres hex).
  Não houve migration.
- Os tokens gravados antes da mudança deixam de funcionar: cada usuário faz login uma vez de novo.
