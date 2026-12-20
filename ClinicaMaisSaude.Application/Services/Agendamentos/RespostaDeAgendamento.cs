using System.Linq;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.DTOs.Agendamento;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Domain.Entities;
using ClinicaMaisSaude.Domain.Enums;
using ClinicaMaisSaude.Domain.Interfaces;

namespace ClinicaMaisSaude.Application.Services.Agendamentos
{
    /// <summary>Monta o AgendamentoResponse: nomes, fotos e a probabilidade de falta calculada na hora.</summary>
    public class RespostaDeAgendamento
    {
        private readonly IPacienteRepository _pacientes;
        private readonly IProfissionalRepository _profissionais;
        private readonly IProbabilidadeFaltaService _probabilidade;

        public RespostaDeAgendamento(IPacienteRepository pacientes, IProfissionalRepository profissionais, IProbabilidadeFaltaService probabilidade)
        {
            _pacientes = pacientes;
            _profissionais = profissionais;
            _probabilidade = probabilidade;
        }

        /// <summary>Carrega paciente e profissional e monta a resposta.</summary>
        public async Task<AgendamentoResponse> MontarAsync(Agendamento a)
        {
            var paciente = await _pacientes.ObterPorIdAsync(a.PacienteId);
            var profissional = await _profissionais.ObterPorIdAsync(a.ProfissionalId);
            return await MontarAsync(a, paciente, profissional);
        }

        /// <summary>Monta a resposta com paciente e profissional já carregados.</summary>
        public async Task<AgendamentoResponse> MontarAsync(Agendamento a, Paciente? paciente, Profissional? profissional)
        {
            var (probabilidade, nivel) = await _probabilidade.CalcularProbabilidadeAsync(a.PacienteId, a.DataHoraConsulta);
            var resposta = Mapear(a, paciente?.Pessoa?.Nome ?? "N/A", profissional?.Pessoa?.Nome ?? "N/A",
                a.EspecialidadeId.HasValue ? ((EspecialidadeMedica)a.EspecialidadeId.Value).ToString() : "",
                paciente?.Usuario?.FotoBase64, profissional?.Usuario?.FotoBase64);
            resposta.ProbabilidadeFalta = probabilidade;
            resposta.NivelProbabilidadeFalta = nivel;
            return resposta;
        }

        /// <summary>
        /// Versão das listagens: o paciente vem carregado no próprio agendamento e, sem especialidade
        /// gravada, mostra a primeira especialidade do profissional.
        /// </summary>
        public async Task<AgendamentoResponse> MontarParaListaAsync(Agendamento a, Profissional? profissional)
        {
            var especialidade = a.EspecialidadeId.HasValue
                ? ((EspecialidadeMedica)a.EspecialidadeId.Value).ToString()
                : (profissional?.Especialidades.FirstOrDefault()?.EspecialidadeId.ToString() ?? "");

            var (probabilidade, nivel) = await _probabilidade.CalcularProbabilidadeAsync(a.PacienteId, a.DataHoraConsulta);
            var resposta = Mapear(a, a.Paciente?.Pessoa?.Nome ?? "N/A", profissional?.Pessoa?.Nome ?? "N/A", especialidade,
                a.Paciente?.Usuario?.FotoBase64, profissional?.Usuario?.FotoBase64);
            resposta.ProbabilidadeFalta = probabilidade;
            resposta.NivelProbabilidadeFalta = nivel;
            return resposta;
        }

        private static AgendamentoResponse Mapear(Agendamento a, string pacienteNome, string profissionalNome, string especialidade,
            string? pacienteFoto, string? profissionalFoto) => new()
        {
            Id = a.Id,
            PacienteId = a.PacienteId,
            PacienteNome = pacienteNome,
            ProfissionalId = a.ProfissionalId,
            NomeProfissional = profissionalNome,
            DataHoraConsulta = a.DataHoraConsulta,
            TipoProfissional = a.TipoProfissional.ToString(),
            TipoConsulta = a.TipoConsulta.ToString(),
            Especialidade = especialidade,
            Status = a.Status.ToString(),
            AgendamentoOrigemId = a.AgendamentoOrigemId,
            ResultadoDisponivel = a.ResultadoDisponivel,
            ExigeResultadoPosterior = a.ExigeResultadoPosterior,
            ResultadoRetirado = a.ResultadoRetirado,
            DtCriado = a.DtCriado,
            PacienteFotoBase64 = pacienteFoto,
            ProfissionalFotoBase64 = profissionalFoto
        };
    }
}
