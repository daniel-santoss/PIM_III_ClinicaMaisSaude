using System;

namespace ClinicaMaisSaude.Application.DTOs.Paciente
{
    public class PacienteResponse
    {
        public Guid Id { get; set; }
        // Anuláveis: a identidade vem da Pessoa, e o vínculo (PessoaId) ainda é opcional no modelo (backlog E1-08).
        public string? Nome { get; set; }
        public string? Cpf { get; set; }
        public string? Telefone { get; set; }
        public string? Email { get; set; }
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