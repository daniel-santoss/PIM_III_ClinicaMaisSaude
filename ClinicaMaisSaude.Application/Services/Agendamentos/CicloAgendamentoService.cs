using System;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.DTOs.Agendamento;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Domain.Common;
using ClinicaMaisSaude.Domain.Entities;
using ClinicaMaisSaude.Domain.Enums;
using ClinicaMaisSaude.Domain.Interfaces;
using ClinicaMaisSaude.Domain.Services;

namespace ClinicaMaisSaude.Application.Services.Agendamentos
{
    /// <summary>
    /// Ciclo de vida de um agendamento depois de criado: mudança de status (com a máquina de estados),
    /// cancelamento lógico, conclusão de exame e controle do resultado do exame.
    /// </summary>
    public class CicloAgendamentoService : ICicloAgendamentoService
    {
        private readonly IAgendamentoRepository _repository;
        private readonly IPacienteRepository _pacientes;
        private readonly IProfissionalRepository _profissionais;
        private readonly IUnitOfWork _unitOfWork;
        private readonly NotificacoesDeAgendamento _avisos;
        private readonly RespostaDeAgendamento _resposta;

        public CicloAgendamentoService(
            IAgendamentoRepository repository,
            IPacienteRepository pacientes,
            IProfissionalRepository profissionais,
            IUnitOfWork unitOfWork,
            NotificacoesDeAgendamento avisos,
            RespostaDeAgendamento resposta)
        {
            _repository = repository;
            _pacientes = pacientes;
            _profissionais = profissionais;
            _unitOfWork = unitOfWork;
            _avisos = avisos;
            _resposta = resposta;
        }

        public async Task<AgendamentoResponse> AlterarStatusAsync(Guid id, int novoStatusInt, Guid usuarioLogadoId)
        {
            var agendamento = await BuscarAgendamentoAsync(id);

            if (!Enum.IsDefined(typeof(StatusAgendamento), novoStatusInt))
                throw new ValidationException("Status inválido.");
            var novoStatus = (StatusAgendamento)novoStatusInt;
            var validacao = MaquinaEstadosAgendamento.ValidarTransicao(agendamento, novoStatus, Relogio.Agora);
            if (!validacao.EhValida)
                throw new BusinessRuleException(validacao.MensagemErro!);

            var statusAntigo = agendamento.Status;
            agendamento.AlterarStatus(novoStatus);
            var tipoEvento = novoStatus == StatusAgendamento.Cancelado
                ? TipoEventoHistorico.Cancelamento
                : TipoEventoHistorico.MudancaStatus;

            // Atômico: status + histórico + avisos de cancelamento.
            Paciente? paciente = null;
            Profissional? profissional = null;
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AtualizarAsync(agendamento);
                await _repository.AdicionarHistoricoAsync(new AgendamentoHistorico(
                    agendamento.Id, tipoEvento, usuarioLogadoId, statusAnterior: statusAntigo, statusNovo: novoStatus));

                paciente = await _pacientes.ObterPorIdAsync(agendamento.PacienteId);
                profissional = await _profissionais.ObterPorIdAsync(agendamento.ProfissionalId);
                if (novoStatus == StatusAgendamento.Cancelado)
                    await _avisos.AvisarCancelamentoAsync(agendamento, paciente, profissional);
            });

            return await _resposta.MontarAsync(agendamento, paciente, profissional);
        }

        public async Task DeletarAsync(Guid id, Guid usuarioLogadoId)
        {
            var agendamento = await BuscarAgendamentoAsync(id);

            // Exclusão lógica: remover de fato apagaria a trilha de auditoria (cascade). Marca como
            // Cancelado e registra o evento; o registro e o histórico ficam (RF09). Repetir não faz nada.
            if (agendamento.Status == StatusAgendamento.Cancelado)
                return;

            var statusAntigo = agendamento.Status;
            agendamento.AlterarStatus(StatusAgendamento.Cancelado);

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AtualizarAsync(agendamento);
                await _repository.AdicionarHistoricoAsync(new AgendamentoHistorico(
                    agendamento.Id, TipoEventoHistorico.Cancelamento, usuarioLogadoId,
                    statusAnterior: statusAntigo, statusNovo: StatusAgendamento.Cancelado,
                    observacao: "Agendamento removido (soft-delete) — registro preservado para auditoria."));
            });
        }

        public async Task ConcluirExameAsync(Guid id, bool exigeResultadoPosterior, Guid usuarioLogadoId)
        {
            var agendamento = await BuscarAgendamentoAsync(id);

            if (agendamento.TipoConsulta != TipoConsulta.Exame)
                throw new BusinessRuleException("Endpoint exclusivo para exames.");

            var validacao = MaquinaEstadosAgendamento.ValidarTransicao(agendamento, StatusAgendamento.Finalizado, Relogio.Agora);
            if (!validacao.EhValida)
                throw new BusinessRuleException(validacao.MensagemErro!);

            var statusAntigo = agendamento.Status;
            agendamento.AlterarStatus(StatusAgendamento.Finalizado);
            if (exigeResultadoPosterior)
                agendamento.ExigirResultadoPosterior();

            // Atômico: finalização do exame + histórico.
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                await _repository.AtualizarAsync(agendamento);
                await _repository.AdicionarHistoricoAsync(new AgendamentoHistorico(
                    agendamento.Id, TipoEventoHistorico.MudancaStatus, usuarioLogadoId,
                    statusAnterior: statusAntigo, statusNovo: StatusAgendamento.Finalizado,
                    observacao: exigeResultadoPosterior ? "Exame concluído — resultado posterior pendente." : null));
            });
        }

        public async Task MarcarResultadoDisponivelAsync(Guid id)
        {
            var agendamento = await BuscarAgendamentoAsync(id);

            if (agendamento.TipoConsulta != TipoConsulta.Exame)
                throw new BusinessRuleException("Apenas agendamentos do tipo Exame podem ter resultado marcado.");
            if (agendamento.Status != StatusAgendamento.Finalizado)
                throw new BusinessRuleException("O exame precisa estar finalizado para marcar resultado disponível.");
            if (!agendamento.ExigeResultadoPosterior)
                throw new BusinessRuleException("Este exame não requer notificação de resultado posterior.");

            agendamento.MarcarResultadoDisponivel();
            await _repository.AtualizarAsync(agendamento);
            await _avisos.AvisarResultadoDisponivelAsync(agendamento, await _pacientes.ObterPorIdAsync(agendamento.PacienteId));
        }

        public async Task MarcarResultadoRetiradoAsync(Guid id)
        {
            var agendamento = await BuscarAgendamentoAsync(id);

            if (!agendamento.ExigeResultadoPosterior)
                throw new BusinessRuleException("Este exame não possui controle de resultado.");
            if (!agendamento.ResultadoDisponivel)
                throw new BusinessRuleException("O resultado ainda não foi marcado como disponível.");

            agendamento.MarcarResultadoRetirado();
            await _repository.AtualizarAsync(agendamento);
        }

        private async Task<Agendamento> BuscarAgendamentoAsync(Guid id) =>
            await _repository.ObterPorIdAsync(id) ?? throw new NotFoundException("Agendamento não encontrado.");
    }
}
