using System;
using System.Linq;
using System.Threading.Tasks;
using ClinicaMaisSaude.Application.Configuracao;
using ClinicaMaisSaude.Application.DTOs.Agendamento;
using ClinicaMaisSaude.Application.DTOs.Auth;
using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Application.Services;
using ClinicaMaisSaude.Application.Services.Agendamentos;
using ClinicaMaisSaude.Domain.Common;
using ClinicaMaisSaude.Domain.Constants;
using ClinicaMaisSaude.Domain.Entities;
using ClinicaMaisSaude.Domain.Enums;
using ClinicaMaisSaude.Domain.Interfaces;
using ClinicaMaisSaude.Infrastructure.Data;
using ClinicaMaisSaude.Infrastructure.Repositories;
using ClinicaMaisSaude.Infrastructure.Services;
using ClinicaMaisSaude.Infrastructure.Tests.SqlServer;
using Microsoft.Extensions.Options;

namespace ClinicaMaisSaude.Infrastructure.Tests.Agendamentos
{
    /// <summary>
    /// Clínica de teste num SQL Server real, com as peças de verdade (repositórios, unidade de trabalho,
    /// delegação, conflitos), para fotografar o comportamento do agendamento.
    ///
    /// Datas estáveis: o médico e a enfermeira têm o primeiro plantão em <see cref="DiaDePlantao"/>
    /// (daqui a 2 dias). Pela escala 12x36, D, D+2, D+4... são plantão e D+1 é folga, qualquer que seja
    /// o dia em que o teste rode.
    ///
    /// Cada operação usa um DbContext novo, como a API faz a cada requisição.
    /// </summary>
    public sealed class CenarioAgenda : IDisposable
    {
        public BancoSqlServerTeste Banco { get; } = new();

        public DateTime DiaDePlantao { get; } = Relogio.Hoje.AddDays(2);
        public DateTime DiaDeFolga => DiaDePlantao.AddDays(1);

        public Guid PacienteId { get; private set; }
        public Guid PacienteUsuarioId { get; private set; }
        public Guid MedicoId { get; private set; }
        public Guid MedicoUsuarioId { get; private set; }
        public Guid EnfermeiraId { get; private set; }
        public Guid EnfermeiraUsuarioId { get; private set; }

        private CenarioAgenda() { }

        public static async Task<CenarioAgenda> CriarAsync()
        {
            var cenario = new CenarioAgenda();
            await cenario.Cadastrar("Maria Paciente", "maria.paciente@gmail.com", 1, PerfisUsuario.Paciente);
            await cenario.Cadastrar("João Médico", "joao.medico@clinicamaissaude.com.br", 2, PerfisUsuario.Medico);
            await cenario.Cadastrar("Ana Enfermeira", "ana.enfermeira@clinicamaissaude.com.br", 3, PerfisUsuario.Enfermeira);

            using var db = cenario.Banco.NovoContexto();
            var paciente = db.Pacientes.Single();
            cenario.PacienteId = paciente.Id;
            cenario.PacienteUsuarioId = paciente.UsuarioId!.Value;

            var medico = db.Profissionais.Single(p => p.Usuario.Role == RoleUsuario.Medico);
            cenario.MedicoId = medico.Id;
            cenario.MedicoUsuarioId = medico.UsuarioId;

            var enfermeira = db.Profissionais.Single(p => p.Usuario.Role == RoleUsuario.Enfermeira);
            cenario.EnfermeiraId = enfermeira.Id;
            cenario.EnfermeiraUsuarioId = enfermeira.UsuarioId;

            db.ProfissionalEspecialidades.Add(new ProfissionalEspecialidade(cenario.MedicoId, EspecialidadeMedica.Cardiologia));
            await db.SaveChangesAsync();
            return cenario;
        }

        private async Task Cadastrar(string nome, string email, int semente, string tipo)
        {
            using var db = Banco.NovoContexto();
            var resultado = await new CadastroService(db).CadastrarAsync(new CadastroRequest
            {
                Nome = nome,
                Email = email,
                Cpf = CpfValido(semente),
                Senha = "Senha#123",
                TipoUsuario = tipo,
                Crm = tipo == PerfisUsuario.Medico ? "123456" : null,
                UfCrm = tipo == PerfisUsuario.Medico ? "SP" : null,
                InicioPlantoes = tipo == PerfisUsuario.Paciente ? null : DiaDePlantao,
            });
            if (!resultado.Sucesso)
                throw new InvalidOperationException($"Cadastro de teste falhou: {resultado.Mensagem}");
        }

