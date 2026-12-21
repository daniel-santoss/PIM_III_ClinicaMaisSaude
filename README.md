# 🏥 Clínica Mais Saúde — Sistema de Gestão Inteligente

![Status](https://img.shields.io/badge/STATUS-EM%20DESENVOLVIMENTO-2C5282?style=for-the-badge&labelColor=152D5C)<br>
![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white&labelColor=31108F)
![React](https://img.shields.io/badge/REACT-19-149ECA?style=for-the-badge&logo=react&logoColor=white&labelColor=0B4F6C)
![Expo](https://img.shields.io/badge/EXPO-SDK%2058-000020?style=for-the-badge&logo=expo&logoColor=white&labelColor=1F2937)
![Google Gemini](https://img.shields.io/badge/AI-GEMINI%202.5%20FLASH-F15A24?style=for-the-badge&logo=google-gemini&logoColor=white&labelColor=9A2E08)
![Architecture](https://img.shields.io/badge/ARCHITECTURE-CLEAN%20ARCHITECTURE-A4C639?style=for-the-badge&labelColor=657B20)

O **Clínica Mais Saúde** é uma solução corporativa de gestão clínica inteligente projetada para otimizar a rotina operacional de consultórios, clínicas e hospitais. Focado em alta usabilidade e eficiência, o sistema centraliza todas as etapas do ciclo de atendimento — da triagem inteligente do paciente até a geração de relatórios de desempenho —, resolvendo problemas históricos da gestão de saúde, como salas de espera lotadas, desorganização de agendas e ausência médico.

---

## 🌟 Funcionalidades e Recursos do Sistema

### 🧠 Triagem Clínica Inteligente com Inteligência Artificial
Permite que o paciente descreva livremente seus sintomas durante a marcação da consulta. A IA integrada processa a descrição textual e recomenda automaticamente a especialidade médica mais indicada para o caso.

Para garantir a estabilidade do sistema, o módulo conta com filtros contra abusos: tentativas de burlar as regras de segurança disparam o banimento da conta e o cancelamento dos agendamentos vinculados, e mensagens fora do contexto de saúde bloqueiam a IA temporariamente — sempre notificando a administração. Relatos de sofrimento emocional grave nunca são punidos: o paciente é acolhido com o contato do CVV (188) e pode agendar com Psiquiatria. Um limite diário de uso por usuário garante o controle dos recursos computacionais.

---

### 📊 Previsão Analítica de Faltas (em %)
Estima automaticamente a chance de um paciente não comparecer a uma consulta agendada. O motor do sistema cruza o histórico comportamental do paciente — faltas anteriores, remarcações recorrentes, cancelamentos em cima da hora e necessidades especiais registradas — com sua taxa de assiduidade.

A consulta é classificada em três categorias visuais de risco: **Baixo, Médio ou Alto**, capacitando a recepção a realizar confirmações ativas com antecedência nos agendamentos de maior risco.

---

### 📅 Distribuição Dinâmica e Regras de Agendamento
- **Balanceamento de Carga:** Novas consultas são direcionadas automaticamente ao profissional habilitado **e de plantão no dia** com menor quantidade de agendamentos no dia. Em caso de empate na quantidade de agendamentos do dia, será utilizada a quantidade total de agendamentos ativos como critério de desempate.
- **Slot de Atendimento:** Cada tipo de consulta possui duração padronizada (Triagem, Vacina, Exame, Consulta Médica, Retorno).
- **Retornos Vinculados:** Agendamentos de retorno direcionam o paciente obrigatoriamente ao mesmo médico do atendimento inicial.
- **Divisão de Competências:** Separação clara entre procedimentos de enfermagem e consultas médicas.

---

### 🗓️ Escala 12x36 e Controle de Escala
A clínica funciona **todos os dias, das 07:00 às 19:00** (pausa das 12:00 às 13:00), com a equipe em escala 12x36:
cada profissional pertence à Escala 1 ou à Escala 2, que se revezam dia sim, dia não. O admin escolhe num calendário o
**primeiro plantão** de cada profissional, e a escala sai dele; a agenda só oferece horários de quem está de plantão.
Na tela **Escala**, cartões de resumo (que também filtram o calendário), um calendário com alertas (dia sem médico ou
sem enfermeira, ausências, consultas a remarcar), um painel com o detalhe do dia e um **filtro por profissional**
permitem lançar **folgas e ausências** — inclusive em data passada — e remarcar as consultas afetadas.

---

### 📊 Dashboard e Relatórios de Desempenho Administrativo
Visão em tempo real sobre a saúde operacional da clínica: volume de atendimentos, distribuição por especialidade, taxa de ausência e métricas de risco. Exportação de relatórios detalhados em **Excel** e **PDF** para fins de auditoria e planejamento.

---

### 🔔 Central de Notificações e Acompanhamento de Exames
Notificações em tempo real (SignalR) para agendamentos, cancelamentos, remarcações e lembretes de consulta. Rastreia consultas que necessitam de emissão ou avaliação de exames clínicos e avisa o paciente quando o resultado estiver disponível, direcionando-o para o registro no histórico.

---

### 📝 Auto-cadastro Moderado
O paciente solicita o próprio cadastro (web ou celular): aceite dos termos, verificação do e-mail por código e Declaração de Saúde. A clínica avalia presencialmente e aprova ou recusa; o aprovado faz o primeiro acesso e define a senha. A recuperação de senha também é feita por código de e-mail, sem depender da recepção.

---

### 📱 Aplicativo do Paciente
App mobile (Expo / React Native) com todo o fluxo do paciente: cadastro, login com biometria, triagem por IA, agendamento, consultas, notificações, perfil e exclusão de conta. Médicos, enfermeiras e administradores usam a versão web.

---

### 🔒 Segurança de Acesso Baseada em Perfis (RBAC)
Cada usuário possui uma experiência personalizada conforme seu papel (Administrador, Médico, Enfermeira ou Paciente). O sistema protege contas com limite de tentativas de login, bloqueio temporário por força bruta, sessões JWT com expiração controlada e renovação dinâmica via refresh token.

---

### 📋 Trilha de Auditoria Permanente
Todas as interações com agendamentos — criação, alteração de status, remarcações e cancelamentos — são registradas permanentemente com data, horário exato e identificação do operador responsável.

---

### 👤 Perfil do Usuário
Pacientes e profissionais podem visualizar e atualizar seus dados cadastrais, foto de perfil e, para médicos, suas especialidades médicas cadastradas.

---

## 🏗️ Arquitetura do Sistema

O back-end adota **Clean Architecture**, dividindo o código em camadas bem definidas:

```mermaid
graph TD
    API["🏥 Camada de API Web<br>Controla as rotas, recebe requisições e gerencia a segurança."] --> APP["💼 Regras de Negócio (Application)<br>Processa a lógica, valida os dados e executa os fluxos corporativos."]
    INFRA["⚙️ Infraestrutura e Banco<br>Gerencia a persistência no SQL Server e conexões com serviços externos."] --> APP
    INFRA --> DOM["❤️ Domínio (Domain)<br>O coração do sistema. Define as estruturas e regras fundamentais do negócio."]
    APP --> DOM
```

---

## 🛠️ Tecnologias Utilizadas

| Camada | Tecnologia |
|---|---|
| Back-end | C# / .NET 10, Clean Architecture, Entity Framework Core, FluentValidation |
| Front-end web | React 19, TypeScript, Vite, TailwindCSS v3 |
| Mobile | Expo SDK 58 (React Native), expo-router |
| Banco de Dados | SQL Server, EF Core Migrations |
| Inteligência Artificial | Google Gemini 2.5 Flash |
| Autenticação | JWT com Refresh Token, BCrypt |
| Tempo real | SignalR |
| E-mail | SMTP (Brevo) |
| Cache / Rate-Limit | `IDistributedCache` — Redis (produção) com fallback em memória (dev) |
| Exportação | QuestPDF (PDF), ClosedXML (Excel) |
| Testes / CI | xUnit, GitHub Actions |

---

## 📂 Estrutura do Repositório e Documentação

| Caminho | Conteúdo |
|---|---|
| `ClinicaMaisSaude.*` | Back-end em camadas (Domain, Application, Infrastructure, API) e projetos de teste |
| [`clinica-frontend/`](clinica-frontend/README.md) | Sistema web |
| [`clinica-mobile/`](clinica-mobile/README.md) | App do paciente |
| [`requisitos_e_regras.md`](requisitos_e_regras.md) | Requisitos funcionais/não funcionais e regras de negócio |
| [`clinica-context.md`](clinica-context.md) | Convenções de código e de trabalho |
| [`DEPLOY.md`](DEPLOY.md) | Variáveis de ambiente, Docker e checklist de publicação |
| [`contrato/`](contrato/README.md) | Contrato da API (`openapi.json`), gerado pelo build; os tipos do web e do mobile saem dele |
| [`arquivo-morto/`](arquivo-morto/README.md) | Material desativado: scripts da hospedagem temporária no Azure (apagada em 20/12/2026) |
| [`docs/`](docs/) | Artefatos do PIM IV: banco de dados, gestão ágil, acessibilidade, nuvem e monografia |

---

## 🧪 Suíte de Homologação (E2E)
Além dos testes unitários (xUnit, executados no CI a cada push), o projeto conta com um script de **validações automáticas de ponta a ponta** — fluxos normais e tentativas de uso incorreto — contra a API em execução, exibindo um relatório no terminal.

```bash
homologar.bat
```

---

## 👤 Autor

| Nome |
|---|
| Daniel Vinicius Carvalho dos Santos

---

## 📄 Licença

Copyright © 2026 Daniel Vinicius Carvalho dos Santos. Todos os direitos reservados.

Este software e seu código-fonte são propriedade exclusiva do autor. É proibida a reprodução, distribuição, modificação ou uso comercial, total ou parcial, sem autorização expressa por escrito do autor.
