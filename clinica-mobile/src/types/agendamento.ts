import type { AgendamentoResponse } from '@/lib/api-contrato';

// Subconjunto do AgendamentoResponse relevante para o paciente no mobile. Os campos vêm do contrato
// da API (contrato/openapi.json, ADR 0013): se o back renomear ou mudar um deles, o tsc acusa aqui.
export type Agendamento = Pick<
  AgendamentoResponse,
  | 'id'
  | 'dataHoraConsulta'
  | 'tipoConsulta'
  | 'status'
  | 'nomeProfissional'
  | 'profissionalId'
  | 'especialidade'
  | 'agendamentoOrigemId'
  // Acompanhamento de resultado de exame (informativo para o paciente).
  | 'exigeResultadoPosterior'
  | 'resultadoDisponivel'
  | 'resultadoRetirado'
>;
