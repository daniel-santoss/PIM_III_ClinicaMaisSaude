using System;
using System.Threading.Tasks;
using ClinicaMaisSaude.Domain.Entities;
using ClinicaMaisSaude.Domain.Interfaces;

namespace ClinicaMaisSaude.Application.Services.Agendamentos
{
    /// <summary>Os avisos que o paciente e o profissional recebem sobre um agendamento (texto e destino).</summary>
    public class NotificacoesDeAgendamento
    {
        private readonly INotificacaoRepository _notificacoes;

        public NotificacoesDeAgendamento(INotificacaoRepository notificacoes)
        {
            _notificacoes = notificacoes;
        }

        public async Task AvisarCriacaoAsync(Agendamento a, Paciente paciente, Profissional? profissional, bool ehRetorno)
        {
            var quando = $"{a.DataHoraConsulta:dd/MM/yyyy HH:mm}";
            if (profissional != null)
            {
                var msgProfissional = ehRetorno
                    ? $"Retorno de {paciente.Pessoa?.Nome} agendado para {quando}."
                    : $"Nova consulta de {paciente.Pessoa?.Nome} agendada para {quando}.";
                await Enviar(profissional.UsuarioId, "Novo Agendamento", msgProfissional, a);
            }

            var nomeProfissional = NomeOuNA(profissional?.Pessoa?.Nome);
            var msgPaciente = ehRetorno
                ? $"Seu retorno com {nomeProfissional} foi agendado para {quando}."
                : $"Sua consulta com {nomeProfissional} foi agendada para {quando}.";
            await Enviar(paciente.UsuarioId!.Value, "Consulta Agendada", msgPaciente, a);
        }

        public async Task AvisarCancelamentoAsync(Agendamento a, Paciente? paciente, Profissional? profissional)
        {
            var quando = $"{a.DataHoraConsulta:dd/MM/yyyy HH:mm}";
            if (paciente != null)
                await Enviar(paciente.UsuarioId!.Value, "Consulta Cancelada",
                    $"Sua consulta com {NomeOuNA(profissional?.Pessoa?.Nome)} em {quando} foi cancelada.", a);
            if (profissional != null)
                await Enviar(profissional.UsuarioId, "Consulta Cancelada",
                    $"A consulta com {NomeOuNA(paciente?.Pessoa?.Nome)} em {quando} foi cancelada.", a);
        }

        public async Task AvisarRemarcacaoAsync(Agendamento a, Paciente? paciente, Profissional? profissional, DateTime novaDataHora)
        {
            var quando = $"{novaDataHora:dd/MM/yyyy HH:mm}";
            if (paciente != null)
                await Enviar(paciente.UsuarioId!.Value, "Consulta Remarcada", $"Sua consulta foi remarcada para {quando}.", a);
            if (profissional != null)
                await Enviar(profissional.UsuarioId, "Consulta Remarcada",
                    $"A consulta com {NomeOuNA(paciente?.Pessoa?.Nome)} foi remarcada para {quando}.", a);
        }

        public async Task AvisarResultadoDisponivelAsync(Agendamento a, Paciente? paciente)
        {
            if (paciente != null)
                await Enviar(paciente.UsuarioId!.Value, "Resultado de Exame",
                    $"O resultado do seu exame de {a.DataHoraConsulta:dd/MM/yyyy} já está disponível para retirada.", a);
        }

        private Task Enviar(Guid usuarioId, string titulo, string mensagem, Agendamento a) =>
            _notificacoes.AdicionarAsync(new Notificacao(usuarioId, titulo, mensagem, a.Id, link: $"agendamentos?id={a.Id}"));

        private static string NomeOuNA(string? nome) => nome ?? "N/A";
    }
}
