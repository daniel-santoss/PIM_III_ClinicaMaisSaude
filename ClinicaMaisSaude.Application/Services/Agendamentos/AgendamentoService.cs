using System;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.Configuracao;
using ClinicaMaisSaude.Application.DTOs.Agendamento;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Domain.Common;
using ClinicaMaisSaude.Domain.Entities;
using ClinicaMaisSaude.Domain.Enums;
using ClinicaMaisSaude.Domain.Interfaces;
using ClinicaMaisSaude.Domain.Services;
using Microsoft.Extensions.Options;

namespace ClinicaMaisSaude.Application.Services.Agendamentos
{
    /// <summary>
    /// Agendar, editar e remarcar. As regras ficam nas peças vizinhas (LimitesDoPaciente,
    /// RegrasDeHorarioAgendamento, NotificacoesDeAgendamento, RespostaDeAgendamento); aqui fica só a
    /// ordem das verificações e a gravação atômica (agendamento + histórico + avisos).
    ///
    /// Os três seguem o mesmo roteiro: abrir a transação, travar a agenda do dia de destino, conferir se o
    /// horário está livre e gravar. Conferir antes de travar deixaria dois pedidos simultâneos verem o
    /// mesmo horário livre (docs/adr/0015).
    /// </summary>
    public class AgendamentoService : IAgendamentoService
    {
        private readonly IAgendamentoRepository _repository;
        private readonly IPacienteRepository _pacientes;
        private readonly IProfissionalRepository _profissionais;
        private readonly IProbabilidadeFaltaService _probabilidade;
        private readonly IUnitOfWork _unitOfWork;
        private readonly RegrasDeHorarioAgendamento _horarios;
        private readonly NotificacoesDeAgendamento _avisos;
        private readonly RespostaDeAgendamento _resposta;
        private readonly ConfiguracaoAgendamento _limites;

        public AgendamentoService(
            IAgendamentoRepository repository,
            IPacienteRepository pacientes,
            IProfissionalRepository profissionais,
            IProbabilidadeFaltaService probabilidade,
            IUnitOfWork unitOfWork,
            RegrasDeHorarioAgendamento horarios,
            NotificacoesDeAgendamento avisos,
            RespostaDeAgendamento resposta,
            IOptions<ConfiguracaoAgendamento> limites)
        {
            _repository = repository;
            _pacientes = pacientes;
            _profissionais = profissionais;
            _probabilidade = probabilidade;
            _unitOfWork = unitOfWork;
            _horarios = horarios;
            _avisos = avisos;
            _resposta = resposta;
            _limites = limites.Value;
        }

        public async Task<AgendamentoResponse> AdicionarAsync(AgendamentoRequest request, Guid usuarioLogadoId)
        {
            var paciente = await _pacientes.ObterPorIdAsync(request.PacienteId);
            if (paciente == null || !paciente.EstaAtivo)
                throw new BusinessRuleException("Paciente inválido ou inativo.");

            var (agendamento, profissional) = await _unitOfWork.ExecuteInTransactionAsync(
                () => CriarAsync(request, paciente, usuarioLogadoId));

            return await _resposta.MontarAsync(agendamento, paciente, profissional);
        }

