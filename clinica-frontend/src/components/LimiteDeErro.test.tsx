import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import LimiteDeErro from "./LimiteDeErro";

let quebrar = true;
function TelaInstavel() {
  if (quebrar) throw new Error("falha de teste");
  return <p>tela funcionando</p>;
}

beforeEach(() => {
  quebrar = true;
  vi.spyOn(console, "error").mockImplementation(() => {}); // o React e o boundary registram o erro
});
afterEach(() => {
  cleanup();
  vi.restoreAllMocks();
});

describe("LimiteDeErro", () => {
  it("mostra um aviso em vez de deixar a tela em branco", () => {
    render(<LimiteDeErro><TelaInstavel /></LimiteDeErro>);

    expect(screen.getByRole("alert").textContent).toContain("Não foi possível mostrar esta tela.");
  });

  it("Tentar de novo volta a mostrar a tela quando o problema passou", () => {
    render(<LimiteDeErro><TelaInstavel /></LimiteDeErro>);
    quebrar = false;

    fireEvent.click(screen.getByText("Tentar de novo"));

    expect(screen.getByText("tela funcionando")).toBeTruthy();
  });

  it("trocar de aba esquece o erro da aba anterior", () => {
    const { rerender } = render(<LimiteDeErro chave="relatorios"><TelaInstavel /></LimiteDeErro>);
    quebrar = false;

    rerender(<LimiteDeErro chave="agendamentos"><TelaInstavel /></LimiteDeErro>);

    expect(screen.getByText("tela funcionando")).toBeTruthy();
  });

  it("o erro de uma tela não derruba o que está fora do limite", () => {
    render(<div><nav>menu</nav><LimiteDeErro><TelaInstavel /></LimiteDeErro></div>);

    expect(screen.getByText("menu")).toBeTruthy();
  });
});
