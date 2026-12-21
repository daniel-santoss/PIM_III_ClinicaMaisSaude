# 0014. Manter o GUID sequencial como chave

- **Data:** 21/12/2026
- **Situação:** Aceito

## Contexto
O roteiro da refatoração previa trocar a chave das tabelas de GUID para `bigint IDENTITY`, com o GUID
atual virando um `IdPublico` nas tabelas que a API expõe. As vantagens esperadas eram índice sem
fragmentação e chaves menores. Antes de mexer, medimos o projeto:

- 16 tabelas têm GUID próprio, 27 chaves estrangeiras são GUID e 124 arquivos C# (com testes) usam o tipo.
- O GUID já é sequencial na ordem do SQL Server (`SequentialGuid`), então a inserção é sempre no fim do
  índice. Os 8 primeiros bytes continuam aleatórios, o que impede adivinhar ids.
- O maior ganho que sobra é o tamanho da chave: 8 bytes em vez de 16. Com 500 consultas por dia, a
  **estimativa** (não medida) para `Agendamentos` é de cerca de 10 MB por ano, já descontado o `IdPublico`.
- O id também está fora do banco: no JWT, nos grupos do SignalR e nos links gravados nas notificações.

## Opções
1. Híbrido: `bigint` interno e `IdPublico` na API.
2. `bigint` só nas tabelas que a API não expõe.
3. Manter o GUID sequencial.

## Decisão
Opção 3. O problema que mais justificaria a troca, a fragmentação, já está resolvido. O híbrido criaria
dois ids por tabela, com tradução em cada requisição, para um ganho pequeno neste volume. A opção 2
deixaria dois padrões de chave no mesmo banco sem resolver nada.

## Consequências
- O id continua sendo gerado na aplicação, antes de salvar. Dá para montar Pessoa, login e perfil e
  gravar tudo de uma vez.
- Tabela nova segue o mesmo padrão: `SequentialGuid.Next()`, nunca `Guid.NewGuid()` na chave.
- **Quando reavaliar:** tabela com milhões de linhas, ou lentidão medida que venha do tamanho dos índices.
