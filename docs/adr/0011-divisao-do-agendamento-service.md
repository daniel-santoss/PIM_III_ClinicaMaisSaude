# 0011. Divisão do AgendamentoService guiada por testes de caracterização

- **Data:** 20/12/2026
- **Situação:** Aceito

## Contexto
O `AgendamentoService` tinha 862 linhas, 10 dependências e nenhum teste. Ele misturava três assuntos:
- agendar e remarcar, com limites do paciente, expediente, plantão, conflitos e delegação;
- o ciclo de vida (status, cancelamento, exames);
- a leitura (listagens, histórico, horários livres).

Qualquer mudança arriscava quebrar uma regra sem ninguém perceber.

## Opções
1. Deixar como estava.
2. Dividir direto.
3. Fotografar o comportamento com testes de caracterização e só então dividir, com os testes como
   rede de proteção.

## Decisão
Opção 3.
1. **Caracterização:** 23 testes com as peças reais em SQL Server, cobrindo regras, mensagens, histórico
   e avisos. Provados capazes de falhar com duas sabotagens.
2. **Divisão**, sem mudar comportamento:

| Classe | Papel |
|---|---|
| `AgendamentoService` | agendar, editar e remarcar |
| `CicloAgendamentoService` | status, exclusão lógica, exames |
| `AgendaService` | listagens, histórico, horários e dias livres |
| `LimitesDoPaciente` | os 4 limites do paciente; lógica pura, com testes próprios |
| `RegrasDeHorarioAgendamento` | expediente, plantão, conflitos e delegação |
| `NotificacoesDeAgendamento` | textos e destinatários dos avisos |
| `RespostaDeAgendamento` | montagem da resposta com a probabilidade de falta |

O maior arquivo ficou com 213 linhas. A interface `IAgendamentoService` foi dividida em três, e o
controller recebe as três. O método `ObterTodosAsync`, sem uso, foi removido.

## Consequências
- Os 23 testes passam sem nenhuma verificação alterada, só o serviço chamado mudou.
- O `AgendamentoService` ainda tem 9 dependências: criar uma consulta orquestra de fato paciente,
  horários, probabilidade, transação, avisos e resposta. Reduzir mais criaria indireção sem ganho.
- Comportamento herdado e mantido de propósito, para avaliar depois:
  - na edição (`PUT`), a delegação é chamada só para confirmar que há alguém de plantão e livre; o
    profissional não muda.
  - Os testes de caracterização fixam o comportamento de hoje. Se essa regra mudar, eles precisam
    mudar junto.
