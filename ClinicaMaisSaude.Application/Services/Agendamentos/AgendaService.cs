using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.DTOs;
using ClinicaMaisSaude.Application.DTOs.Agendamento;
using ClinicaMaisSaude.Application.DTOs.AgendamentoHistorico;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Domain.Common;
using ClinicaMaisSaude.Domain.Constants;
using ClinicaMaisSaude.Domain.Enums;
using ClinicaMaisSaude.Domain.Interfaces;
using ClinicaMaisSaude.Domain.Services;

namespace ClinicaMaisSaude.Application.Services.Agendamentos
{
    /// <summary>
    /// Leitura da agenda: listagem paginada, um agendamento, o histórico e os horários e dias livres
    /// (plantão 12x36, ausências, expediente e conflitos). Não grava nada.
    /// </summary>
    public class AgendaService : IAgendaService
    {
        private readonly IAgendamentoRepository _repository;
        private readonly IProfissionalRepository _profissionais;
        private readonly IUsuarioRepository _usuarios;
        private readonly IConflitoHorarioService _conflitos;
        private readonly RespostaDeAgendamento _resposta;

        public AgendaService(
            IAgendamentoRepository repository,
            IProfissionalRepository profissionais,
            IUsuarioRepository usuarios,
            IConflitoHorarioService conflitos,
            RespostaDeAgendamento resposta)
        {
            _repository = repository;
            _profissionais = profissionais;
            _usuarios = usuarios;
            _conflitos = conflitos;
            _resposta = resposta;
        }

        public async Task<AgendamentoResponse> BuscarPorIdAsync(Guid id)
        {
            var agendamento = await _repository.ObterPorIdAsync(id)
                ?? throw new NotFoundException("Agendamento não encontrado.");
            return await _resposta.MontarAsync(agendamento);
        }

