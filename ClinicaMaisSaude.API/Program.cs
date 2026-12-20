using ClinicaMaisSaude.Application.Interfaces;
using ClinicaMaisSaude.Application.Services;
using ClinicaMaisSaude.Infrastructure.Services;
using ClinicaMaisSaude.Infrastructure.Gateways;
using ClinicaMaisSaude.Application.Validators;
using ClinicaMaisSaude.Domain.Common;
using ClinicaMaisSaude.Domain.Constants;
using ClinicaMaisSaude.Domain.Interfaces;
using ClinicaMaisSaude.Infrastructure.Data;
using ClinicaMaisSaude.API.Services;
using ClinicaMaisSaude.API.Hubs;
using ClinicaMaisSaude.API.Converters;
using ClinicaMaisSaude.API.Middleware;
using ClinicaMaisSaude.Infrastructure.Repositories;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using System.Threading.RateLimiting;

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// Ensina a API a ler a pasta Controllers
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Datas no horário de Brasília, com o deslocamento do fuso (ex.: -03:00) na saída
        options.JsonSerializerOptions.Converters.Add(new BrasiliaDateTimeJsonConverter());
    });
builder.Services.AddHttpClient();

// Cache distribuído para rate-limit/anti-abuso da IA.
// - Com Redis configurado (ConnectionStrings:Redis), os contadores ficam num store
//   compartilhado → limites corretos mesmo com múltiplas instâncias (escala horizontal).
// - Sem Redis (dev/banca/instância única), cai no cache em memória, que implementa a
//   MESMA interface IDistributedCache → o código do serviço não muda entre ambientes.
var redisConnection = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrWhiteSpace(redisConnection))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnection;
        options.InstanceName = "ClinicaMaisSaude:";
    });
}
else
{
    builder.Services.AddDistributedMemoryCache();
}

builder.Services.AddFluentValidationAutoValidation();
// Origens do front-end via configuração (Cors:AllowedOrigins). Fallback para o dev local.
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
if (corsOrigins == null || corsOrigins.Length == 0)
    corsOrigins = new[] { "http://localhost:5173" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirFrontEnd", policy =>
    {
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              // Necessário para o handshake do SignalR (WebSocket autenticado) cross-origin.
              // Permitido porque usamos origens explícitas (WithOrigins), não AllowAnyOrigin.
              .AllowCredentials();
    });
});
builder.Services.AddValidatorsFromAssemblyContaining<PacienteRequestValidator>();
builder.Services.AddEndpointsApiExplorer();
// Botão "Authorize" no Swagger (só em Development): cole o token do login e as rotas
// protegidas passam a ser chamadas com "Authorization: Bearer <token>".
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Cole o token devolvido por POST /api/Auth/login (sem o prefixo \"Bearer\")."
    });
    c.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", documento)] = []
    });
});

// Tratamento global de exceções → respostas ProblemDetails com status HTTP correto.
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddHsts(options => options.MaxAge = TimeSpan.FromDays(365));

// Não anuncia o servidor ("Server: Kestrel") nas respostas.
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// Rate limiting nativo do ASP.NET Core. Política "login" limita tentativas por IP
// (proteção contra brute force distribuído, além do bloqueio por conta já existente).
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "sem-ip",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                // 20 tentativas/min por IP: folga para uso legítimo, mas corta brute force
                // em volume. A defesa primária continua sendo o bloqueio por conta (5 falhas).
                Window = TimeSpan.FromMinutes(1),
                PermitLimit = 20,
                QueueLimit = 0
            }));

    // Renovação de sessão (anônima, recebe o refresh token): o token tem 256 bits, então força bruta
    // não é viável; o teto por IP só corta abuso em volume. 30/min sobra para várias abas abertas.
    options.AddPolicy("refresh", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "sem-ip",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                Window = TimeSpan.FromMinutes(1),
                PermitLimit = 30,
                QueueLimit = 0
            }));

    // Recuperação de senha (3 endpoints anônimos): teto por IP contra brute force de código.
    // 10/min cobre o fluxo legítimo (solicitar + algumas validações + redefinir); o limite de
    // 5 tentativas por código é a trava fina por-conta.
    options.AddPolicy("recuperacao", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "sem-ip",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                Window = TimeSpan.FromMinutes(1),
                PermitLimit = 10,
                QueueLimit = 0
            }));

    // Auto-cadastro moderado (POST anônimo): anti-flood GENEROSO por IP — NÃO é identidade.
    // O dedupe por pessoa é por CPF (no serviço). Folgado de propósito p/ não punir aparelho
    // compartilhado (ex.: mãe e filha no mesmo celular). Configurável via AutoCadastro:MaxPorIpHora.
    var maxAutoCadastroPorHora = builder.Configuration.GetValue<int?>("AutoCadastro:MaxPorIpHora") ?? 8;
    options.AddPolicy("autocadastro", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "sem-ip",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                Window = TimeSpan.FromHours(1),
                PermitLimit = maxAutoCadastroPorHora,
                QueueLimit = 0
            }));
});

