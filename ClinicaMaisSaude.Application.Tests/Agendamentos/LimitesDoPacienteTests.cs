using System;
using System.Collections.Generic;
using ClinicaMaisSaude.Application.Configuracao;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Application.Services.Agendamentos;
using ClinicaMaisSaude.Domain.Common;
using ClinicaMaisSaude.Domain.Entities;
using ClinicaMaisSaude.Domain.Enums;
using Xunit;

namespace ClinicaMaisSaude.Application.Tests.Agendamentos
{
    // Limites do paciente que agenda ou remarca sozinho. Lógica pura: os casos que os testes de
    // caracterização (com banco) não cobrem.
    public class LimitesDoPacienteTests
    {
        private static readonly ConfiguracaoAgendamento Padrao = new(); // 2 por dia, 3 criados por dia
        private static readonly Guid Paciente = Guid.NewGuid();
        private const int Cardiologia = (int)EspecialidadeMedica.Cardiologia;

        private static Agendamento Consulta(DateTime quando, StatusAgendamento status = StatusAgendamento.Agendado, int? especialidade = null)
        {
            var a = new Agendamento(Paciente, Guid.NewGuid(), quando, TipoProfissional.Medico, TipoConsulta.ConsultaMedica);
            a.DefinirEspecialidade(especialidade);
            a.AlterarStatus(status);
            return a;
        }

        [Fact]
        public void Consulta_finalizada_ha_menos_de_60_dias_bloqueia_a_mesma_especialidade()
        {
            var historico = new List<Agendamento> { Consulta(Relogio.Agora.AddDays(-30), StatusAgendamento.Finalizado, Cardiologia) };

            var erro = Assert.Throws<BusinessRuleException>(() =>
                LimitesDoPaciente.VerificarNovoAgendamento(historico, Relogio.Agora.AddDays(5), Cardiologia, Padrao));

            Assert.StartsWith("Consulta Recente: Você realizou uma consulta de Cardiologia há menos de 60 dias.", erro.Message);
        }

        [Fact]
        public void Consulta_finalizada_ha_mais_de_60_dias_libera_a_especialidade()
        {
            var historico = new List<Agendamento> { Consulta(Relogio.Agora.AddDays(-90), StatusAgendamento.Finalizado, Cardiologia) };

            LimitesDoPaciente.VerificarNovoAgendamento(historico, Relogio.Agora.AddDays(5), Cardiologia, Padrao);
        }

        [Fact]
        public void Consulta_cancelada_ou_perdida_nao_conta_no_limite_do_dia()
        {
            var dia = Relogio.Agora.Date.AddDays(3);
            var historico = new List<Agendamento>
            {
                Consulta(dia.AddHours(9), StatusAgendamento.Cancelado),
                Consulta(dia.AddHours(10), StatusAgendamento.Faltou),
                Consulta(dia.AddHours(11)),
            };

            // Só 1 ativa no dia; o limite é 2. (Os 3 foram criados hoje, mas o limite de criados é 3: a
            // nova seria a 4ª, então usamos um limite de criados maior para isolar a regra do dia.)
            LimitesDoPaciente.VerificarNovoAgendamento(historico, dia.AddHours(14), null,
                new ConfiguracaoAgendamento { MaxAgendamentosCriadosPorDia = 10 });
        }

        [Fact]
        public void Remarcar_nao_conta_a_propria_consulta_no_limite_do_dia()
        {
            var dia = Relogio.Agora.Date.AddDays(3);
            var remarcada = Consulta(dia.AddHours(9));
            var outra = Consulta(dia.AddHours(10));

            // No novo horário do mesmo dia ficam ela e mais 1: dentro do limite de 2.
            LimitesDoPaciente.VerificarRemarcacao(new[] { remarcada, outra }, remarcada, dia.AddHours(15), Padrao);
        }

        [Fact]
        public void Remarcar_para_um_dia_que_ja_tem_duas_consultas_e_recusado()
        {
            var destino = Relogio.Agora.Date.AddDays(5);
            var remarcada = Consulta(Relogio.Agora.Date.AddDays(3).AddHours(9));
            var historico = new[] { remarcada, Consulta(destino.AddHours(9)), Consulta(destino.AddHours(10)) };

            var erro = Assert.Throws<BusinessRuleException>(() =>
                LimitesDoPaciente.VerificarRemarcacao(historico, remarcada, destino.AddHours(15), Padrao));

            Assert.StartsWith("Você já atingiu o limite de 2 consultas ativas agendadas para o dia", erro.Message);
        }

        [Fact]
        public void Remarcar_com_outra_consulta_aberta_da_mesma_especialidade_e_recusado()
        {
            var remarcada = Consulta(Relogio.Agora.Date.AddDays(3).AddHours(9), especialidade: Cardiologia);
            var historico = new[] { remarcada, Consulta(Relogio.Agora.Date.AddDays(8).AddHours(9), especialidade: Cardiologia) };

            var erro = Assert.Throws<BusinessRuleException>(() =>
                LimitesDoPaciente.VerificarRemarcacao(historico, remarcada, Relogio.Agora.Date.AddDays(4).AddHours(9), Padrao));

            Assert.StartsWith("Você já possui outro agendamento ativo para a especialidade Cardiologia.", erro.Message);
        }
    }
}
