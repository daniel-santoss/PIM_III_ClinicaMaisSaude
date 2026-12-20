using ClinicaMaisSaude.Application.DTOs.Auth;
using ClinicaMaisSaude.Application.DTOs.Perfil;
using ClinicaMaisSaude.Application.Exceptions;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ClinicaMaisSaude.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PerfilController : ClinicaControllerBase
    {
        private readonly IPerfilService _perfilService;

        public PerfilController(IPerfilService perfilService)
        {
            _perfilService = perfilService;
        }

        [HttpGet]
        public async Task<ActionResult<PerfilResponse>> ObterPerfil()
        {
            var usuarioId = ObterUsuarioId();
            if (usuarioId == null) throw new UnauthorizedException("Sessão inválida. Entre novamente.");

            var tipoUsuario = TipoUsuario;
            var resultado = await _perfilService.ObterPerfilAsync(usuarioId.Value, tipoUsuario ?? "");
            if (resultado == null) throw new NotFoundException("Perfil não encontrado.");
            return Ok(resultado);
        }

        [HttpPatch]
        public async Task<ActionResult<MensagemResponse>> AtualizarPerfil([FromBody] PerfilUpdateRequest request)
        {
            var usuarioId = ObterUsuarioId();
            if (usuarioId == null) throw new UnauthorizedException("Sessão inválida. Entre novamente.");

            var tipoUsuario = TipoUsuario;
            var erro = await _perfilService.AtualizarPerfilAsync(usuarioId.Value, tipoUsuario ?? "", request.Nome, request.Email, request.Telefone);
            if (erro != null) throw new BusinessRuleException(erro);
            return Ok(new MensagemResponse { Mensagem = "Perfil atualizado com sucesso." });
        }

        [HttpPatch("senha")]
        public async Task<ActionResult<MensagemResponse>> AlterarSenha([FromBody] AlterarSenhaRequest request)
        {
            var usuarioId = ObterUsuarioId();
            if (usuarioId == null) throw new UnauthorizedException("Sessão inválida. Entre novamente.");

            var erro = await _perfilService.AlterarSenhaAsync(usuarioId.Value, request.SenhaAtual, request.NovaSenha);
            if (erro != null) throw new BusinessRuleException(erro);
            return Ok(new MensagemResponse { Mensagem = "Senha alterada com sucesso." });
        }

        [HttpPost("foto")]
        [RequestSizeLimit(3_000_000)]
        public async Task<ActionResult<FotoAtualizadaResponse>> AtualizarFoto(IFormFile? foto)
        {
            var usuarioId = ObterUsuarioId();
            if (usuarioId == null) throw new UnauthorizedException("Sessão inválida. Entre novamente.");

            if (foto == null || foto.Length == 0)
                throw new ValidationException("Nenhuma imagem enviada.");

            if (foto.Length > 2_000_000)
                throw new ValidationException("A imagem deve ter no máximo 2 MB.");

            var tiposPermitidos = new[] { "image/jpeg", "image/png", "image/webp" };
            if (!tiposPermitidos.Contains(foto.ContentType.ToLower()))
                throw new ValidationException("Formato inválido. Use JPEG, PNG ou WEBP.");

            using var ms = new MemoryStream();
            await foto.CopyToAsync(ms);
            var base64 = $"data:{foto.ContentType};base64,{Convert.ToBase64String(ms.ToArray())}";

            var erro = await _perfilService.AtualizarFotoAsync(usuarioId.Value, base64);
            if (erro != null) throw new BusinessRuleException(erro);

            return Ok(new FotoAtualizadaResponse { Mensagem = "Foto atualizada com sucesso.", FotoBase64 = base64 });
        }

        [HttpDelete("foto")]
        public async Task<ActionResult<MensagemResponse>> RemoverFoto()
        {
            var usuarioId = ObterUsuarioId();
            if (usuarioId == null) throw new UnauthorizedException("Sessão inválida. Entre novamente.");

            var erro = await _perfilService.RemoverFotoAsync(usuarioId.Value);
            if (erro != null) throw new BusinessRuleException(erro);

            return Ok(new MensagemResponse { Mensagem = "Foto removida com sucesso." });
        }

        [HttpDelete]
        public async Task<ActionResult<MensagemResponse>> ExcluirConta([FromBody] ExcluirContaRequest request)
        {
            var usuarioId = ObterUsuarioId();
            if (usuarioId == null) throw new UnauthorizedException("Sessão inválida. Entre novamente.");

            var tipoUsuario = TipoUsuario;
            var erro = await _perfilService.ExcluirContaAsync(usuarioId.Value, tipoUsuario ?? "", request.Senha);
            if (erro != null) throw new BusinessRuleException(erro);

            return Ok(new MensagemResponse { Mensagem = "Conta excluída com sucesso." });
        }

        private Guid? ObterUsuarioId()
        {
            var claim = User.FindFirstValue(ClinicaClaims.UsuarioId) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(claim, out var id) ? id : null;
        }
    }
}