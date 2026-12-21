using System.Text.Json.Serialization;

namespace ClinicaMaisSaude.Application.DTOs.Perfil
{
    /// <summary>
    /// Perfil do usuário logado (GET /api/Perfil). Paciente e profissional usam o mesmo formato;
    /// crm, ufCrm e especialidades só aparecem quando têm valor, então o JSON do paciente não os traz.
    /// </summary>
    public class PerfilResponse
    {
        public string Tipo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Telefone { get; set; }
        public string Cpf { get; set; } = string.Empty;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Crm { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? UfCrm { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<EspecialidadeDoPerfilResponse>? Especialidades { get; set; }

        public string? FotoBase64 { get; set; }
    }

    public class EspecialidadeDoPerfilResponse
    {
        public int Id { get; set; }
    }

    /// <summary>Resposta do envio de foto: a mensagem e a foto já convertida.</summary>
    public class FotoAtualizadaResponse
    {
        public string Mensagem { get; set; } = string.Empty;
        public string FotoBase64 { get; set; } = string.Empty;
    }
}
