# 0005. Regras de qualidade verificadas pela CI

- **Data:** 20/12/2026
- **Situação:** Aceito

## Contexto
As boas regras do projeto (camadas, migrations, estilo) dependiam de alguém lembrar delas. A CI só
compilava e rodava os testes em memória: não rodava lint, não testava contra o SQL Server e não olhava
as dependências. O portal web tinha 77 erros de lint acumulados.

## Opções
1. Manter a CI como estava e revisar manualmente.
2. Tornar as regras verificáveis e reprovar o build quando forem quebradas, sem exigir corrigir todo o
   passivo antes.

## Decisão
Opção 2, com estes mecanismos:
- **Teste de arquitetura** (ArchUnitNET; o NetArchTest não é mantido desde 2021):
  - Domain não depende de nenhuma outra camada nem de EF/ASP.NET;
  - Application não depende de Infrastructure, API nem EF;
  - Infrastructure não depende da API;
  - controllers não usam o `ClinicaDbContext`.
- **Dívida congelada:** os services que já usavam o `ClinicaDbContext` direto ficam numa lista que só
  pode diminuir. Um tipo novo usando o DbContext reprova, e um item já corrigido que continua na lista
  também reprova.
- **Migrations como fonte da verdade:**
  - os testes de banco aplicam as migrations do zero num SQL Server real (LocalDB no PC; *service
    container* na CI);
  - um teste reprova se o modelo mudou sem migration (`HasPendingModelChanges`).
- **Lint com linha de base:** os erros existentes ficam em `eslint-suppressions.json` (*bulk
  suppressions* do ESLint), e qualquer erro novo reprova.
- **Dependências:**
  - a CI reprova com pacote NuGet vulnerável ou com vulnerabilidade alta/crítica nas dependências de
    produção do web;
  - o Dependabot abre PRs semanais (NuGet, web e GitHub Actions).
  - O mobile fica de fora das atualizações de versão, porque as versões do Expo andam juntas por SDK.

## Consequências
- Uma quebra de regra aparece no push, antes do merge.
- O passivo existente continua visível nas listas e é corrigido aos poucos (Fases 3 e 4).
- Pontos cegos conhecidos:
  - O ArchUnitNET não enxerga código gerado para lambdas, por isso middlewares ficam em classes. (O
    middleware de conta bloqueada, que era uma lambda, virou classe na Fase 3.)
  - Os testes de banco dependem do LocalDB no PC, que às vezes cai; nesse caso, reinicie o LocalDB.
- Pendências que dependem do dono do repositório, nas configurações do GitHub: proteção da branch `main`
  exigindo a CI verde, e "Secret scanning" + "Push protection" + "Dependabot security updates".

## Atualização (20/12/2026): Dependabot com menos barulho
Na primeira semana, o Dependabot abriu um PR por pacote: mais de 25 PRs, inclusive versões maiores
(.NET 11). O `dependabot.yml` passou a:
- agrupar as correções de segurança num PR por área (`applies-to: security-updates`), inclusive no
  mobile (`open-pull-requests-limit: 0`: sem atualizações de versão, só segurança);
- ignorar versões maiores no NuGet e no portal. Trocar de versão principal (.NET, React) é um projeto
  planejado. Os alertas continuam visíveis em Security.

## Atualização (21/12/2026): homologação na CI
O `homologar-sistema-completo.js` só rodava à mão e tinha apodrecido: parava no 6º teste desde a regra do
e-mail institucional, e o veredito final era "100% homologado" mesmo com falhas. Agora:
- qualquer falha conta e o script sai com código 1;
- os horários vêm da própria API, porque a escala 12x36 não tem plantão todo dia;
- o que depende de fora aparece como PULADO: a IA (sem chave na CI) e o atendimento, que só pode começar
  15 minutos antes de um horário da agenda. A máquina de estados tem testes que não dependem do relógio;
- a CI sobe a API num banco criado pelas migrations e roda o roteiro depois dos testes.
