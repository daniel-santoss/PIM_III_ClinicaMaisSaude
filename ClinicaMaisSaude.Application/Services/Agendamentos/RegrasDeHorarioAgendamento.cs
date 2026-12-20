using System;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Domain.Constants;
using ClinicaMaisSaude.Domain.Enums;
using ClinicaMaisSaude.Domain.Interfaces;
using ClinicaMaisSaude.Domain.Services;

namespace ClinicaMaisSaude.Application.Services.Agendamentos
{
    /// <summary>
    /// Regras de horário de um agendamento: expediente, plantão 12x36, choque de horário do paciente e do
    /// profissional e a escolha do profissional (delegação). Cada verificação lança a mensagem que o
    /// usuário vê.
    /// </summary>
    public class RegrasDeHorarioAgendamento
    {
        private readonly IProfissionalRepository _profissionais;
        private readonly IConflitoHorarioService _conflitos;
        private readonly IDelegacaoProfissionalService _delegacao;

        public RegrasDeHorarioAgendamento(
            IProfissionalRepository profissionais, IConflitoHorarioService conflitos, IDelegacaoProfissionalService delegacao)
        {
            _profissionais = profissionais;
            _conflitos = conflitos;
            _delegacao = delegacao;
        }

        /// <summary>O horário precisa caber no expediente (07:00 às 19:00, fora da pausa das 12:00 às 13:00).</summary>
        public static void ValidarExpediente(DateTime dataHora, TipoConsulta tipoConsulta)
        {
            var fim = dataHora.TimeOfDay.Add(TimeSpan.FromMinutes(TipoConsultaDuracao.ObterDuracao(tipoConsulta)));
            if (!Expediente.DentroDoExpediente(dataHora.TimeOfDay, fim))
                throw new BusinessRuleException("Horário fora do expediente da clínica (07:00 às 19:00, com pausa das 12:00 às 13:00).");
        }

        /// <summary>
        /// Escala 12x36: quando o profissional já está definido (retorno, remarcação), ele precisa estar de
        /// plantão no dia, na escala do dia e sem ausência registrada.
        /// </summary>
        public async Task GarantirProfissionalDePlantaoAsync(Guid profissionalId, DateTime dataHora)
        {
            var profissional = await _profissionais.ObterPorIdAsync(profissionalId)
                ?? throw new NotFoundException("Profissional não encontrado.");
            var ausentes = await _profissionais.ObterIdsAusentesNoDiaAsync(dataHora);
            if (!profissional.EscaladoNoDia(dataHora) || ausentes.Contains(profissionalId))
                throw new BusinessRuleException($"O profissional responsável não está de plantão em {dataHora:dd/MM/yyyy}. Escolha outra data.");
        }

        public async Task GarantirPacienteLivreAsync(Guid pacienteId, DateTime dataHora, TipoConsulta tipoConsulta, Guid? ignorarAgendamentoId)
        {
            if (await _conflitos.ExisteConflitoPacienteAsync(pacienteId, dataHora, tipoConsulta, ignorarAgendamentoId))
                throw new BusinessRuleException("O paciente já possui um agendamento neste horário ou em horário conflitante.");
        }

        /// <summary>Lança <paramref name="mensagem"/> se o profissional já tiver outro atendimento no horário.</summary>
        public async Task GarantirProfissionalLivreAsync(Guid profissionalId, DateTime dataHora, TipoConsulta tipoConsulta, Guid? ignorarAgendamentoId, string mensagem)
        {
            if (await _conflitos.ExisteConflitoProfissionalAsync(profissionalId, dataHora, tipoConsulta, ignorarAgendamentoId))
                throw new BusinessRuleException(mensagem);
        }

        /// <summary>Escolhe o profissional de plantão e livre com menos atendimentos (ver DelegacaoProfissionalService).</summary>
        public Task<Guid> DelegarAsync(TipoProfissional tipoProfissional, TipoConsulta tipoConsulta, DateTime dataHora, Guid? ignorarAgendamentoId, int? especialidadeId) =>
            _delegacao.DelegarAsync(tipoProfissional, tipoConsulta, dataHora, ignorarAgendamentoId, especialidadeId);
    }
}
