using System;
using System.Linq;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.DTOs.Agendamento;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Domain.Enums;
using ClinicaMaisSaude.Infrastructure.Tests.SqlServer;
using Xunit;

namespace ClinicaMaisSaude.Infrastructure.Tests.Agendamentos
{
    /// <summary>
    /// Testes de CARACTERIZAÇÃO do agendamento: fotografam o comportamento atual (regras, mensagens,
    /// histórico e notificações) antes de dividir o AgendamentoService. Depois da divisão, os mesmos
    /// testes precisam continuar passando. Se um deles quebrar, a refatoração mudou comportamento.
    /// </summary>
    public class AgendamentoCaracterizacaoTests
    {
        private static async Task<T> Falha<T>(Func<Task> acao) where T : Exception =>
            await Assert.ThrowsAsync<T>(acao);

        // ───────────── Criação ─────────────

        [FactSqlServer]
        public async Task Paciente_agenda_consulta_com_historico_e_duas_notificacoes()
        {
            using var c = await CenarioAgenda.CriarAsync();

            var r = await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.PacienteUsuarioId);

            Assert.Equal("Agendado", r.Status);
            Assert.Equal(c.MedicoId, r.ProfissionalId);
            Assert.Equal("João Médico", r.NomeProfissional);
            Assert.Equal("Maria Paciente", r.PacienteNome);
            using var db = c.Ler();
            var historico = Assert.Single(db.AgendamentoHistoricos.Where(h => h.AgendamentoId == r.Id));
            Assert.Equal(TipoEventoHistorico.Criacao, historico.TipoEvento);
            Assert.Equal(c.PacienteUsuarioId, historico.RealizadoPor);
            var notificacoes = db.Notificacoes.Where(n => n.AgendamentoId == r.Id).ToList();
            Assert.Equal(2, notificacoes.Count);
            Assert.Contains(notificacoes, n => n.UsuarioId == c.PacienteUsuarioId && n.Titulo == "Consulta Agendada");
            Assert.Contains(notificacoes, n => n.UsuarioId == c.MedicoUsuarioId && n.Titulo == "Novo Agendamento");
        }

        [FactSqlServer]
        public async Task Nao_agenda_no_passado()
        {
            using var c = await CenarioAgenda.CriarAsync();

            var erro = await Falha<BusinessRuleException>(() =>
                c.Agendamentos().AdicionarAsync(c.ConsultaMedica(DateTime.Now.AddDays(-1)), c.PacienteUsuarioId));

            Assert.Equal("Não é possível agendar em datas passadas.", erro.Message);
        }

