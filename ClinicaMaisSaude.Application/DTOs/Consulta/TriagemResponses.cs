using System;
using System.Text.Json.Serialization;

namespace ClinicaMaisSaude.Application.DTOs.Consulta
{
    /// <summary>
    /// Sugestão da triagem por IA (POST /api/Consultas/sugerir-tipo). Há três formatos, e só os
    /// campos com valor vão para o JSON:
    /// - normal: tipoProfissional, especialidade, tipoConsulta, tipo e justificativa (vindos da IA);
    /// - crise emocional: crise, mensagem de apoio e a sugestão de Psiquiatria;
    /// - injeção de prompt: só a justificativa com o texto legal.
    /// </summary>
    public class SugestaoTriagemResponse
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? Crise { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Mensagem { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? TipoProfissional { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Especialidade { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? TipoConsulta { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Tipo { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Justificativa { get; set; }
    }

    /// <summary>Uso inadequado da IA, para a tela de violações do admin.</summary>
    public class ViolacaoIaResponse
    {
        public Guid Id { get; set; }
        /// <summary>Id da CONTA (usuário) que cometeu a violação, apesar do nome.</summary>
        public Guid PacienteId { get; set; }
        public string PacienteNome { get; set; } = string.Empty;
        public string PacienteCpf { get; set; } = string.Empty;
        public string PacienteTipo { get; set; } = string.Empty;
        public string? PacienteFotoBase64 { get; set; }
        public string TipoViolacao { get; set; } = string.Empty;
        public string TextoInserido { get; set; } = string.Empty;
        public DateTime DtCriado { get; set; }
        /// <summary>Sempre false desde a Fase 6 (o aviso virou notificação); mantido para não quebrar o front.</summary>
        public bool PenalidadeRemovidaAguardandoLogin { get; set; }
        public DateTime? IABloqueadaAte { get; set; }
        public DateTime? ContaBloqueadaAte { get; set; }
        public bool BanidoPermanente { get; set; }
    }

    /// <summary>Versão resumida das violações (rota de depuração do admin).</summary>
    public class ViolacaoIaResumoResponse
    {
        public Guid Id { get; set; }
        public Guid PacienteId { get; set; }
        public string TipoViolacao { get; set; } = string.Empty;
        public string TextoInserido { get; set; } = string.Empty;
        public DateTime DtCriado { get; set; }
    }
}
