# 0013. Contrato tipado entre a API e os fronts

- **Data:** 20/12/2026
- **Situação:** Em andamento (4.5a feita; 4.5b e 4.5c a seguir)

## Contexto
O web e o mobile escrevem à mão os tipos das respostas da API, e nada confere se eles batem com o back.
- As 81 ações dos controllers devolviam `IActionResult`, então o Swagger mostrava "200 OK" sem dizer o
  que vinha no corpo.
- Cerca de 20 respostas eram objetos anônimos (`Ok(new { Mensagem = ... })`), e 9 métodos de serviço
  devolviam `object` (perfil, especialidades, profissional, sugestão da IA, violações).
- Se o back renomeia um campo, o front continua compilando e só quebra na tela do usuário.

## Opções
1. Manter os tipos à mão e revisar com cuidado a cada mudança.
2. Declarar o tipo de cada resposta no back, gerar o `openapi.json` a partir dele e gerar os tipos
   TypeScript do web e do mobile a partir do `openapi.json`.

## Decisão
Opção 2, em três etapas.

**4.5a: o back declara os tipos, sem mudar o JSON.**
- Toda ação devolve `ActionResult<T>`; as que respondem 204 ou arquivo usam `[ProducesResponseType]`.
- `MensagemResponse` no lugar dos objetos anônimos só com a mensagem. Perfil, especialidades,
  profissional, triagem, violações, risco de falta e foto ganharam DTO próprio.
- Antes da troca, `ContratoJsonDosServicosTests` fixou o JSON dos serviços (nomes, ordem e valores das
  chaves). Ele continua passando depois da troca.
- `ContratoDasRespostasTests` trava as regras:
  - toda ação declara o tipo;
  - nenhuma declara `object`;
  - nenhum controller responde com objeto anônimo. Essa checagem lê o código-fonte, porque
    `Ok(new { ... })` compila numa ação tipada e faria o tipo declarado mentir.
- O pacote `Microsoft.AspNetCore.OpenApi` saiu: não era usado, e quem gera o documento é o Swashbuckle.

**4.5b:** gerar o `openapi.json` no build e versioná-lo; a CI falha se ele estiver desatualizado.

**4.5c:** `openapi-typescript` gera os tipos no web e no mobile; os tipos escritos à mão passam a
apontar para os gerados aos poucos.

## Consequências
- O Swagger descreve o corpo das 81 ações (80 schemas).
- Diferenças de JSON aceitas:
  - o perfil da enfermeira não traz mais `crm` e `ufCrm` nulos, como já era no do paciente. Nenhuma tela
    lê esses campos do perfil;
  - a sugestão da IA passa pelo DTO: um campo extra que a IA inventar fora do formato pedido no prompt
    deixa de ser repassado.
- Achado no caminho: o `PUT /api/Profissionais/{id}` devolvia `tipoProfissional` nulo, porque o serviço
  não carregava a conta. Corrigido. O web não lia esse campo, por isso o erro não aparecia.
- Os erros (4xx/5xx) continuam documentados só pelo ADR 0006; o `lib/api.ts` já os trata de forma
  genérica.