        // Roda dentro da transação aberta por AdicionarAsync.
        private async Task<(Agendamento Agendamento, Profissional? Profissional)> CriarAsync(
            AgendamentoRequest request, Paciente paciente, Guid usuarioLogadoId)
        {
            var tipoProfissional = (TipoProfissional)request.TipoProfissional;
            var tipoConsulta = (TipoConsulta)request.TipoConsulta;

            await _repository.TravarAgendaDoDiaAsync(request.DataHoraConsulta);

            if (paciente.UsuarioId == usuarioLogadoId)
                LimitesDoPaciente.VerificarNovoAgendamento(
                    await _repository.ObterTodosPorPacienteIdAsync(request.PacienteId),
                    request.DataHoraConsulta, request.EspecialidadeId, _limites);

            var compatibilidade = MaquinaEstadosAgendamento.ValidarCompatibilidade(tipoProfissional, tipoConsulta);
            if (!compatibilidade.EhValida)
                throw new BusinessRuleException(compatibilidade.MensagemErro!);

            if (request.DataHoraConsulta <= Relogio.Agora)
                throw new BusinessRuleException("Não é possível agendar em datas passadas.");
            RegrasDeHorarioAgendamento.ValidarExpediente(request.DataHoraConsulta, tipoConsulta);
            await _horarios.GarantirPacienteLivreAsync(request.PacienteId, request.DataHoraConsulta, tipoConsulta, null);

            if (tipoConsulta == TipoConsulta.Retorno &&
                !await _repository.ExisteAgendamentoDoPacienteComStatusAsync(request.PacienteId, StatusAgendamento.AguardandoRetorno))
                throw new BusinessRuleException("Retorno só pode ser agendado após uma consulta inicial pendente.");

            var (origem, profissionalId) = await EscolherProfissionalAsync(request, tipoProfissional, tipoConsulta);

            var agendamento = new Agendamento(
                request.PacienteId, profissionalId, request.DataHoraConsulta, tipoProfissional, tipoConsulta, request.AgendamentoOrigemId);
            agendamento.DefinirEspecialidade(request.EspecialidadeId);
            var (probabilidade, _) = await _probabilidade.CalcularProbabilidadeAsync(agendamento.PacienteId, agendamento.DataHoraConsulta);
            agendamento.AtualizarProbabilidadeFalta(probabilidade);

            // Criação atômica: agendamento + histórico + (origem do retorno) + avisos. Se um passo falhar,
            // nada fica gravado.
            await _repository.AdicionarAsync(agendamento);
            await _repository.AdicionarHistoricoAsync(new AgendamentoHistorico(
                agendamento.Id, TipoEventoHistorico.Criacao, usuarioLogadoId, statusNovo: agendamento.Status));

            if (origem != null)
            {
                origem.AlterarStatus(StatusAgendamento.RetornoAgendado);
                await _repository.AtualizarAsync(origem);
                await _repository.AdicionarHistoricoAsync(new AgendamentoHistorico(
                    origem.Id, TipoEventoHistorico.MudancaStatus, usuarioLogadoId,
                    statusAnterior: StatusAgendamento.AguardandoRetorno,
                    statusNovo: StatusAgendamento.RetornoAgendado,
                    observacao: "Agendamento de retorno vinculado."));
            }

            var profissional = await _profissionais.ObterPorIdAsync(agendamento.ProfissionalId);
            await _avisos.AvisarCriacaoAsync(agendamento, paciente, profissional, tipoConsulta == TipoConsulta.Retorno);
            return (agendamento, profissional);
        }

        // Retorno vinculado a uma consulta: fica com o mesmo profissional, que precisa estar de plantão e
        // livre. Os demais casos: a delegação escolhe quem está de plantão, livre e menos ocupado.
        private async Task<(Agendamento? Origem, Guid ProfissionalId)> EscolherProfissionalAsync(
            AgendamentoRequest request, TipoProfissional tipoProfissional, TipoConsulta tipoConsulta)
        {
            if (tipoConsulta != TipoConsulta.Retorno || !request.AgendamentoOrigemId.HasValue)
                return (null, await _horarios.DelegarAsync(tipoProfissional, tipoConsulta, request.DataHoraConsulta, null, request.EspecialidadeId));

            var origem = await _repository.ObterPorIdAsync(request.AgendamentoOrigemId.Value);
            // A origem precisa ser do mesmo paciente: sem isso, um paciente poderia vincular o retorno à
            // consulta de outra pessoa e "consumir" o retorno dela.
            if (origem == null || origem.PacienteId != request.PacienteId)
                throw new NotFoundException("Agendamento de origem inválido.");
            if (origem.Status != StatusAgendamento.AguardandoRetorno)
                throw new BusinessRuleException("A consulta de origem não está aguardando retorno.");

            await _horarios.GarantirProfissionalDePlantaoAsync(origem.ProfissionalId, request.DataHoraConsulta);
            await _horarios.GarantirProfissionalLivreAsync(origem.ProfissionalId, request.DataHoraConsulta, tipoConsulta, null,
                "O profissional responsável pela sua consulta de origem não tem disponibilidade neste horário.");
            return (origem, origem.ProfissionalId);
        }