// A flag que loga códigos de verificação é só para desenvolvimento: fora dele, a API nem sobe.
CodigoDevLog.ExigirSoEmDesenvolvimento(builder.Configuration, builder.Environment.IsDevelopment());

// String de conexão com o banco de dados
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ClinicaDbContext>(options => options.UseSqlServer(connectionString));

// Configuração do JWT Authentication
var secretKey = builder.Configuration[ConfigKeys.JwtSecret] ?? throw new InvalidOperationException("JwtConfig:Secret não configurado. Defina em appsettings.json ou User Secrets.");
var jwtIssuer = builder.Configuration[ConfigKeys.JwtIssuer] ?? ConfigKeys.JwtIssuerPadrao;
var jwtAudience = builder.Configuration[ConfigKeys.JwtAudience] ?? ConfigKeys.JwtAudiencePadrao;
builder.Services.AddAuthentication(x =>
{
    x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(x =>
{
    // Exige HTTPS fora de Development; UTF8 (mais entropia que ASCII para chaves não-ASCII).
    x.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    x.SaveToken = true;
    x.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1)
    };

    // WebSocket não envia o header Authorization no handshake; o cliente SignalR
    // passa o JWT via query string (?access_token=...). Aqui copiamos esse token
    // para o contexto de autenticação, mas SÓ para as rotas do Hub — as APIs REST
    // continuam exigindo o token no header, como antes.
    x.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});

// SignalR: notificações em tempo real (push), substituindo o polling do front-end.
builder.Services.AddSignalR();

// Toda rota exige login, a menos que esteja marcada com [AllowAnonymous]. Assim uma rota pública
// é sempre uma decisão explícita, e uma ação nova que esqueça o [Authorize] não nasce aberta.
// O teste RotasAnonimasTests trava a lista das rotas públicas.
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Autorização: admin é superusuário — satisfaz qualquer [Authorize] (regra central).
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, ClinicaMaisSaude.API.Authorization.AdminSuperusuarioHandler>();
// Autorização por recurso: quem pode agir sobre qual agendamento (dono / profissional delegado).
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, ClinicaMaisSaude.API.Authorization.AgendamentoAuthorizationHandler>();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, ClinicaMaisSaude.API.Authorization.PacienteAuthorizationHandler>();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, ClinicaMaisSaude.API.Authorization.ContaAuthorizationHandler>();

// Injeção de Dependências
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IPacienteRepository, PacienteRepository>();
builder.Services.AddScoped<IAgendamentoRepository, AgendamentoRepository>();
builder.Services.AddScoped<IProfissionalRepository, ProfissionalRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IPacienteService, PacienteService>();
builder.Services.AddScoped<IConflitoHorarioService, ConflitoHorarioService>();
builder.Services.AddScoped<IDelegacaoProfissionalService, DelegacaoProfissionalService>();
builder.Services.AddScoped<IAgendamentoService, AgendamentoService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICadastroService, CadastroService>();
builder.Services.AddScoped<IAutoCadastroService, AutoCadastroService>();
builder.Services.AddScoped<IPrimeiroAcessoService, PrimeiroAcessoService>();
builder.Services.AddScoped<IVerificacaoEmailService, VerificacaoEmailService>();
builder.Services.AddScoped<IModeloDeclaracaoService, ModeloDeclaracaoService>();
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddScoped<IAvisoContaService, AvisoContaService>();
builder.Services.AddScoped<IRecuperacaoSenhaService, RecuperacaoSenhaService>();
builder.Services.AddScoped<IProbabilidadeFaltaService, ProbabilidadeFaltaService>();
builder.Services.AddScoped<IEspecialidadeService, EspecialidadeService>();
builder.Services.AddScoped<IPerfilService, PerfilService>();
builder.Services.AddScoped<IProfissionalService, ProfissionalService>();
builder.Services.AddScoped<IEscalaService, EscalaService>();
builder.Services.AddScoped<INotificacaoRepository, NotificacaoRepository>();
builder.Services.AddScoped<INotificacaoService, NotificacaoService>();
builder.Services.AddScoped<INotificadorTempoReal, NotificadorTempoRealSignalR>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<ITriagemIaGateway, GeminiTriagemGateway>();
builder.Services.AddScoped<IConsultaService, ConsultaService>();

