using System;
using System.Linq;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.DTOs.Agendamento;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Domain.Enums;
using ClinicaMaisSaude.Infrastructure.Repositories;
using ClinicaMaisSaude.Infrastructure.Tests.SqlServer;
using Xunit;

namespace ClinicaMaisSaude.Infrastructure.Tests.Agendamentos
{
    /// <summary>
    /// Dois pedidos ao mesmo tempo para o mesmo horário: só um pode ficar com ele (docs/adr/0015).
    /// Há um único médico de plantão, então dois pacientes disputam a mesma agenda. Cada teste repete a
    /// disputa em vários horários, porque uma rodada só poderia dar certo por sorte.
    /// </summary>
    public class AgendamentoConcorrenciaTests
    {
        private static readonly int[] Horas = { 8, 10, 13, 15, 17 };

        [FactSqlServer]
        public async Task Dois_pacientes_nao_ficam_com_o_mesmo_horario_do_medico()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var outro = await c.OutroPacienteAsync();

            foreach (var hora in Horas)
            {
                var quando = c.Em(c.DiaDePlantao, hora);
                await SoUmConsegue(
                    () => c.Agendamentos().AdicionarAsync(Consulta(c, c.PacienteId, quando), c.MedicoUsuarioId),
                    () => c.Agendamentos().AdicionarAsync(Consulta(c, outro, quando), c.MedicoUsuarioId));
                Assert.Equal(1, AtivosDoMedico(c, quando));
            }
        }

        [FactSqlServer]
        public async Task Clique_duplo_do_paciente_cria_uma_consulta_so()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var quando = c.Em(c.DiaDePlantao, 9);

            await SoUmConsegue(
                () => c.Agendamentos().AdicionarAsync(c.ConsultaMedica(quando), c.PacienteUsuarioId),
                () => c.Agendamentos().AdicionarAsync(c.ConsultaMedica(quando), c.PacienteUsuarioId));

            Assert.Equal(1, AtivosDoMedico(c, quando));
        }

        [FactSqlServer]
        public async Task Duas_remarcacoes_nao_ficam_com_o_mesmo_horario()
        {
            await DisputarMudancaDeHorario((c, id, _, quando) => c.Agendamentos().RemarcarAsync(
                id, new RemarcarAgendamentoRequest { NovaDataHora = quando }, c.MedicoUsuarioId));
        }

        [FactSqlServer]
        public async Task Duas_edicoes_nao_ficam_com_o_mesmo_horario()
        {
            await DisputarMudancaDeHorario((c, id, paciente, quando) => c.Agendamentos().AtualizarAsync(
                id, Consulta(c, paciente, quando), c.MedicoUsuarioId));
        }

        [FactSqlServer]
        public async Task Travar_a_agenda_fora_de_transacao_e_erro_de_programacao()
        {
            using var c = await CenarioAgenda.CriarAsync();
            using var db = c.Ler();

            // Sem transação a trava seria solta na hora e não protegeria nada.
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => new AgendamentoRepository(db).TravarAgendaDoDiaAsync(c.DiaDePlantao));
        }

        // Duas consultas em horários diferentes tentam ir, juntas, para o mesmo horário de outro plantão.
        private static async Task DisputarMudancaDeHorario(Func<CenarioAgenda, Guid, Guid, DateTime, Task> mudar)
        {
            using var c = await CenarioAgenda.CriarAsync();
            var outro = await c.OutroPacienteAsync();

            foreach (var hora in Horas)
            {
                var a = await c.Agendamentos().AdicionarAsync(Consulta(c, c.PacienteId, c.Em(c.DiaDePlantao, hora)), c.MedicoUsuarioId);
                var b = await c.Agendamentos().AdicionarAsync(Consulta(c, outro, c.Em(c.DiaDePlantao.AddDays(2), hora)), c.MedicoUsuarioId);
                var destino = c.Em(c.DiaDePlantao.AddDays(4), hora);

                await SoUmConsegue(
                    () => mudar(c, a.Id, c.PacienteId, destino),
                    () => mudar(c, b.Id, outro, destino));
                Assert.Equal(1, AtivosDoMedico(c, destino));
            }
        }

        private static AgendamentoRequest Consulta(CenarioAgenda c, Guid pacienteId, DateTime quando)
        {
            var pedido = c.ConsultaMedica(quando);
            pedido.PacienteId = pacienteId;
            return pedido;
        }

        private static int AtivosDoMedico(CenarioAgenda c, DateTime quando)
        {
            using var db = c.Ler();
            return db.Agendamentos.Count(a => a.ProfissionalId == c.MedicoId && a.DataHoraConsulta == quando
                && a.Status != StatusAgendamento.Cancelado);
        }

        // Dispara os dois juntos: um passa e o outro recebe a recusa de negócio de sempre (não um erro 500).
        private static async Task SoUmConsegue(params Func<Task>[] pedidos)
        {
            var erros = await Task.WhenAll(pedidos.Select(p => Task.Run(() => Record.ExceptionAsync(p))));

            var recusa = Assert.Single(erros, e => e != null);
            Assert.IsType<BusinessRuleException>(recusa);
        }
    }
}
