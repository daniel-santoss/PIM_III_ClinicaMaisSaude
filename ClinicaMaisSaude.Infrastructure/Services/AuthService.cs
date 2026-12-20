using BCrypt.Net;
using ClinicaMaisSaude.Application.DTOs.Auth;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Domain.Entities;
using ClinicaMaisSaude.Domain.Enums;
using ClinicaMaisSaude.Domain.Constants;
using ClinicaMaisSaude.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using ClinicaMaisSaude.Domain.Common;

namespace ClinicaMaisSaude.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly ClinicaDbContext _context;
        private readonly IConfiguration _configuration;

        // Hash BCrypt "fantasma" (calculado uma vez) para verificação de tempo constante
        // quando o usuário não existe — evita que o tempo de resposta revele a existência da conta.
        private static readonly string HashFantasma = BCrypt.Net.BCrypt.HashPassword("timing-attack-mitigation");

        public AuthService(ClinicaDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public async Task<LoginResponse> AutenticarAsync(LoginRequest request)
        {
            var cleanIdentificador = request.Identificador.Replace(".", "").Replace("-", "").Trim();
            var emailNormalizado = request.Identificador.Trim().ToLowerInvariant();

            // Identidade (Thread B): a busca por e-mail/CPF passa a ser pela Pessoa (fonte única).
            var usuario = await _context.Usuarios
                .Include(u => u.Foto)
                .Include(u => u.Pessoa)
                .FirstOrDefaultAsync(u => u.Pessoa!.Email == emailNormalizado || u.Pessoa!.Cpf == cleanIdentificador);

            if (usuario == null)
            {
                // Verificação "fantasma" com custo equivalente ao BCrypt real: iguala o tempo
                // de resposta ao caso "senha errada", para o tempo não revelar se a conta existe.
                BCrypt.Net.BCrypt.Verify(request.Senha, HashFantasma);
                throw new UnauthorizedException("Credenciais inválidas.");
            }

            if (usuario.IsBloqueado())
            {
                var minutosRestantes = (int)Math.Ceiling((usuario.BloqueadoAte!.Value - Relogio.Agora).TotalMinutes);
                
                // Se o bloqueio for de 100 anos (bloqueio permanente)
                if (minutosRestantes > 50000000) 
                {
                    throw new UnauthorizedException("PERMANENT_BAN:Sua conta foi banida permanentemente devido a violações graves das políticas de segurança.");
                }

                throw new UnauthorizedException($"Conta bloqueada. Tente novamente em {minutosRestantes} minuto(s).");
            }

            if (!BCrypt.Net.BCrypt.Verify(request.Senha, usuario.SenhaHash.Trim()))
            {
                usuario.RegistrarFalhaLogin();
                await _context.SaveChangesAsync();

                if (usuario.IsBloqueado())
                {
                    throw new UnauthorizedException("Conta bloqueada por excesso de tentativas. Tente novamente em 15 minutos.");
                }

                // Mensagem genérica e idêntica ao caso "usuário inexistente": não revela se a
                // conta existe nem quantas tentativas restam (anti-enumeração). O contador e o
                // bloqueio por 5 falhas continuam sendo aplicados internamente (acima).
                throw new UnauthorizedException("Credenciais inválidas.");
            }

            usuario.RegistrarSucessoLogin();

            usuario.AtualizarUltimoAcesso();
            await _context.SaveChangesAsync();

            var perfilProfissional = await _context.Profissionais.FirstOrDefaultAsync(p => p.UsuarioId == usuario.Id);
            var perfilPaciente = await _context.Pacientes.FirstOrDefaultAsync(p => p.UsuarioId == usuario.Id);

            // Conta de paciente não-ativa bloqueia o acesso mesmo com credenciais válidas.
            // Verificado após a senha para não vazar a existência da conta no tempo de resposta.
            // Banido = permanente (abuso de IA), com aviso próprio. Desativado/Excluido responde
            // como credencial inválida: conta encerrada é, para quem tenta entrar, conta que não existe.
            if (perfilPaciente != null && perfilPaciente.Situacao != Situacao.Ativo)
            {
                if (perfilPaciente.Situacao == Situacao.Banido)
                    throw new UnauthorizedException("PERMANENT_BAN:Sua conta foi banida permanentemente devido a violações graves das políticas de segurança.");
                throw new UnauthorizedException("Credenciais inválidas.");
            }
            if (perfilProfissional != null && !perfilProfissional.EstaAtivo)
                throw new UnauthorizedException("Credenciais inválidas.");

            return await EmitirSessaoAsync(usuario, perfilPaciente, perfilProfissional);
        }

        // Emite a sessão (JWT curto + refresh token de uso único). Único ponto que gera
        // tokens: login e refresh passam por aqui, então as durações vêm de um só lugar
        // (JwtConfig:AccessTokenMinutos / JwtConfig:RefreshTokenDias).
        private async Task<LoginResponse> EmitirSessaoAsync(Usuario usuario, Paciente? perfilPaciente, Profissional? perfilProfissional)
        {
            var secretKey = _configuration[ConfigKeys.JwtSecret] ?? throw new InvalidOperationException($"{ConfigKeys.JwtSecret} não configurado.");
            var key = Encoding.UTF8.GetBytes(secretKey);
            var issuer = _configuration[ConfigKeys.JwtIssuer] ?? ConfigKeys.JwtIssuerPadrao;
            var audience = _configuration[ConfigKeys.JwtAudience] ?? ConfigKeys.JwtAudiencePadrao;
            var minutosAcesso = _configuration.GetValue(ConfigKeys.JwtAccessTokenMinutos, ConfigKeys.JwtAccessTokenMinutosPadrao);
            var diasRefresh = _configuration.GetValue(ConfigKeys.JwtRefreshTokenDias, ConfigKeys.JwtRefreshTokenDiasPadrao);

            // Papel unificado (Fase A3): a string do papel vem direto do Role — formato de
            // fio idêntico ({Admin, Medico, Enfermeira, Paciente}), então os fronts não mudam.
            string tipoUsuarioStr = usuario.Role.ToString();
            Guid? pacienteId = perfilPaciente?.Id;

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new Claim(ClaimTypes.Role, tipoUsuarioStr),
                new Claim(ClinicaClaims.TipoUsuario, tipoUsuarioStr),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            if (pacienteId.HasValue) claims.Add(new Claim(ClinicaClaims.PacienteId, pacienteId.Value.ToString()));
            if (perfilProfissional != null) claims.Add(new Claim(ClinicaClaims.ProfissionalId, perfilProfissional.Id.ToString()));

            var agora = Relogio.Agora;
            var tokenHandler = new JwtSecurityTokenHandler();
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                // O JWT é a exceção ao relógio da clínica: o padrão exige o vencimento em UTC.
                Expires = DateTime.UtcNow.AddMinutes(minutosAcesso),
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            var jwtToken = tokenHandler.WriteToken(token);

            // O cliente recebe o token em claro; o banco guarda só o SHA-256. Quem ler o banco (ou um
            // backup) não consegue reaproveitar a sessão de ninguém.
            var refreshTokenEmClaro = CodigoVerificacaoCripto.GerarTokenSecreto();
            var refreshToken = new RefreshToken
            {
                Token = CodigoVerificacaoCripto.HashTokenHex(refreshTokenEmClaro),
                JwtId = token.Id,
                Usado = false,
                Revogado = false,
                UsuarioId = usuario.Id,
                DtCriado = agora,
                DtExpiracao = agora.AddDays(diasRefresh)
            };

            await LimparRefreshTokensAsync(usuario.Id);
            await _context.RefreshTokens.AddAsync(refreshToken);
            await _context.SaveChangesAsync();

            return new LoginResponse
            {
                Token = jwtToken,
                Nome = usuario.Pessoa?.Nome ?? string.Empty,
                RefreshToken = refreshTokenEmClaro,
                UsuarioId = usuario.Id,
                TipoUsuario = tipoUsuarioStr,
                PacienteId = pacienteId,
                ProfissionalId = perfilProfissional?.Id,
                IsAdmin = tipoUsuarioStr == PerfisUsuario.Admin,
                FotoBase64 = usuario.FotoBase64
            };
        }

        // Housekeeping dos refresh tokens do usuário: remove os expirados e os já usados
        // há mais de 1 dia. Evita o crescimento indefinido da tabela; mantém os usados
        // recentes para permitir detecção de reuso (um token roubado reapresentado).
        private async Task LimparRefreshTokensAsync(Guid usuarioId)
        {
            var agora = Relogio.Agora;
            var limiteUsados = agora.AddDays(-1);
            await _context.RefreshTokens
                .Where(t => t.UsuarioId == usuarioId &&
                            (t.DtExpiracao < agora || (t.Usado && t.DtCriado < limiteUsados)))
                .ExecuteDeleteAsync();
        }

        public async Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                throw new UnauthorizedException("Refresh token não existe.");
            var hashInformado = CodigoVerificacaoCripto.HashTokenHex(request.RefreshToken);
            var storedToken = await _context.RefreshTokens.FirstOrDefaultAsync(x => x.Token == hashInformado);

            if (storedToken == null) throw new UnauthorizedException("Refresh token não existe.");
            if (storedToken.Usado) throw new UnauthorizedException("Refresh token já foi utilizado.");
            if (storedToken.Revogado) throw new UnauthorizedException("Refresh token foi revogado.");
            if (storedToken.DtExpiracao < Relogio.Agora) throw new UnauthorizedException("Refresh token expirado.");

            storedToken.Usado = true;
            _context.RefreshTokens.Update(storedToken);
            await _context.SaveChangesAsync();

            var usuario = await _context.Usuarios.AsNoTracking().Include(u => u.Foto).Include(u => u.Pessoa).FirstOrDefaultAsync(u => u.Id == storedToken.UsuarioId);
            if (usuario == null) throw new UnauthorizedException("Usuário não encontrado.");

            var perfilProfissional = await _context.Profissionais.AsNoTracking().FirstOrDefaultAsync(p => p.UsuarioId == usuario.Id);
            var perfilPaciente = await _context.Pacientes.AsNoTracking().FirstOrDefaultAsync(p => p.UsuarioId == usuario.Id);

            // A sessão só se renova enquanto a conta do paciente estiver ativa (mesma regra do
            // login). Assim um banimento ou desativação tira o acesso em até um JWT (15 min).
            if ((perfilPaciente != null && perfilPaciente.Situacao != Situacao.Ativo) ||
                (perfilProfissional != null && !perfilProfissional.EstaAtivo))
                throw new UnauthorizedException("Esta conta foi encerrada.");

            return await EmitirSessaoAsync(usuario, perfilPaciente, perfilProfissional);
        }
    }
}
