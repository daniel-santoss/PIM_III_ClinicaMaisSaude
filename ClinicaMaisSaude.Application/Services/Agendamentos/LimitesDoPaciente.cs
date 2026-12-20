using System;
using System.Collections.Generic;
using System.Linq;
using ClinicaMaisSaude.Application.Configuracao;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Domain.Common;
using ClinicaMaisSaude.Domain.Entities;
using ClinicaMaisSaude.Domain.Enums;

namespace ClinicaMaisSaude.Application.Services.Agendamentos
{
    /// <summary>
    /// Limites que valem quando o PRÓPRIO paciente agenda ou remarca (a equipe da clínica não tem esses
    /// limites). Lógica pura sobre os agendamentos do paciente: não acessa banco.
    /// </summary>
    public static class LimitesDoPaciente
    {
        public static void VerificarNovoAgendamento(
            IEnumerable<Agendamento> doPaciente, DateTime dataHora, int? especialidadeId, ConfiguracaoAgendamento limites)
        {
            var agendamentos = doPaciente.ToList();

            // 1. Consultas ativas no mesmo dia.
            var consultasNoMesmoDia = agendamentos.Count(a =>
                a.DataHoraConsulta.Date == dataHora.Date && EstaAtivo(a));
            if (consultasNoMesmoDia >= limites.MaxConsultasNoMesmoDia)
                throw new BusinessRuleException($"Você já atingiu o limite de {limites.MaxConsultasNoMesmoDia} consultas ativas agendadas para o dia {dataHora:dd/MM/yyyy}.");

            // 2. Agendamentos criados hoje (DtCriado já está no horário de Brasília).
            var hoje = Relogio.Hoje;
            if (agendamentos.Count(a => a.DtCriado.Date == hoje) >= limites.MaxAgendamentosCriadosPorDia)
                throw new BusinessRuleException($"Você atingiu o limite de {limites.MaxAgendamentosCriadosPorDia} agendamentos criados por dia. Tente novamente amanhã.");

            if (!especialidadeId.HasValue)
                return;
            var nomeEspecialidade = ((EspecialidadeMedica)especialidadeId.Value).ToString();

            // 3. Uma consulta ativa por especialidade.
            if (agendamentos.Any(a => (int?)a.EspecialidadeId == especialidadeId && EstaEmAberto(a)))
                throw new BusinessRuleException($"Você já possui um agendamento ativo para a especialidade {nomeEspecialidade}. Não é permitido possuir mais de um agendamento ativo para a mesma especialidade simultaneamente.");

            // 4. Depois de uma consulta finalizada, 60 dias até o próximo agendamento pelo app na mesma especialidade.
            var sessentaDiasAtras = Relogio.Agora.AddDays(-60);
            if (agendamentos.Any(a =>
                    (int?)a.EspecialidadeId == especialidadeId &&
                    a.Status == StatusAgendamento.Finalizado &&
                    a.DataHoraConsulta >= sessentaDiasAtras))
                throw new BusinessRuleException($"Consulta Recente: Você realizou uma consulta de {nomeEspecialidade} há menos de 60 dias. Por razões clínicas, um novo agendamento para esta especialidade só pode ser efetuado diretamente pela equipe da clínica.");
        }

        public static void VerificarRemarcacao(
            IEnumerable<Agendamento> doPaciente, Agendamento remarcado, DateTime novaDataHora, ConfiguracaoAgendamento limites)
        {
            var outros = doPaciente.Where(a => a.Id != remarcado.Id).ToList();

            var consultasNoMesmoDia = outros.Count(a => a.DataHoraConsulta.Date == novaDataHora.Date && EstaAtivo(a));
            if (consultasNoMesmoDia >= limites.MaxConsultasNoMesmoDia)
                throw new BusinessRuleException($"Você já atingiu o limite de {limites.MaxConsultasNoMesmoDia} consultas ativas agendadas para o dia {novaDataHora:dd/MM/yyyy}.");

            if (remarcado.EspecialidadeId.HasValue &&
                outros.Any(a => a.EspecialidadeId == remarcado.EspecialidadeId && EstaEmAberto(a)))
            {
                var nomeEspecialidade = ((EspecialidadeMedica)remarcado.EspecialidadeId.Value).ToString();
                throw new BusinessRuleException($"Você já possui outro agendamento ativo para a especialidade {nomeEspecialidade}. Não é permitido possuir mais de um agendamento ativo para a mesma especialidade simultaneamente.");
            }
        }

        // Conta para o limite do dia: tudo que não foi cancelado nem perdido por falta.
        private static bool EstaAtivo(Agendamento a) =>
            a.Status != StatusAgendamento.Cancelado && a.Status != StatusAgendamento.Faltou;

        // Ainda em aberto: ativo e não finalizado.
        private static bool EstaEmAberto(Agendamento a) =>
            EstaAtivo(a) && a.Status != StatusAgendamento.Finalizado;
    }
}
