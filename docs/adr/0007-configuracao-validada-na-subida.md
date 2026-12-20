# 0007. Configuração validada na subida (Options pattern)

- **Data:** 20/12/2026
- **Situação:** Aceito

## Contexto
A configuração era lida com `config["Chave"]` em 25 pontos, cada um com seu valor padrão e sua
conversão. Faltando o segredo do JWT ou o pepper dos códigos, a API subia normalmente e só falhava no
primeiro login ou na primeira recuperação de senha.

## Opções
1. Converter as 25 leituras para classes de Options.
2. Converter só o que precisa de validação e falha cedo; o resto segue como está.

## Decisão
Opção 2. Três classes em `Application/Configuracao`, ligadas com `ValidateDataAnnotations()` e
`ValidateOnStart()`. Se alguma for inválida, a API não inicia e o log diz qual chave falta.
- `ConfiguracaoJwt` (seção `JwtConfig`): segredo obrigatório com 32+ caracteres e durações em faixa.
  Usada pela autenticação no `Program.cs` e pelo `AuthService`.
- `ConfiguracaoAgendamento` (seção `AgendamentoConfig`): limites do paciente. Usada pelo `AgendamentoService`.
- `ConfiguracaoSeguranca` (seção `Security`): pepper obrigatório com 16+ caracteres. Por enquanto só é
  validada na subida; os três services que o usam ainda leem pelo `IConfiguration` e migram quando
  forem mexidos.

## Consequências
- Configuração errada aparece ao subir, não no meio do uso.
- E-mail, Gemini, CORS, Redis e AdminSeed continuam lidos direto: são opcionais ou já têm tratamento
  próprio quando faltam.
