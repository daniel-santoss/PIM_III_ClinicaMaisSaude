using System;

namespace ClinicaMaisSaude.Application.DTOs.Paciente
{
    public class PacienteResponse
    {
        public Guid Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Cpf { get; set; } = string.Empty;
        public string? Telefone { get; set; }
        public string Email { get; set; } = string.Empty;
        public Guid? UsuarioId { get; set; }
        public string Tipo { get; set; } = "Paciente";
        public bool TemProblemaMemoria { get; set; }
        public DateTime? UltimoAcesso { get; set; }
        public bool IsBanidoPermanente { get; set; }
        public string? FotoBase64 { get; set; }
        /// <summary>Escala 12x36 (só para profissionais; nulo para pacientes).</summary>
        public int? Escala { get; set; }
        /// <summary>Primeiro plantão (só para profissionais).</summary>
        public DateTime? InicioPlantoes { get; set; }
    }
}