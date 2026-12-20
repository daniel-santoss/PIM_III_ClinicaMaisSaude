import { perfis } from "../constants/perfis";

// Módulo único de permissões do portal (ver docs/adr/0012). O menu e as páginas perguntam aqui o que
// cada perfil pode ver, em vez de repetir a regra em cada lugar. A API continua sendo a barreira de
// verdade (ela confere papel e posse do recurso); isto só decide o que a interface mostra.

export type Aba =
  | "pacientes"
  | "agendamentos"
  | "minhas-consultas"
  | "relatorios"
  | "escala"
  | "solicitacoes"
  | "declaracao-saude"
  | "violacoes";

export interface Sessao {
  tipoUsuario: string;
  isAdmin: boolean;
}

// Na ordem em que aparecem no menu.
const ABAS_POR_PERFIL: Record<"admin" | "enfermeira" | "medico" | "paciente", readonly Aba[]> = {
  admin: ["pacientes", "agendamentos", "escala", "relatorios", "solicitacoes", "declaracao-saude", "violacoes"],
  enfermeira: ["pacientes", "agendamentos", "relatorios"],
  medico: ["agendamentos", "relatorios"],
  paciente: ["agendamentos", "minhas-consultas"],
};

function perfilDa(sessao: Sessao): keyof typeof ABAS_POR_PERFIL {
  if (sessao.isAdmin) return "admin";
  if (sessao.tipoUsuario === perfis.enfermeira) return "enfermeira";
  if (sessao.tipoUsuario === perfis.medico) return "medico";
  return "paciente";
}

export const ehPaciente = (sessao: Sessao) => perfilDa(sessao) === "paciente";

/** Abas que o perfil pode abrir, na ordem do menu. */
export function abasPermitidas(sessao: Sessao): readonly Aba[] {
  return ABAS_POR_PERFIL[perfilDa(sessao)];
}

/** A aba pode ser mostrada para esta sessão? (Abas desconhecidas: não.) */
export function podeVerAba(aba: string, sessao: Sessao): aba is Aba {
  return (abasPermitidas(sessao) as readonly string[]).includes(aba);
}

/** Aba aberta logo depois do login. */
export function abaInicial(sessao: Sessao): Aba {
  return abasPermitidas(sessao)[0] === "pacientes" ? "pacientes" : "agendamentos";
}
