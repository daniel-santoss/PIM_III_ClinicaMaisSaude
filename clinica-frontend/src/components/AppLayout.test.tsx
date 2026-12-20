import { describe, expect, it, vi } from "vitest";
import { render, screen, within, cleanup } from "@testing-library/react";
import { afterEach } from "vitest";
import AppLayout from "./AppLayout";

afterEach(cleanup);

function renderizarMenu(tipoUsuario: string, isAdmin = false) {
  const nada = vi.fn();
  render(
    <AppLayout
      tipoUsuario={tipoUsuario}
      isAdmin={isAdmin}
      abaAtiva="agendamentos"
      notificacoes={[]}
      onNavegar={nada}
      onLogout={nada}
      onAbrirPerfil={nada}
      onMarcarLida={nada}
      onRemoverNotificacao={nada}
      onNavegacaoNotificacao={nada}
    >
      <p>conteúdo</p>
    </AppLayout>
  );
  return within(screen.getAllByRole("navigation")[0]);
}

describe("menu do portal (vem do módulo de permissões)", () => {
  it("enfermeira vê Pacientes, Agendamentos e Relatórios", () => {
    const menu = renderizarMenu("Enfermeira");
    expect(menu.getByText("Pacientes")).toBeTruthy();
    expect(menu.getByText("Agendamentos")).toBeTruthy();
    expect(menu.getByText("Relatórios")).toBeTruthy();
    expect(menu.queryByText("Violações IA")).toBeNull();
    expect(menu.queryByText("Escala")).toBeNull();
  });

  it("paciente vê Agendar Consulta e Minhas Consultas", () => {
    const menu = renderizarMenu("Paciente");
    expect(menu.getByText("Agendar Consulta")).toBeTruthy();
    expect(menu.getByText("Minhas Consultas")).toBeTruthy();
    expect(menu.queryByText("Relatórios")).toBeNull();
  });

  it("admin vê Usuários e as abas de administração", () => {
    const menu = renderizarMenu("Admin", true);
    for (const rotulo of ["Usuários", "Agendamentos", "Escala", "Relatórios", "Solicitações", "Declaração de Saúde", "Violações IA"])
      expect(menu.getByText(rotulo)).toBeTruthy();
  });
});
