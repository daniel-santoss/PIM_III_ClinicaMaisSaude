# 0015. Trava da agenda do dia ao marcar, editar e remarcar

- **Data:** 21/12/2026
- **Situação:** Aceito

## Contexto
O serviço conferia se o horário estava livre **antes** de abrir a transação, e nada no banco impedia dois
agendamentos no mesmo horário. Com dois pedidos simultâneos, os dois viam o horário livre e os dois
gravavam. Um teste com SQL Server real reproduziu isso em 10 de 10 tentativas. O `RowVersion` não ajuda
aqui: ele protege a mesma linha, e este caso são duas linhas novas.

## Opções
1. **Índice único** em profissional + horário. Só barra o mesmo horário de início, e o conflito é por
   sobreposição (as consultas têm durações diferentes).
2. **Transação `SERIALIZABLE`.** Resolve, mas sob disputa o banco derruba um dos pedidos por deadlock, e
   o código precisaria tentar de novo.
3. **Trava com nome** (`sp_getapplock`) por dia da agenda, dentro da transação.

## Decisão
Opção 3. Criar, editar e remarcar abrem a transação, chamam `TravarAgendaDoDiaAsync` com o dia de
destino, **depois** conferem o horário e gravam. Quem chega em segundo espera, confere com a agenda já
atualizada e recebe a recusa de sempre ("Nenhum profissional disponível neste horário").

A trava é por dia, e não por profissional, porque o sistema escolhe o profissional entre os que estão
livres e também confere a agenda do paciente. Uma trava só cobre os três.

## Consequências
- `AgendamentoConcorrenciaTests` disputa o mesmo horário nos três caminhos. Sem a trava, os testes falham.
- Marcações para o mesmo dia passam uma de cada vez. Cada uma leva milissegundos; depois de 10 segundos de
  espera, a API responde 409.
- O SQL Server solta a trava sozinho no commit ou no rollback.
- Um caminho novo que ocupe horário precisa travar o dia antes de conferir. O repositório recusa travar
  fora de uma transação, porque a trava não protegeria nada.
- Fora do escopo: os limites do paciente que atravessam dias (3 agendamentos criados por dia, uma consulta
  ativa por especialidade) ainda podem ser furados por pedidos simultâneos para dias **diferentes**.
