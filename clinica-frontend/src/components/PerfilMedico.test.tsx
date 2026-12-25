import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import PerfilMedico from "./PerfilMedico";

const perfil = { tipo: "Medico", nome: "Ana Lima", email: "ana@clinicamaissaude.com.br", telefone: null, cpf: "39053344705", fotoBase64: null };
const servidor = vi.fn();
let senhaAceita = true;

const json = (status: number, corpo: unknown) =>
  new Response(JSON.stringify(corpo), { status, headers: { "Content-Type": "application/json" } });

/** Só o que grava: "PATCH /api/Perfil/senha" etc., na ordem em que saiu. */
const gravacoes = () => servidor.mock.calls
  .filter(([, init]) => init.method !== "GET")
  .map(([url, init]) => `${init.method} ${new URL(url).pathname}`);

beforeEach(() => {
  senhaAceita = true;
  servidor.mockReset();
  servidor.mockImplementation(async (url: string, init: RequestInit) => {
    if (url.endsWith("/api/Perfil/senha"))
      return senhaAceita ? json(200, { mensagem: "ok" }) : json(400, { detail: "A senha atual está incorreta." });
    if (url.endsWith("/api/Especialidades/minhas")) return json(200, []);
    return json(200, init.method === "GET" ? perfil : { mensagem: "ok" });
  });
  vi.stubGlobal("fetch", servidor);
  localStorage.setItem("profissionalId", "1");
  localStorage.setItem("tipoUsuario", "Medico");
});

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
  localStorage.clear();
});

async function editarTrocandoASenha(confirmacao = "NovaSenha123!") {
  render(<PerfilMedico />);
  fireEvent.click(await screen.findByText("Editar"));
  fireEvent.click(screen.getByText("Alterar"));
  fireEvent.change(screen.getByPlaceholderText("Sua senha atual"), { target: { value: "Senha123!" } });
  fireEvent.change(screen.getByPlaceholderText("Nova senha"), { target: { value: "NovaSenha123!" } });
  fireEvent.change(screen.getByPlaceholderText("Confirme a nova senha"), { target: { value: confirmacao } });
  fireEvent.click(screen.getByText("Salvar"));
}

describe("salvar o perfil trocando a senha", () => {
  it("senha atual errada: nada mais é gravado", async () => {
    senhaAceita = false;
    await editarTrocandoASenha();

    await waitFor(() => expect(gravacoes()).toContain("PATCH /api/Perfil/senha"));
    await screen.findByText("Salvar"); // terminou e continua editando
    expect(gravacoes()).toEqual(["PATCH /api/Perfil/senha"]);
  });

  it("confirmação diferente: nem chama a API", async () => {
    await editarTrocandoASenha("OutraSenha123!");

    await screen.findByText("Salvar");
    expect(gravacoes()).toEqual([]);
  });

  it("tudo certo: senha, dados e especialidades, nesta ordem", async () => {
    await editarTrocandoASenha();

    await screen.findByText("Editar");
    expect(gravacoes()).toEqual(["PATCH /api/Perfil/senha", "PATCH /api/Perfil", "PUT /api/Especialidades/minhas"]);
  });
});