        public async Task<PagedResult<AgendamentoResponse>> ObterTodosPaginadoAsync(int page, int pageSize, Guid? profissionalId = null, Guid? pacienteId = null, string? buscaPaciente = null, string? dataConsulta = null, string? status = null, bool riscoAltoApenas = false, string ordem = "asc")
        {
            var (items, totalCount) = await _repository.ObterTodosPaginadoAsync(page, pageSize, profissionalId, pacienteId, buscaPaciente, dataConsulta, status, riscoAltoApenas, ordem);
            var profissionais = await _profissionais.ObterTodosAsync();

            var respostas = new List<AgendamentoResponse>();
            foreach (var a in items)
                respostas.Add(await _resposta.MontarParaListaAsync(a, profissionais.FirstOrDefault(p => p.Id == a.ProfissionalId)));

            return new PagedResult<AgendamentoResponse>
            {
                Items = respostas,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<IEnumerable<AgendamentoHistoricoResponse>> ObterHistoricoAsync(Guid agendamentoId)
        {
            var historico = await _repository.ObterHistoricoPorAgendamentoAsync(agendamentoId);

            var respostas = new List<AgendamentoHistoricoResponse>();
            foreach (var h in historico)
            {
                respostas.Add(new AgendamentoHistoricoResponse
                {
                    Id = h.Id,
                    AgendamentoId = h.AgendamentoId,
                    TipoEvento = h.TipoEvento.ToString(),
                    StatusAnterior = h.StatusAnterior?.ToString(),
                    StatusNovo = h.StatusNovo?.ToString(),
                    DataAnterior = h.DataAnterior,
                    DataNova = h.DataNova,
                    Observacao = h.Observacao,
                    RealizadoPor = h.RealizadoPor,
                    NomeRealizadoPor = await _usuarios.ObterNomeUsuarioAsync(h.RealizadoPor),
                    DtCriado = h.Dt_Criado
                });
            }
            return respostas;
        }

        public Task<List<string>> ObterHorariosDisponiveisAsync(DateTime data, int tipoConsultaInt, int? especialidadeId = null, Guid? origemId = null, Guid? profissionalId = null)
            => CalcularHorariosAsync(data, tipoConsultaInt, especialidadeId, origemId, profissionalId, apenasPrimeiro: false);

        // Dias do mês (a partir de hoje) com pelo menos um horário livre: alimenta o calendário do app.
        // Usa a mesma regra dos horários, parando no primeiro horário livre de cada dia. A clínica abre
        // todos os dias; os dias sem ninguém de plantão (escala/ausência) ficam de fora sozinhos.
        public async Task<List<string>> ObterDiasDisponiveisAsync(int ano, int mes, int tipoConsultaInt, int? especialidadeId = null, Guid? origemId = null, Guid? profissionalId = null)
        {
            var dias = new List<string>();
            if (mes < 1 || mes > 12) return dias;

            var hoje = Relogio.Agora.Date; // fuso de Brasília, como no cálculo dos horários
            var primeiro = new DateTime(ano, mes, 1);
            var ultimo = primeiro.AddMonths(1).AddDays(-1);

            for (var dia = primeiro < hoje ? hoje : primeiro; dia <= ultimo; dia = dia.AddDays(1))
            {
                var horarios = await CalcularHorariosAsync(dia, tipoConsultaInt, especialidadeId, origemId, profissionalId, apenasPrimeiro: true);
                if (horarios.Count > 0)
                    dias.Add(dia.ToString("yyyy-MM-dd"));
            }
            return dias;
        }

        private async Task<List<string>> CalcularHorariosAsync(DateTime data, int tipoConsultaInt, int? especialidadeId, Guid? origemId, Guid? profissionalId, bool apenasPrimeiro)
        {
            if (!Enum.IsDefined(typeof(TipoConsulta), tipoConsultaInt))
                throw new ValidationException("Tipo de consulta inválido.");
            var tipoConsulta = (TipoConsulta)tipoConsultaInt;
            var duracao = TimeSpan.FromMinutes(TipoConsultaDuracao.ObterDuracao(tipoConsulta));
            var horarios = new List<string>();

            var tipoProfissional = tipoConsulta == TipoConsulta.ConsultaMedica || tipoConsulta == TipoConsulta.Retorno
                ? TipoProfissional.Medico
                : TipoProfissional.Enfermeira;
            var profissionais = await _profissionais.ObterTodosPorTipoAsync(tipoProfissional);

            if (origemId.HasValue && tipoConsulta == TipoConsulta.Retorno)
            {
                // Retorno: só o profissional da consulta de origem, e só se ela ainda aguarda retorno.
                var origem = await _repository.ObterPorIdAsync(origemId.Value);
                if (origem == null || origem.Status != StatusAgendamento.AguardandoRetorno)
                    return horarios;
                profissionais = profissionais.Where(p => p.Id == origem.ProfissionalId).ToList();
            }
            else if (especialidadeId.HasValue && tipoProfissional == TipoProfissional.Medico)
            {
                profissionais = profissionais
                    .Where(p => p.Especialidades.Any(e => (int)e.EspecialidadeId == especialidadeId.Value))
                    .ToList();
            }

            // Remarcação: o profissional do agendamento é mantido, então só os horários dele importam.
            if (profissionalId.HasValue)
                profissionais = profissionais.Where(p => p.Id == profissionalId.Value).ToList();

            // Escala 12x36: só quem está de plantão no dia e sem ausência registrada.
            var ausentes = await _profissionais.ObterIdsAusentesNoDiaAsync(data);
            profissionais = profissionais.Where(p => p.EscaladoNoDia(data) && !ausentes.Contains(p.Id)).ToList();
            if (!profissionais.Any())
                return horarios;

            for (var inicio = Expediente.Inicio; inicio.Add(duracao) <= Expediente.Fim; inicio = inicio.Add(duracao))
            {
                var dataHora = data.Date.Add(inicio);
                if (!Expediente.DentroDoExpediente(inicio, inicio.Add(duracao)) || dataHora <= Relogio.Agora)
                    continue;

                if (await AlgumLivreAsync(profissionais.Select(p => p.Id), dataHora, tipoConsulta))
                {
                    horarios.Add(inicio.ToString(@"hh\:mm"));
                    if (apenasPrimeiro) break;
                }
            }
            return horarios;
        }

        private async Task<bool> AlgumLivreAsync(IEnumerable<Guid> profissionais, DateTime dataHora, TipoConsulta tipoConsulta)
        {
            foreach (var id in profissionais)
                if (!await _conflitos.ExisteConflitoProfissionalAsync(id, dataHora, tipoConsulta, null))
                    return true;
            return false;
        }
    }
}