builder.Services.AddHostedService<NotificacaoBackgroundService>();

var app = builder.Build();

// Mostra no log de qual base saiu o fuso do relógio da clínica (IANA ou o fallback fixo UTC-3).
app.Logger.LogInformation("Fuso horário da clínica: {Fuso} (base de fusos do sistema: {DoSistema})", Relogio.Fuso.Id, Relogio.FusoDoSistema);

// Cabeçalhos de segurança (CSP, nosniff, X-Frame-Options...) em toda resposta, inclusive nas de erro.
app.UseMiddleware<CabecalhosSegurancaMiddleware>();

// Primeiro middleware do pipeline: captura exceções de toda a aplicação.
app.UseExceptionHandler();

// HSTS: o navegador passa a usar só HTTPS com a API por 1 ano. Fora de Development (localhost não usa).
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Ativa a tela visual do Swagger apenas em ambiente de desenvolvimento
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("PermitirFrontEnd");

app.UseRateLimiter(); // aplica as políticas de rate limit (ex.: "login")

app.UseAuthentication(); // <-- Exigido pra ler o Token

// Middleware de segurança para interceptar requisições autenticadas de usuários bloqueados/banidos
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var userIdStr = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(userIdStr, out var userId))
        {
            var dbContext = context.RequestServices.GetRequiredService<ClinicaDbContext>();
            var dbUser = await dbContext.Usuarios.FindAsync(userId);
            if (dbUser != null && dbUser.IsBloqueado())
            {
                context.Response.StatusCode = 403;
                await context.Response.WriteAsync("Sua conta está bloqueada.");
                return;
            }

            // Conta não-ativa (paciente desativado/excluído/banido ou profissional excluído) não usa a API mesmo
            // com um JWT ainda válido — o gating de login sozinho deixaria uma janela aberta.
            var pacienteConta = await dbContext.Pacientes
                .FirstOrDefaultAsync(p => p.UsuarioId == userId);
            var profissionalInativo = pacienteConta == null && await dbContext.Profissionais
                .AnyAsync(p => p.UsuarioId == userId && p.Situacao != ClinicaMaisSaude.Domain.Enums.Situacao.Ativo);
            if ((pacienteConta != null && pacienteConta.Situacao != ClinicaMaisSaude.Domain.Enums.Situacao.Ativo) || profissionalInativo)
            {
                context.Response.StatusCode = 403;
                await context.Response.WriteAsync("Sua conta está bloqueada.");
                return;
            }
        }
    }
    await next();
});

app.UseAuthorization();  // <-- Exigido pra aplicar políticas (ex: [Authorize])

// Mapeia as rotas (Endpoints)
app.MapControllers();

// Endpoint do canal de tempo real. O cliente conecta em /hubs/notificacoes
// passando o JWT via query string (ver JwtBearerEvents.OnMessageReceived).
app.MapHub<NotificacaoHub>("/hubs/notificacoes");

// Garante o administrador inicial (senha vinda da configuração; ver AdminSeeder).
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    await AdminSeeder.SeedAdminAsync(
        services.GetRequiredService<ClinicaDbContext>(),
        services.GetRequiredService<IConfiguration>(),
        app.Environment.IsDevelopment(),
        services.GetRequiredService<ILogger<Program>>());

    // Modelo vigente de Declaração de Saúde (as 30 perguntas), se ainda não houver nenhum.
    await DeclaracaoSaudeSeeder.SeedAsync(
        services.GetRequiredService<ClinicaDbContext>(),
        services.GetRequiredService<ILogger<Program>>());
}

app.Run();