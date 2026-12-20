import { describe, expect, it } from "vitest";
import { abaInicial, abasPermitidas, podeVerAba, type Sessao } from "./permissoes";

const admin: Sessao = { tipoUsuario: "Admin", isAdmin: true };
const enfermeira: Sessao = { tipoUsuario: "Enfermeira", isAdmin: false };
const medico: Sessao = { tipoUsuario: "Medico", isAdmin: false };
const paciente: Sessao = { tipoUsuario: "Paciente", isAdmin: false };

describe("permissões do portal", () => {
  it("cada perfil vê as abas do seu menu, na ordem", () => {
    expect(abasPermitidas(admin)).toEqual(["pacientes", "agendamentos", "escala", "relatorios", "solicitacoes", "declaracao-saude", "violacoes"]);
    expect(abasPermitidas(enfermeira)).toEqual(["pacientes", "agendamentos", "relatorios"]);
    expect(abasPermitidas(medico)).toEqual(["agendamentos", "relatorios"]);
    expect(abasPermitidas(paciente)).toEqual(["agendamentos", "minhas-consultas"]);
  });

  it("só o admin abre a auditoria de violações da IA", () => {
    expect(podeVerAba("violacoes", admin)).toBe(true);
    expect(podeVerAba("violacoes", enfermeira)).toBe(false);
    expect(podeVerAba("violacoes", medico)).toBe(false);
    expect(podeVerAba("violacoes", paciente)).toBe(false);
  });

  it("paciente não vê relatórios nem a lista de pacientes", () => {
    expect(podeVerAba("relatorios", paciente)).toBe(false);
    expect(podeVerAba("pacientes", paciente)).toBe(false);
    expect(podeVerAba("minhas-consultas", paciente)).toBe(true);
  });

  it("aba desconhecida nunca é permitida", () => {
    expect(podeVerAba("painel", admin)).toBe(false);
    expect(podeVerAba("", admin)).toBe(false);
  });

  it("depois do login, a equipe de recepção abre Pacientes e os demais abrem Agendamentos", () => {
    expect(abaInicial(admin)).toBe("pacientes");
    expect(abaInicial(enfermeira)).toBe("pacientes");
    expect(abaInicial(medico)).toBe("agendamentos");
    expect(abaInicial(paciente)).toBe("agendamentos");
  });
});
