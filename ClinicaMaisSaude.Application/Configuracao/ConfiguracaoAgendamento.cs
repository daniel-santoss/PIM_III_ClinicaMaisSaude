using System.ComponentModel.DataAnnotations;

namespace ClinicaMaisSaude.Application.Configuracao
{
    /// <summary>Seção "AgendamentoConfig": limites que o paciente tem ao agendar pelo app ou portal.</summary>
    public sealed class ConfiguracaoAgendamento
    {
        public const string Secao = "AgendamentoConfig";

        [Range(1, 20, ErrorMessage = "AgendamentoConfig:MaxConsultasNoMesmoDia deve ficar entre 1 e 20.")]
        public int MaxConsultasNoMesmoDia { get; set; } = 2;

        [Range(1, 50, ErrorMessage = "AgendamentoConfig:MaxAgendamentosCriadosPorDia deve ficar entre 1 e 50.")]
        public int MaxAgendamentosCriadosPorDia { get; set; } = 3;
    }
}
