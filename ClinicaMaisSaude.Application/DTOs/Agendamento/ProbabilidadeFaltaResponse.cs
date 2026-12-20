using System;

namespace ClinicaMaisSaude.Application.DTOs.Agendamento
{
    /// <summary>Risco de o paciente faltar à consulta (GET /api/Agendamentos/{id}/probabilidade-falta).</summary>
    public class ProbabilidadeFaltaResponse
    {
        public Guid AgendamentoId { get; set; }
        public double Probabilidade { get; set; }
        public string Nivel { get; set; } = string.Empty;
    }
}
