# 0013. Contrato tipado entre a API e os fronts

- **Data:** 20/12/2026
- **Situação:** Aceito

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

**4.5b: `contrato/openapi.json` gerado no build e versionado.**
- `Microsoft.Extensions.ApiDescription.Server` executa o `Program` no fim do build e grava o documento
  do Swashbuckle. Só roda quando a DLL muda (cerca de 3 s).
- Na geração não há banco nem segredos. O `Program` reconhece o gerador (`GetDocument.Insider`) e deixa
  de fora a validação de configuração na subida (ADR 0007), o serviço em segundo plano e o seed. Fora
  da geração nada muda; a API continua sem subir quando falta segredo.
- A CI regera o arquivo e falha se ele não bater com o commitado. O diff dele no PR mostra o que mudou
  para os fronts.
- `CamposSempreEnviadosSchemaFilter` marca como obrigatórios os campos das respostas (todos, menos os
  com `JsonIgnore(WhenWritingNull)`). Os tipos usados no corpo das requisições ficam sem obrigatórios,
  porque ali o cliente pode omitir campos. `ContratoOpenApiTests` confere o arquivo gerado.

**4.5c: tipos TypeScript gerados no web e no mobile.**
- `npm run tipos:api` (`openapi-typescript`) gera `src/lib/api-contrato.ts` nos dois. São só tipos, nada
  vai para o bundle. O pacote declara suporte só ao TypeScript 5; o `overrides` do `package.json` faz
  ele usar o 6 do projeto, sem afrouxar a checagem de dependências do npm.
- A CI regera os tipos nos jobs do web e do mobile e falha se o arquivo commitado estiver diferente.
  A corrente fica fechada: código da API → `openapi.json` → tipos → `tsc`.
- No web, `PacienteResponse` e a violação da IA vêm do contrato. No mobile, `Agendamento` e
  `PacientePerfil` são `Pick` do tipo do contrato (o app usa só parte dos campos), e `Notificacao` é o
  `NotificacaoResponse`. Os outros tipos escritos à mão no web migram junto com as telas para `lib/api.ts`.
- **Nulos.** Na 4.5b ficou o padrão do Swashbuckle, em que todo texto, lista e objeto pode vir null.
  Isso gerava `string | null` até em campos que nunca são nulos, como a mensagem de sucesso. Na 4.5c
  o contrato passou a seguir a nulidade do C# (`SupportNonNullableReferenceTypes`), e as anotações que
  mentiam foram corrigidas: `PacienteResponse` e `UsuarioResponse` declaram nome, CPF, e-mail e
  telefone anuláveis, porque o vínculo com a `Pessoa` ainda é opcional no modelo (backlog E1-08). Para
  as anotações não voltarem a mentir, atribuir nulo a campo não anulável (CS8600, CS8601, CS8603,
  CS8618, CS8625) é erro de compilação no Application e no Infrastructure.
- O `tsc` apontou 16 pontos no web e no mobile que quebrariam com esses nulos (ex.: `p.nome.charAt(0)`);
  todos tratados. Atualização: o vínculo com a Pessoa virou obrigatório no ADR 0016, e parte desses
  tratamentos deixou de ser necessária.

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
- O `Microsoft.OpenApi` ficou fixado na versão que o gerador carrega (2.13.0). Se uma atualização do
  gerador pedir outra versão, o build falha e a CI mostra; basta alinhar a versão.
- O Swagger servido pela API em desenvolvimento é igual, byte a byte, ao arquivo gerado no build.

## Atualização (25/12/2026): objetos aninhados que podem vir nulos
O contrato dizia que `ausencia` (na escala) e `auditoriaIA` (no dashboard) vinham sempre, mas os três campos
podem ser nulos: no OpenAPI 3.0, um `$ref` puro não aceita `nullable`. O `UseAllOfToExtendReferenceSchemas`
do Swashbuckle resolve, embrulhando as referências em `allOf`. O arquivo cresce, mas nos tipos dos fronts só
esses três campos mudam (`| null`).
