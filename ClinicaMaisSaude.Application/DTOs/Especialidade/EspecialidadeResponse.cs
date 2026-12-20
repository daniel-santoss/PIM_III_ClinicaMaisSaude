namespace ClinicaMaisSaude.Application.DTOs.Especialidade
{
    /// <summary>Especialidade médica com o nome para exibição (ex.: 1, "Clínica Geral").</summary>
    public class EspecialidadeResponse
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
    }
}
