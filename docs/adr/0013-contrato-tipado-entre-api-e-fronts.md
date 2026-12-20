# 0013. Contrato tipado entre a API e os fronts

- **Data:** 20/12/2026
- **Situação:** Em andamento (4.5a e 4.5b feitas; 4.5c a seguir)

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
- Nulos: vale o padrão do Swashbuckle, em que todo campo de tipo referência (texto, lista, objeto) pode
  ser null. As anotações de nulidade do C# ainda não são confiáveis o bastante para gerar tipos mais
  estritos (há avisos de nulidade no build).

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
- O `Microsoft.OpenApi` ficou fixado na versão que o gerador carrega (2.13.0). Se uma atualização do
  gerador pedir outra versão, o build falha e a CI mostra; basta alinhar a versão.
- O Swagger servido pela API em desenvolvimento é igual, byte a byte, ao arquivo gerado no build.
