import type { PacienteResponse } from '@/lib/api-contrato';

// Campos do PacienteResponse (GET /api/Pacientes/{id}) usados no app, vindos do contrato da API
// (contrato/openapi.json, ADR 0013). `temProblemaMemoria` é lido apenas para exibição read-only.
export type PacientePerfil = Pick<
  PacienteResponse,
  'id' | 'nome' | 'cpf' | 'telefone' | 'email' | 'temProblemaMemoria' | 'fotoBase64'
>;

export interface DadosPerfilInput {
  nome: string;
  email: string;
  telefone: string;
}
