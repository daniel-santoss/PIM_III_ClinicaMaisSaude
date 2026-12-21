# Product Backlog — Clínica Mais Saúde

Backlog do produto priorizado por **MoSCoW** (Must / Should / Could / Won't), organizado em épicos.
Cada história tem critérios de aceite e situação atual. Derivado do histórico de desenvolvimento
(abr–out/2026) e do roadmap do projeto. Atualizado em 26/10/2026.

**Legenda de situação:** ✅ Concluído · 🔜 Próximo · 📦 Backlog (planejado, não iniciado)

**Papéis (personas):**
- **Paciente** — usa o app mobile e o portal; agenda, acompanha e se auto-cadastra.
- **Profissional** (Médico/Enfermeira) — atende; consulta a agenda.
- **Administrador** — gere usuários, aprova cadastros, edita a Declaração de Saúde, audita.

---

## Épico E1 — Identidade, Acesso e Segurança

| ID | História | Prioridade | Situação |
|----|----------|-----------|----------|
| E1-01 | Como usuário, quero **fazer login** com e-mail/CPF e senha para acessar o sistema. | Must | ✅ |
| E1-02 | Como sistema, quero **JWT + refresh token** com rotação para manter a sessão com segurança. | Must | ✅ |
| E1-03 | Como usuário, quero **recuperar minha senha** por código enviado ao e-mail (autoatendimento). | Must | ✅ |
| E1-04 | Como administrador, quero **papéis** (Paciente/Médico/Enfermeira/Admin) para controlar permissões. | Must | ✅ |
| E1-05 | Como paciente, quero **login biométrico e app-lock** no celular para acesso rápido e seguro. | Should | ✅ |
| E1-06 | Como sistema, quero **bloquear conta após tentativas** de login (anti-brute-force). | Should | ✅ |
| E1-07 | Como sistema, quero **identidade única (`Pessoa`)** separada da credencial para consistência de dados. | Should | ✅ |
| E1-08 | Como equipe, quero **eliminar o caminho duplicado entre as tabelas de identidade** (paciente e profissional ligam à `Pessoa` pelo login *e* diretamente) para que o banco garanta a consistência. | Could | 📦 |
| E1-09 | Como administrador, quero **escolher quais enfermeiras gerenciam pacientes** (cadastrar, editar, redefinir senha) em vez de todas terem esse acesso. | Should | 📦 |
| E1-10 | Como sistema, quero **autorização por recurso** (cada um só vê e altera os próprios agendamentos/fichas; enfermeira só redefine senha de paciente). | Must | ✅ |
| E1-11 | Como sistema, quero **sessão curta** (JWT de 15 min, renovado sem o usuário perceber) e **recusar a renovação** de contas banidas ou desativadas. | Should | ✅ |
| E1-12 | Como paciente, quero **informar meu nome social** e ser chamado por ele nas telas e nas comunicações (Decreto nº 8.727/2016). | Could | 📦 |
| E1-13 | Como gestão, quero **coletar o quesito raça/cor autodeclarado** (opcional) para acompanhar indicadores de equidade no acesso ao atendimento (Estatuto da Igualdade Racial e PNSIPN). | Could | 📦 |

**Nota (E8-05):** publicado no Azure (*Azure for Students*) em 25/10/2026: API no App Service B1 (container
vindo do GHCR), Azure SQL e portal + app web; republicado em 10/11/2026 em outra assinatura (Brazil South, banco
Basic de preço fixo, portal e app web no mesmo plano da API). Detalhes e custos em
[`docs/nuvem/ARQUITETURA_NUVEM.md`](../nuvem/ARQUITETURA_NUVEM.md) e scripts em [`arquivo-morto/infra-azure/`](../../arquivo-morto/infra-azure/README.md).

**Critérios de aceite (ex. E1-03):** o código expira em 15 min, é de uso único, trava após 5 tentativas;
o e-mail é enviado com identidade visual da clínica; resposta genérica (anti-enumeração de contas).

**Nota (E1-08):** a identidade (nome, CPF, e-mail, telefone) vive só em `Pessoas` — não há colunas repetidas, e
excluir `Pessoas` foi descartado (quebraria o auto-cadastro, cujo proponente ainda não tem login, e espalharia
CPF/e-mail em mais de uma tabela). O que se repete são as **ligações**: `Pacientes` e `Profissionais` chegam à
`Pessoa` via `LoginPortal` (`UsuarioId`) e também por `PessoaId`. Hoje os dados estão consistentes, mas quem
garante é o código. Caminhos possíveis:
- **Ideal (padrão *Party*):** `LoginPortal`, `Pacientes` e `Profissionais` apontam só para `Pessoas`; saem os
  `UsuarioId` de paciente e profissional. Custo alto (~70 pontos do código: token, checagem de dono, notificações).
- **Pragmático:** sai só o `PessoaId` do profissional (que sempre tem login); o paciente mantém as duas ligações
  (necessárias pelo auto-cadastro) com uma regra de consistência; `PessoaId` vira obrigatório onde cabe.
  Custo médio-baixo. **Feito em parte (ADR 0016):** `PessoaId` é obrigatório nas três tabelas, e o perfil
  herda a Pessoa do login. Falta tirar a ligação repetida.

**Nota (E1-09):** desenho decidido — como hoje só existe **uma** permissão extra, ela vira um campo
`GerenciaPacientes` (sim/não) no `LoginPortal`, marcado pelo administrador na edição da enfermeira (as atuais
nascem marcadas). Os endpoints pedem a permissão **pelo nome** (policy `GerenciarPacientes`), então, se surgirem
outras permissões, basta trocar o campo por tabelas (`Permissao` + `UsuarioPermissao`) sem alterar os controllers.
Declaração de Saúde, moderação da IA, aprovação de cadastros e gestão da equipe seguem exclusivas do administrador.

---

## Épico E2 — Agendamento de Consultas

| ID | História | Prioridade | Situação |
|----|----------|-----------|----------|
| E2-01 | Como usuário, quero **agendar uma consulta** escolhendo profissional, tipo e horário. | Must | ✅ |
| E2-02 | Como usuário, quero **remarcar** uma consulta informando novo horário e motivo. | Must | ✅ |
| E2-03 | Como usuário, quero **cancelar** uma consulta. | Must | ✅ |
| E2-04 | Como sistema, quero **registrar histórico** de toda mudança (criação, status, remarcação, cancelamento). | Should | ✅ |
| E2-05 | Como profissional, quero **agendar retorno** vinculado à consulta de origem. | Should | ✅ |
| E2-06 | Como sistema, quero **impedir conflito de horário** por profissional (integridade de agenda). | Must | ✅ |
| E2-07 | Como gestor, quero **prever probabilidade de falta** (no-show) para priorizar lembretes. | Could | ✅ |
| E2-08 | Como sistema, quero **lembretes automáticos** (manhã / 2h antes) da consulta. | Should | ✅ |
| E2-09 | Como administrador, quero definir a **escala 12x36** de cada profissional (Escala 1 ou 2), com a clínica aberta das 07:00 às 19:00 todos os dias e a agenda oferecendo só quem está de plantão. | Must | ✅ |
| E2-10 | Como administrador, quero um **controle de escala** (calendário com quantos profissionais trabalham em cada dia) e registrar **folga/ausência** imprevista, vendo as consultas que precisam ser remarcadas. | Must | ✅ |
| E2-11 | Como administrador, quero registrar **troca de plantão** e **plantão extra** entre profissionais e, no futuro, outros regimes (5x2, 6x1). | Could | 📦 |

**Critérios de aceite (ex. E2-04):** cada transição de status gera um registro *append-only* em
`AgendamentoHistoricos` com status anterior/novo, data e ator (ver trigger em `docs/banco/`).

---

## Épico E3 — Triagem Inteligente (IA)

| ID | História | Prioridade | Situação |
|----|----------|-----------|----------|
| E3-01 | Como paciente, quero **descrever sintomas** e receber uma **sugestão de tipo de atendimento**. | Should | ✅ |
| E3-02 | Como sistema, quero **detectar e bloquear injeção de prompt** na entrada do paciente. | Must | ✅ |
| E3-03 | Como sistema, quero **penalizar uso indevido** da IA (bloqueio temporário) e auditar as violações. | Should | ✅ |
| E3-04 | Como administrador, quero **remover penalidade** e avisar o usuário via notificação. | Could | ✅ |

---

## Épico E4 — Auto-cadastro Moderado

| ID | História | Prioridade | Situação |
|----|----------|-----------|----------|
| E4-01 | Como proponente, quero **me pré-cadastrar** (mini-cadastro) sem ir à recepção. | Must | ✅ |
| E4-02 | Como proponente, quero **responder a Declaração de Saúde** vigente no cadastro. | Must | ✅ |
| E4-03 | Como proponente, quero **confirmar meu e-mail por código** antes de enviar o cadastro. | Must | ✅ |
| E4-04 | Como proponente, quero **aceitar os termos (LGPD)** com registro de consentimento. | Must | ✅ |
| E4-05 | Como administrador, quero uma **fila de solicitações** para aprovar/recusar (com motivo). | Must | ✅ |
| E4-06 | Como aprovado, quero concluir o **primeiro acesso** por código e definir minha senha. | Must | ✅ |
| E4-07 | Como administrador, quero **editar os modelos e perguntas** da Declaração de Saúde. | Should | ✅ |
| E4-08 | Como administrador, quero **adicionar várias perguntas de uma vez** (colar em lote). | Could | ✅ |
| E4-09 | Como proponente no **app mobile**, quero o mesmo fluxo em wizard (termos→dados→e-mail→DS). | Must | ✅ |
| E4-10 | Como administrador, quero a **fila de solicitações paginada**, com busca por nome/CPF e a DS recolhida, para avaliar muitos cadastros sem rolar a página inteira. | Should | ✅ |
| E4-11 | Como proponente, quero ler os **termos oficiais (LGPD)** antes de aceitar, e a clínica quer registrar **qual versão** foi aceita. | Must | ✅ |
| E4-12 | Como administrador, quero **consultar as solicitações já decididas** (aprovadas e recusadas), com quem decidiu e quando, e **retificar uma decisão** tomada por engano. | Should | ✅ |

**Critérios de aceite (ex. E4-11):** a API grava com cada solicitação a versão dos termos aceita
(`TermosVersao`); trocar o texto exige subir a versão na API e nos dois apps, e quem aceitou a versão anterior
continua registrado com ela.

**Critérios de aceite (ex. E4-05):** máquina de estados `EmAnalise → Aprovada | Recusada`; recusa exige
motivo e notifica o proponente por e-mail; um modelo já usado em solicitações fica travado para edição
(integridade histórica das respostas).

---

## Épico E5 — Notificações

| ID | História | Prioridade | Situação |
|----|----------|-----------|----------|
| E5-01 | Como usuário, quero um **feed de notificações** (lidas/não lidas) com contador. | Should | ✅ |
| E5-02 | Como usuário, quero **notificações em tempo real** enquanto uso o app (SignalR). | Should | ✅ |
| E5-03 | Como usuário, quero **push nativo** (FCM) mesmo com o app fechado. | Could | 📦 |

---

## Épico E6 — App Mobile do Paciente

| ID | História | Prioridade | Situação |
|----|----------|-----------|----------|
| E6-01 | Como paciente, quero um **app** (Expo/React Native) com login, agenda e perfil. | Must | ✅ |
| E6-02 | Como paciente, quero **tela inicial** com próxima consulta e atalhos. | Should | ✅ |
| E6-03 | Como paciente, quero **editar meu perfil e foto** e trocar a senha. | Should | ✅ |
| E6-04 | Como paciente, quero **excluir minha conta** pelo app (exigência das lojas). | Must | ✅ |
| E6-05 | Como paciente, quero **agendar pela IA ou manualmente** (modo avançado). | Should | ✅ |
| E6-06 | Como paciente, quero **escolher o dia num calendário** que destaca os dias com horário livre. | Should | ✅ |
| E6-07 | Como paciente, quero um **perfil enxuto** (foto e nome) com telas de *Dados pessoais* e *Configurações*. | Could | ✅ |
| E6-08 | Como paciente, quero **instalar o app no Android** (APK gerado pelo EAS Build). | Should | ✅ |
| E6-10 | Como paciente, quero saber **quais vacinas estão disponíveis** ao agendar vacina (hoje COVID-19 e gripe, numa constante; catálogo com estoque fica para depois). | Should | ✅ |
| E6-09 | Como paciente, quero **usar o app pelo navegador**, sem instalar nada. | Could | ✅ |

---

## Épico E7 — Administração e Relatórios

| ID | História | Prioridade | Situação |
|----|----------|-----------|----------|
| E7-01 | Como administrador, quero **gerir usuários** (cadastro, edição, desativação). | Must | ✅ |
| E7-02 | Como administrador, quero **auditar violações de IA**. | Should | ✅ |
| E7-03 | Como administrador, quero **relatórios** (ex.: faltas por profissional). | Should | ✅ |
| E7-04 | Como administrador, quero um **painel** com indicadores gerais. | Could | 📦 |
| E7-05 | Como administrador, quero que **médicos e enfermeiras usem o e-mail institucional** (Tab completa o domínio; domínio proibido para pacientes) e ser avisado, no endereço antigo e no novo, de toda troca de e-mail. | Should | ✅ |
| E7-06 | Como administrador, quero **excluir médico ou enfermeira** (desativa, encerra as sessões e tira da escala; bloqueado se houver consultas agendadas). | Should | ✅ |
| E7-07 | Como administrador, quero **contadores de pendência no menu** (agendamentos sem baixa, solicitações em análise, violações novas, consultas a remarcar na escala). | Could | 📦 |

---

## Épico E8 — Arquitetura, Qualidade e DevOps

| ID | História | Prioridade | Situação |
|----|----------|-----------|----------|
| E8-01 | Como equipe, quero **Clean Architecture** (Domain/Application/Infrastructure/API). | Must | ✅ |
| E8-02 | Como equipe, quero **testes automatizados** (unit/integração) cobrindo regras críticas. | Must | ✅ |
| E8-03 | Como equipe, quero **CI** (build + testes + tsc) a cada push. | Should | ✅ |
| E8-04 | Como equipe, quero **artefatos de deploy** (Dockerfile, compose, DEPLOY.md). | Should | ✅ |
| E8-05 | Como equipe, quero **publicar em nuvem** com pipeline de CD. | Could | ✅ |
| E8-06 | Como equipe, quero **acessibilidade** auditada (web + mobile). | Should | ✅ |
| E8-08 | Como usuário, quero que as **buscas por nome ou CPF** só disparem a partir do 3º caractere e consultem uma coluna só (CPF pelo índice), para a tela não pesar com muitos registros. | Should | ✅ |
| E8-09 | Como clínica, quero que **todo horário seja o de Brasília** (no banco, nas regras e nos lembretes), pelo fuso `America/Sao_Paulo`. | Should | ✅ |
| E8-07 | Como equipe, quero **automatizar no CD** a troca da imagem da API e as migrations (hoje são passos do script local). | Could | 📦 |

---

## Backlog priorizado (o que falta — visão executiva)

| Prioridade | Item | Épico |
|-----------|------|-------|
| 📦 Could | Push nativo FCM (background) | E5-03 |
| 📦 Could | Automatizar troca da imagem e migrations no CD | E8-07 |
| 📦 Could | Painel administrativo com indicadores | E7-04 |
| 📦 Could | Troca de plantão, plantão extra e outros regimes de escala | E2-11 |
| 📦 Could | Contadores de pendência no menu do portal | E7-07 |
| 📦 Could | Campo "qual vacina?" no agendamento ou catálogo de vacinas com estoque | E6-10 |
| 📦 Should | Permissão "Gerenciar pacientes" por enfermeira | E1-09 |
| 📦 Could | Eliminar o caminho duplicado entre as tabelas de identidade | E1-08 |
| 📦 Could | Nome social e quesito raça/cor autodeclarado (diversidade) | E1-12, E1-13 |
| 🚫 Won't (agora) | Multi-tenant (múltiplas unidades) · 2º fator no 1º acesso · planos de saúde na home | — |