        [FactSqlServer]
        public async Task Nao_agenda_na_pausa_do_almoco()
        {
            using var c = await CenarioAgenda.CriarAsync();

            var erro = await Falha<BusinessRuleException>(() =>
                c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 12, 15)), c.PacienteUsuarioId));

            Assert.StartsWith("Horário fora do expediente da clínica", erro.Message);
        }

        [FactSqlServer]
        public async Task Paciente_inativo_nao_agenda()
        {
            using var c = await CenarioAgenda.CriarAsync();
            using (var db = c.Ler())
            {
                db.Pacientes.Single().Desativar();
                await db.SaveChangesAsync();
            }

            var erro = await Falha<BusinessRuleException>(() =>
                c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.EnfermeiraUsuarioId));

            Assert.Equal("Paciente inválido ou inativo.", erro.Message);
        }

        [FactSqlServer]
        public async Task Paciente_nao_passa_de_duas_consultas_no_mesmo_dia()
        {
            using var c = await CenarioAgenda.CriarAsync();
            await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.PacienteUsuarioId);
            await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 10)), c.PacienteUsuarioId);

            var erro = await Falha<BusinessRuleException>(() =>
                c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 11)), c.PacienteUsuarioId));

            Assert.StartsWith("Você já atingiu o limite de 2 consultas ativas agendadas para o dia", erro.Message);
        }

        [FactSqlServer]
        public async Task Paciente_nao_cria_mais_de_tres_agendamentos_no_mesmo_dia()
        {
            using var c = await CenarioAgenda.CriarAsync();
            await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.PacienteUsuarioId);
            await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao.AddDays(2), 9)), c.PacienteUsuarioId);
            await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao.AddDays(4), 9)), c.PacienteUsuarioId);

            var erro = await Falha<BusinessRuleException>(() =>
                c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao.AddDays(6), 9)), c.PacienteUsuarioId));

            Assert.Equal("Você atingiu o limite de 3 agendamentos criados por dia. Tente novamente amanhã.", erro.Message);
        }

        [FactSqlServer]
        public async Task Paciente_nao_tem_duas_consultas_ativas_da_mesma_especialidade()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var cardiologia = (int)EspecialidadeMedica.Cardiologia;
            await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9), cardiologia), c.PacienteUsuarioId);

            var erro = await Falha<BusinessRuleException>(() =>
                c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao.AddDays(2), 9), cardiologia), c.PacienteUsuarioId));

            Assert.StartsWith("Você já possui um agendamento ativo para a especialidade Cardiologia.", erro.Message);
        }

        [FactSqlServer]
        public async Task Equipe_agendando_para_o_paciente_nao_tem_os_limites_do_paciente()
        {
            using var c = await CenarioAgenda.CriarAsync();
            await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.EnfermeiraUsuarioId);
            await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 10)), c.EnfermeiraUsuarioId);

            var terceira = await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 11)), c.EnfermeiraUsuarioId);

            Assert.Equal("Agendado", terceira.Status);
        }

        [FactSqlServer]
        public async Task Paciente_nao_tem_duas_consultas_no_mesmo_horario()
        {
            using var c = await CenarioAgenda.CriarAsync();
            await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.EnfermeiraUsuarioId);

            var erro = await Falha<BusinessRuleException>(() =>
                c.Agendamentos().AdicionarAsync(c.Exame(c.Em(c.DiaDePlantao, 9)), c.EnfermeiraUsuarioId));

            Assert.Equal("O paciente já possui um agendamento neste horário ou em horário conflitante.", erro.Message);
        }

        [FactSqlServer]
        public async Task Retorno_exige_consulta_aguardando_retorno()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var retorno = c.ConsultaMedica(c.Em(c.DiaDePlantao, 9));
            retorno.TipoConsulta = (int)TipoConsulta.Retorno;

            var erro = await Falha<BusinessRuleException>(() => c.Agendamentos().AdicionarAsync(retorno, c.PacienteUsuarioId));

            Assert.Equal("Retorno só pode ser agendado após uma consulta inicial pendente.", erro.Message);
        }

        [FactSqlServer]
        public async Task Dia_sem_ninguem_de_plantao_nao_aceita_agendamento()
        {
            using var c = await CenarioAgenda.CriarAsync();

            var erro = await Falha<BusinessRuleException>(() =>
                c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDeFolga, 9)), c.PacienteUsuarioId));

            Assert.StartsWith("Nenhum profissional de plantão em", erro.Message);
        }

        // ───────────── Ciclo de vida ─────────────

        [FactSqlServer]
        public async Task Cancelar_registra_cancelamento_e_avisa_paciente_e_profissional()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var a = await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.PacienteUsuarioId);

            var r = await c.Agendamentos().AlterarStatusAsync(a.Id, (int)StatusAgendamento.Cancelado, c.PacienteUsuarioId);

            Assert.Equal("Cancelado", r.Status);
            using var db = c.Ler();
            Assert.Contains(db.AgendamentoHistoricos.Where(h => h.AgendamentoId == a.Id), h =>
                h.TipoEvento == TipoEventoHistorico.Cancelamento && h.StatusAnterior == StatusAgendamento.Agendado);
            Assert.Equal(2, db.Notificacoes.Count(n => n.AgendamentoId == a.Id && n.Titulo == "Consulta Cancelada"));
        }

        [FactSqlServer]
        public async Task Status_inexistente_e_recusado()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var a = await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.PacienteUsuarioId);

            var erro = await Falha<ValidationException>(() => c.Agendamentos().AlterarStatusAsync(a.Id, 99, c.PacienteUsuarioId));

            Assert.Equal("Status inválido.", erro.Message);
        }

        [FactSqlServer]
        public async Task Excluir_e_cancelamento_logico_e_repetir_nao_duplica_historico()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var a = await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.PacienteUsuarioId);

            await c.Agendamentos().DeletarAsync(a.Id, c.EnfermeiraUsuarioId);
            await c.Agendamentos().DeletarAsync(a.Id, c.EnfermeiraUsuarioId);

            using var db = c.Ler();
            Assert.Equal(StatusAgendamento.Cancelado, db.Agendamentos.Single(x => x.Id == a.Id).Status);
            Assert.Single(db.AgendamentoHistoricos.Where(h => h.AgendamentoId == a.Id && h.TipoEvento == TipoEventoHistorico.Cancelamento));
        }

        [FactSqlServer]
        public async Task Concluir_exame_so_vale_para_exame()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var a = await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.PacienteUsuarioId);

            var erro = await Falha<BusinessRuleException>(() => c.Agendamentos().ConcluirExameAsync(a.Id, false, c.EnfermeiraUsuarioId));

            Assert.Equal("Endpoint exclusivo para exames.", erro.Message);
        }

        [FactSqlServer]
        public async Task Resultado_disponivel_exige_exame_finalizado()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var exame = await c.Agendamentos().AdicionarAsync(c.Exame(c.Em(c.DiaDePlantao, 9)), c.EnfermeiraUsuarioId);

            var erro = await Falha<BusinessRuleException>(() => c.Agendamentos().MarcarResultadoDisponivelAsync(exame.Id));

            Assert.Equal(c.EnfermeiraId, exame.ProfissionalId);
            Assert.Equal("O exame precisa estar finalizado para marcar resultado disponível.", erro.Message);
        }

        // ───────────── Remarcação ─────────────

        [FactSqlServer]
        public async Task Remarcar_muda_a_data_registra_de_para_e_avisa_os_dois()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var a = await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.PacienteUsuarioId);
            var novaData = c.Em(c.DiaDePlantao.AddDays(2), 14);

            var r = await c.Agendamentos().RemarcarAsync(a.Id, new RemarcarAgendamentoRequest { NovaDataHora = novaData, Observacao = "Pedido do paciente" }, c.PacienteUsuarioId);

            Assert.Equal(novaData, r.DataHoraConsulta);
            using var db = c.Ler();
            var historico = Assert.Single(db.AgendamentoHistoricos.Where(h => h.AgendamentoId == a.Id && h.TipoEvento == TipoEventoHistorico.Remarcacao));
            Assert.Equal(c.Em(c.DiaDePlantao, 9), historico.DataAnterior);
            Assert.Equal(novaData, historico.DataNova);
            Assert.Equal("Pedido do paciente", historico.Observacao);
            Assert.Equal(2, db.Notificacoes.Count(n => n.AgendamentoId == a.Id && n.Titulo == "Consulta Remarcada"));
        }

        [FactSqlServer]
        public async Task Nao_remarca_consulta_cancelada()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var a = await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.PacienteUsuarioId);
            await c.Agendamentos().AlterarStatusAsync(a.Id, (int)StatusAgendamento.Cancelado, c.PacienteUsuarioId);

            var erro = await Falha<BusinessRuleException>(() => c.Agendamentos().RemarcarAsync(a.Id,
                new RemarcarAgendamentoRequest { NovaDataHora = c.Em(c.DiaDePlantao.AddDays(2), 9), Observacao = "Tentativa" }, c.PacienteUsuarioId));

            Assert.Equal("Não é possível remarcar um agendamento cancelado ou finalizado.", erro.Message);
        }

        [FactSqlServer]
        public async Task Nao_remarca_para_dia_de_folga_do_profissional()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var a = await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.PacienteUsuarioId);

            var erro = await Falha<BusinessRuleException>(() => c.Agendamentos().RemarcarAsync(a.Id,
                new RemarcarAgendamentoRequest { NovaDataHora = c.Em(c.DiaDeFolga, 9), Observacao = "Tentativa" }, c.PacienteUsuarioId));

            Assert.StartsWith("O profissional responsável não está de plantão em", erro.Message);
        }

        // ───────────── Leitura e agenda ─────────────

        [FactSqlServer]
        public async Task Horario_ocupado_some_da_lista_de_horarios_livres()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var consulta = (int)TipoConsulta.ConsultaMedica;
            var antes = await c.Agendamentos().ObterHorariosDisponiveisAsync(c.DiaDePlantao, consulta);

            await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.PacienteUsuarioId);
            var depois = await c.Agendamentos().ObterHorariosDisponiveisAsync(c.DiaDePlantao, consulta);

            Assert.Contains("09:00", antes);
            Assert.DoesNotContain("12:00", antes); // pausa do almoço
            Assert.DoesNotContain("09:00", depois);
            Assert.Equal(antes.Count - 1, depois.Count);
        }

        [FactSqlServer]
        public async Task Dia_de_folga_nao_tem_horarios_livres()
        {
            using var c = await CenarioAgenda.CriarAsync();

            var horarios = await c.Agendamentos().ObterHorariosDisponiveisAsync(c.DiaDeFolga, (int)TipoConsulta.ConsultaMedica);

            Assert.Empty(horarios);
        }

        [FactSqlServer]
        public async Task Buscar_agendamento_inexistente_e_404()
        {
            using var c = await CenarioAgenda.CriarAsync();

            var erro = await Falha<NotFoundException>(() => c.Agendamentos().BuscarPorIdAsync(Guid.NewGuid()));

            Assert.Equal("Agendamento não encontrado.", erro.Message);
        }

        [FactSqlServer]
        public async Task Historico_mostra_quem_fez_cada_acao()
        {
            using var c = await CenarioAgenda.CriarAsync();
            var a = await c.Agendamentos().AdicionarAsync(c.ConsultaMedica(c.Em(c.DiaDePlantao, 9)), c.PacienteUsuarioId);
            await c.Agendamentos().AlterarStatusAsync(a.Id, (int)StatusAgendamento.Cancelado, c.EnfermeiraUsuarioId);

            var historico = (await c.Agendamentos().ObterHistoricoAsync(a.Id)).ToList();

            Assert.Equal(2, historico.Count);
            Assert.Contains(historico, h => h.TipoEvento == "Criacao" && h.NomeRealizadoPor == "Maria Paciente");
            Assert.Contains(historico, h => h.TipoEvento == "Cancelamento" && h.NomeRealizadoPor == "Ana Enfermeira");
        }
    }
}
