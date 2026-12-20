using ClinicaMaisSaude.Application.DTOs.Profissional;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Domain.Common;
using ClinicaMaisSaude.Domain.Enums;
using ClinicaMaisSaude.Domain.Services;
using ClinicaMaisSaude.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ClinicaMaisSaude.Infrastructure.Services
{
    public class ProfissionalService : IProfissionalService
    {
        private readonly ClinicaDbContext _context;
        private readonly IAvisoContaService _avisoConta;

        public ProfissionalService(ClinicaDbContext context, IAvisoContaService avisoConta)
        {
            _context = context;
            _avisoConta = avisoConta;
        }

        public async Task<ProfissionalResponse?> ObterPorIdAsync(Guid id)
        {
            var prof = await _context.Profissionais
                .AsNoTracking()
                .Include(p => p.Usuario)
                .Include(p => p.Pessoa)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (prof == null) return null;

            return new ProfissionalResponse
            {
                Id = prof.Id,
                // Identidade a partir da Pessoa (fonte única — Thread B).
                Nome = prof.Pessoa?.Nome,
                Crm = prof.Crm,
                UfCrm = prof.UfCrm,
                // Categoria do profissional a partir do papel unificado (Role é a fonte única — Fase A3b).
                TipoProfissional = prof.Usuario?.Role.ToString(),
                Email = prof.Pessoa?.Email,
                Escala = (int)prof.Escala,
                InicioPlantoes = prof.InicioPlantoes
            };
        }

        // Exclusão pela tela de usuários. É lógica (desativa): as consultas passadas continuam apontando
        // para o profissional. Não pode excluir a si mesmo nem deixar consultas futuras sem atendimento.
        public async Task DesativarAsync(Guid id, Guid usuarioLogadoId)
        {
            var prof = await _context.Profissionais.FirstOrDefaultAsync(p => p.Id == id && p.Situacao == Situacao.Ativo)
                ?? throw new NotFoundException("Profissional não encontrado.");
            if (prof.UsuarioId == usuarioLogadoId)
                throw new BusinessRuleException("Você não pode excluir a própria conta.");

            var hoje = Relogio.Agora.Date;
            var futuras = await _context.Agendamentos.CountAsync(a =>
                a.ProfissionalId == prof.Id && a.Status == StatusAgendamento.Agendado && a.DataHoraConsulta >= hoje);
            if (futuras > 0)
                throw new BusinessRuleException($"Não é possível excluir: {futuras} consulta(s) agendada(s) com este profissional. Remarque-as antes.");

            prof.Desativar();
            // Encerra as sessões abertas: sem refresh token, o acesso cai em até um JWT (15 min).
            _context.RefreshTokens.RemoveRange(_context.RefreshTokens.Where(r => r.UsuarioId == prof.UsuarioId));
            await _context.SaveChangesAsync();
        }

        // Edição cadastral do profissional (tela de usuários). A identidade vive na
        // Pessoa (fonte única), então atualizamos lá — espelha PacienteService.AtualizarAsync.
        // O CPF é inalterável.
        public async Task<ProfissionalAtualizadoResponse> AtualizarAsync(Guid id, ProfissionalUpdateRequest request)
        {
            var prof = await _context.Profissionais
                .Include(p => p.Pessoa)
                .Include(p => p.Usuario) // a resposta traz o tipoProfissional, que vem do papel da conta
                .FirstOrDefaultAsync(p => p.Id == id)
                ?? throw new NotFoundException("Profissional não encontrado.");
            var emailAntigo = prof.Pessoa?.Email;

            if (prof.Pessoa != null)
            {
                if (!string.IsNullOrWhiteSpace(request.Nome))
                    prof.Pessoa.AtualizarNome(request.Nome);
                if (!string.IsNullOrWhiteSpace(request.Email))
                {
                    var email = request.Email.Trim().ToLowerInvariant();
                    // Só barra quando o e-mail muda: contas antigas fora do domínio continuam editáveis.
                    if (email != prof.Pessoa.Email && !EmailInstitucional.EhInstitucional(email))
                        throw new BusinessRuleException(EmailInstitucional.Exigencia);
                    prof.Pessoa.AtualizarEmail(email);
                }
                if (!string.IsNullOrWhiteSpace(request.Telefone))
                    prof.Pessoa.AtualizarTelefone(request.Telefone.Replace("(", "").Replace(")", "").Replace("-", "").Replace(" ", ""));
            }

            if (request.InicioPlantoes.HasValue && request.InicioPlantoes.Value.Date != prof.InicioPlantoes)
            {
                var novoInicio = request.InicioPlantoes.Value.Date;
                var novaEscala = Expediente.EscalaDoDia(novoInicio);

                // Mudar o primeiro plantão redefine todos os dias de plantão: as consultas já agendadas
                // que cairiam antes do novo início ou num dia da outra escala precisam ser remarcadas
                // antes (senão o paciente fica sem profissional). As ausências ficam guardadas: só
                // valem nos dias de plantão, então as que caírem fora simplesmente deixam de ter efeito.
                var hoje = Relogio.Agora.Date;
                var datasFuturas = await _context.Agendamentos.AsNoTracking()
                    .Where(a => a.ProfissionalId == prof.Id && a.Status == StatusAgendamento.Agendado && a.DataHoraConsulta >= hoje)
                    .Select(a => a.DataHoraConsulta)
                    .ToListAsync();
                var foraDosNovosPlantoes = datasFuturas.Count(d => d.Date < novoInicio || Expediente.EscalaDoDia(d) != novaEscala);
                if (foraDosNovosPlantoes > 0)
                    throw new BusinessRuleException($"Não é possível mudar o primeiro plantão: {foraDosNovosPlantoes} consulta(s) agendada(s) ficaria(m) fora dos novos plantões. Remarque-as antes.");

                prof.DefinirInicioPlantoes(novoInicio);
            }

            await _context.SaveChangesAsync();

            if (prof.Pessoa != null && emailAntigo != null && prof.Pessoa.Email != emailAntigo)
                await _avisoConta.AvisarTrocaDeEmailAsync(prof.Pessoa.Nome, emailAntigo, prof.Pessoa.Email);

            return new ProfissionalAtualizadoResponse
            {
                Id = prof.Id,
                Nome = prof.Pessoa?.Nome,
                Cpf = prof.Pessoa?.Cpf,
                Telefone = prof.Pessoa?.Telefone,
                Email = prof.Pessoa?.Email,
                TipoProfissional = prof.Usuario?.Role.ToString(),
                Escala = (int)prof.Escala,
                InicioPlantoes = prof.InicioPlantoes
            };
        }
    }
}
