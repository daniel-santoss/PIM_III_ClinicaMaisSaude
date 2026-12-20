# Contrato da API

`openapi.json` descreve todas as rotas da API e o formato de cada requisição e resposta (OpenAPI 3).

- **Não edite à mão.** O arquivo é gerado pelo `dotnet build` da `ClinicaMaisSaude.API` a partir dos
  controllers e DTOs (pacote `Microsoft.Extensions.ApiDescription.Server` + Swashbuckle).
- **Commite junto com a mudança.** Se um PR muda o contrato e não traz o arquivo atualizado, a CI falha.
  O diff dele no PR mostra, em um lugar só, o que mudou para o web e o mobile.
- Os tipos TypeScript do web e do mobile são gerados a partir dele: `npm run tipos:api` em cada um.

Decisão e detalhes: [docs/adr/0013](../docs/adr/0013-contrato-tipado-entre-api-e-fronts.md).
