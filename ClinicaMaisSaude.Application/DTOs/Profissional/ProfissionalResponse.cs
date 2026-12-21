using System;

namespace ClinicaMaisSaude.Application.DTOs.Profissional
{
    /// <summary>Profissional aberto para edição na tela de usuários (GET /api/Profissionais/{id}).</summary>
    public class ProfissionalResponse
    {
        public Guid Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? Crm { get; set; }
        public string? UfCrm { get; set; }
        public string TipoProfissional { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int Escala { get; set; }
        public DateTime InicioPlantoes { get; set; }
    }

    /// <summary>Profissional depois da edição (PUT /api/Profissionais/{id}).</summary>
    public class ProfissionalAtualizadoResponse
    {
        public Guid Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Cpf { get; set; } = string.Empty;
        public string? Telefone { get; set; }
        public string Email { get; set; } = string.Empty;
        public string TipoProfissional { get; set; } = string.Empty;
        public int Escala { get; set; }
        public DateTime InicioPlantoes { get; set; }
    }
}