        /// <summary>Cadastra mais um paciente e devolve o id dele (para disputar horário com o primeiro).</summary>
        public async Task<Guid> OutroPacienteAsync()
        {
            await Cadastrar("Carlos Paciente", "carlos.paciente@gmail.com", 4, PerfisUsuario.Paciente);
            using var db = Banco.NovoContexto();
            return db.Pacientes.Single(p => p.Id != PacienteId).Id;
        }

        // Os três serviços montados como no Program.cs, cada chamada com um DbContext novo.
        public IAgendamentoService Agendamentos() => Montar().Agendamentos;
        public ICicloAgendamentoService Ciclo() => Montar().Ciclo;
        public IAgendaService Agenda() => Montar().Agenda;

        private (IAgendamentoService Agendamentos, ICicloAgendamentoService Ciclo, IAgendaService Agenda) Montar()
        {
            var db = Banco.NovoContexto();
            var agendamentos = new AgendamentoRepository(db);
            var pacientes = new PacienteRepository(db);
            var profissionais = new ProfissionalRepository(db);
            var conflitos = new ConflitoHorarioService(agendamentos);
            var probabilidade = new ProbabilidadeFaltaService(agendamentos, pacientes);
            var unidade = new UnitOfWork(db);
            var horarios = new RegrasDeHorarioAgendamento(profissionais, conflitos,
                new DelegacaoProfissionalService(profissionais, agendamentos, conflitos));
            var avisos = new NotificacoesDeAgendamento(new NotificacaoRepository(db, new NotificadorSemTempoReal()));
            var resposta = new RespostaDeAgendamento(pacientes, profissionais, probabilidade);

            return (
                new AgendamentoService(agendamentos, pacientes, profissionais, probabilidade, unidade, horarios, avisos, resposta,
                    Options.Create(new ConfiguracaoAgendamento())),
                new CicloAgendamentoService(agendamentos, pacientes, profissionais, unidade, avisos, resposta),
                new AgendaService(agendamentos, profissionais, new UsuarioRepository(db), conflitos, resposta));
        }

        /// <summary>DbContext novo para conferir o que ficou gravado.</summary>
        public ClinicaDbContext Ler() => Banco.NovoContexto();

        public DateTime Em(DateTime dia, int hora, int minuto = 0) => dia.Date.AddHours(hora).AddMinutes(minuto);

        public AgendamentoRequest ConsultaMedica(DateTime quando, int? especialidade = null) => new()
        {
            PacienteId = PacienteId,
            DataHoraConsulta = quando,
            TipoProfissional = (int)TipoProfissional.Medico,
            TipoConsulta = (int)TipoConsulta.ConsultaMedica,
            EspecialidadeId = especialidade,
        };

        public AgendamentoRequest Exame(DateTime quando) => new()
        {
            PacienteId = PacienteId,
            DataHoraConsulta = quando,
            TipoProfissional = (int)TipoProfissional.Enfermeira,
            TipoConsulta = (int)TipoConsulta.Exame,
        };

        // CPF válido determinístico (dígitos verificadores calculados), um por semente.
        private static string CpfValido(int semente)
        {
            var baseCpf = (100000000 + semente * 7919).ToString().Substring(0, 9).Select(c => c - '0').ToList();
            for (var tamanho = 9; tamanho <= 10; tamanho++)
            {
                var soma = 0;
                for (var i = 0; i < tamanho; i++) soma += baseCpf[i] * (tamanho + 1 - i);
                var resto = soma % 11;
                baseCpf.Add(resto < 2 ? 0 : 11 - resto);
            }
            return string.Concat(baseCpf);
        }

        private sealed class NotificadorSemTempoReal : INotificadorTempoReal
        {
            public Task NotificarAsync(Notificacao notificacao) => Task.CompletedTask;
        }

        public void Dispose() => Banco.Dispose();
    }
}
