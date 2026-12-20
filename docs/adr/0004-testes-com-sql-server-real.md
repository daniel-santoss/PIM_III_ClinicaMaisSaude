# 0004. Testes que dependem do banco rodam em SQL Server real

- **Data:** 20/12/2026
- **Situação:** Aceito (será ampliado na Fase 2)

## Contexto
Os testes usam o EF Core InMemory, que não aplica índices únicos, chaves estrangeiras nem migrations e
não suporta `ExecuteDelete`. O login usa `ExecuteDelete` para limpar tokens antigos, então o fluxo de
refresh token não podia ser testado no InMemory. O Docker Desktop não funciona no notebook de
desenvolvimento (Windows Insider).

## Opções
1. Continuar só com InMemory e não testar esses fluxos.
2. Testcontainers (SQL Server em container) no PC e na CI.
3. LocalDB no PC e SQL Server informado por variável de ambiente nos demais ambientes.

## Decisão
Opção 3. A classe `BancoSqlServerTeste` cria um banco descartável com nome único e o apaga no fim. A
conexão vem de `TESTES_SQLSERVER`; sem ela, usa o LocalDB no Windows. O atributo `[FactSqlServer]` pula o
teste quando não há SQL Server (por exemplo, na CI atual, em Linux).

## Consequências
- Os fluxos que dependem do SQL Server passam a ter teste no PC.
- Na CI esses testes ficam pulados até a Fase 2 subir um SQL Server como *service container* e definir
  `TESTES_SQLSERVER`.
- O schema dos testes vem do `EnsureCreated()`. Na Fase 2 ele passa a vir das migrations, que são o que
  roda de verdade.
