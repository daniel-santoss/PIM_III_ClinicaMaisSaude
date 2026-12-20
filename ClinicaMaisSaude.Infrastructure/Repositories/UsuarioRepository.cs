using ClinicaMaisSaude.Domain.Entities;
using ClinicaMaisSaude.Domain.Enums;
using ClinicaMaisSaude.Domain.Interfaces;
using ClinicaMaisSaude.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ClinicaMaisSaude.Infrastructure.Repositories
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly ClinicaDbContext _context;

        public UsuarioRepository(ClinicaDbContext context)
        {
            _context = context;
        }

        public async Task<Usuario?> ObterPorIdAsync(Guid id)
        {
            return await _context.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<string> ObterNomeUsuarioAsync(Guid id)
        {
            // Nome vive na Pessoa (identidade — Thread B), independentemente do perfil.
            var usuario = await _context.Usuarios.AsNoTracking().Include(u => u.Pessoa).FirstOrDefaultAsync(u => u.Id == id);
            return usuario?.Pessoa?.Nome ?? "Sistema";
        }

        public async Task<bool> ContaLiberadaAsync(Guid usuarioId, CancellationToken cancellationToken = default)
        {
            var usuario = await _context.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == usuarioId, cancellationToken);
            if (usuario != null && usuario.IsBloqueado())
                return false;

            // O perfil de paciente decide, quando existe; senão, o de profissional.
            var situacaoPaciente = await _context.Pacientes.AsNoTracking()
                .Where(p => p.UsuarioId == usuarioId)
                .Select(p => (Situacao?)p.Situacao)
                .FirstOrDefaultAsync(cancellationToken);
            if (situacaoPaciente != null)
                return situacaoPaciente == Situacao.Ativo;

            var profissionalInativo = await _context.Profissionais.AsNoTracking()
                .AnyAsync(p => p.UsuarioId == usuarioId && p.Situacao != Situacao.Ativo, cancellationToken);
            return !profissionalInativo;
        }
    }
}