        public async Task<AgendamentoResponse> AtualizarAsync(Guid id, AgendamentoRequest request, Guid usuarioLogadoId)
        {
            var agendamento = await BuscarAgendamentoAsync(id);
            var tipoProfissional = (TipoProfissional)request.TipoProfissional;
            var tipoConsulta = (TipoConsulta)request.TipoConsulta;

            if (request.DataHoraConsulta <= Relogio.Agora)
                throw new BusinessRuleException("Não é permitido reagendar para datas/horários passados.");

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                await _repository.TravarAgendaDoDiaAsync(request.DataHoraConsulta);

                await _horarios.GarantirPacienteLivreAsync(agendamento.PacienteId, request.DataHoraConsulta, tipoConsulta, agendamento.Id);
                RegrasDeHorarioAgendamento.ValidarExpediente(request.DataHoraConsulta, tipoConsulta);
                await _horarios.GarantirProfissionalDePlantaoAsync(agendamento.ProfissionalId, request.DataHoraConsulta);

                // O profissional continua o mesmo; a delegação só confirma que há alguém do tipo pedido de
                // plantão e livre no horário (senão lança a mensagem dela). Comportamento herdado, mantido.
                await _horarios.DelegarAsync(tipoProfissional, tipoConsulta, request.DataHoraConsulta, agendamento.Id, null);

                agendamento.AlterarDataHora(request.DataHoraConsulta);
                await _horarios.GarantirProfissionalLivreAsync(agendamento.ProfissionalId, request.DataHoraConsulta, tipoConsulta, agendamento.Id,
                    "O profissional original não possui agenda para esse reagendamento. Tente outro horário.");

                var (probabilidade, _) = await _probabilidade.CalcularProbabilidadeAsync(agendamento.PacienteId, agendamento.DataHoraConsulta);
                agendamento.AtualizarProbabilidadeFalta(probabilidade);
                await _repository.AtualizarAsync(agendamento);
            });

            return await _resposta.MontarAsync(agendamento);
        }

        public async Task<AgendamentoResponse> RemarcarAsync(Guid id, RemarcarAgendamentoRequest request, Guid usuarioLogadoId)
        {
            var agendamento = await BuscarAgendamentoAsync(id);

            if (agendamento.Status == StatusAgendamento.Cancelado || agendamento.Status == StatusAgendamento.Finalizado)
                throw new BusinessRuleException("Não é possível remarcar um agendamento cancelado ou finalizado.");
            if (request.NovaDataHora <= Relogio.Agora)
                throw new BusinessRuleException("Não é permitido remarcar para datas/horários passados.");
            RegrasDeHorarioAgendamento.ValidarExpediente(request.NovaDataHora, agendamento.TipoConsulta);
            await _horarios.GarantirProfissionalDePlantaoAsync(agendamento.ProfissionalId, request.NovaDataHora);

            var dono = await _pacientes.ObterPorIdAsync(agendamento.PacienteId);
            if (dono != null && dono.UsuarioId == usuarioLogadoId)
                LimitesDoPaciente.VerificarRemarcacao(
                    await _repository.ObterTodosPorPacienteIdAsync(agendamento.PacienteId), agendamento, request.NovaDataHora, _limites);

            // Atômico: remarcação + histórico (de/para) + avisos ao paciente e ao profissional.
            Paciente? paciente = null;
            Profissional? profissional = null;
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                await _repository.TravarAgendaDoDiaAsync(request.NovaDataHora);

                await _horarios.GarantirPacienteLivreAsync(agendamento.PacienteId, request.NovaDataHora, agendamento.TipoConsulta, agendamento.Id);
                await _horarios.GarantirProfissionalLivreAsync(agendamento.ProfissionalId, request.NovaDataHora, agendamento.TipoConsulta, agendamento.Id,
                    "O profissional responsável já possui um agendamento neste horário. Escolha outro horário.");

                var dataAntiga = agendamento.DataHoraConsulta;
                agendamento.AlterarDataHora(request.NovaDataHora);
                var (probabilidade, _) = await _probabilidade.CalcularProbabilidadeAsync(agendamento.PacienteId, agendamento.DataHoraConsulta);
                agendamento.AtualizarProbabilidadeFalta(probabilidade);

                await _repository.AtualizarAsync(agendamento);
                await _repository.AdicionarHistoricoAsync(new AgendamentoHistorico(
                    agendamento.Id, TipoEventoHistorico.Remarcacao, usuarioLogadoId,
                    dataAnterior: dataAntiga, dataNova: request.NovaDataHora, observacao: request.Observacao));

                paciente = await _pacientes.ObterPorIdAsync(agendamento.PacienteId);
                profissional = await _profissionais.ObterPorIdAsync(agendamento.ProfissionalId);
                await _avisos.AvisarRemarcacaoAsync(agendamento, paciente, profissional, request.NovaDataHora);
            });

            return await _resposta.MontarAsync(agendamento, paciente, profissional);
        }

        // Convenção do projeto: Buscar* garante que existe (senão 404); Obter* pode devolver nulo.
        private async Task<Agendamento> BuscarAgendamentoAsync(Guid id) =>
            await _repository.ObterPorIdAsync(id) ?? throw new NotFoundException("Agendamento não encontrado.");
    }
}
