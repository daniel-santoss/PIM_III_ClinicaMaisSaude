# 0008. Resiliência na chamada ao Gemini

- **Data:** 20/12/2026
- **Situação:** Aceito

## Contexto
A triagem por IA chama a API do Gemini, que no plano gratuito devolve 503 e 500 com frequência. O
gateway tinha timeout de 10 s e mensagens boas, mas nenhuma nova tentativa: uma falha passageira já
virava erro para o paciente.

## Opções
1. Laço de retry escrito à mão no gateway.
2. `Microsoft.Extensions.Http.Resilience` (Polly) configurado no cliente HTTP nomeado.

## Decisão
Opção 2, no cliente `ClienteHttpGemini`:
- até 2 novas tentativas, com espera exponencial e jitter, **só** para falha passageira (5xx, 408,
  timeout, erro de rede);
- 429 (cota) e 4xx não são repetidos;
- 10 s por tentativa e 25 s no total;
- disjuntor: com metade das chamadas falhando (mínimo de 5 em 60 s), para de chamar por 30 s.

O gateway traduz timeout e disjuntor aberto nas mensagens que já existiam.

## Consequências
- Falhas passageiras se resolvem sem o paciente perceber, ao custo de até ~25 s no pior caso.
- Os testes `ClienteHttpGeminiTests` fixam a política com um servidor falso.
