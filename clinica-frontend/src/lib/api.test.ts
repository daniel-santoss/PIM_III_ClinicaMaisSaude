import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { api, ApiError, mensagemDeErro } from "./api";

function resposta(status: number, corpo?: unknown, cabecalhos: Record<string, string> = {}) {
  const texto = corpo === undefined ? "" : typeof corpo === "string" ? corpo : JSON.stringify(corpo);
  const tipo = typeof corpo === "string" ? "text/plain" : "application/problem+json";
  return new Response(status === 204 ? null : texto, { status, headers: { "Content-Type": tipo, ...cabecalhos } });
}

const fetchFalso = vi.fn();

beforeEach(() => {
  vi.stubGlobal("fetch", fetchFalso);
  localStorage.setItem("authToken", "token-de-teste");
});

afterEach(() => {
  fetchFalso.mockReset();
  vi.unstubAllGlobals();
  localStorage.clear();
});

describe("cliente da API", () => {
  it("manda o token e devolve o JSON", async () => {
    fetchFalso.mockResolvedValue(new Response(JSON.stringify([{ id: 1 }]), { status: 200, headers: { "Content-Type": "application/json" } }));

    const dados = await api.get<{ id: number }[]>("/api/Consultas/violacoes");

    expect(dados).toEqual([{ id: 1 }]);
    const [url, init] = fetchFalso.mock.calls[0];
    expect(url).toMatch(/\/api\/Consultas\/violacoes$/);
    expect(new Headers(init.headers).get("Authorization")).toBe("Bearer token-de-teste");
  });

  it("dispensa o aviso genérico do interceptor (a tela mostra o erro)", async () => {
    fetchFalso.mockResolvedValue(resposta(204));

    await api.delete("/api/Agendamentos/1");

    expect(fetchFalso.mock.calls[0][1].semAvisoGlobal).toBe(true);
  });

  it("envia o corpo como JSON", async () => {
    fetchFalso.mockResolvedValue(resposta(204));

    await api.patch("/api/Agendamentos/1/status", 7);

    const init = fetchFalso.mock.calls[0][1];
    expect(init.method).toBe("PATCH");
    expect(init.body).toBe("7");
    expect(new Headers(init.headers).get("Content-Type")).toBe("application/json");
  });

  it("erro da API vira ApiError com a mensagem e o traceId", async () => {
    fetchFalso.mockResolvedValue(resposta(400, { title: "Regra de negócio violada", detail: "Horário indisponível.", message: "Horário indisponível.", traceId: "00-abc-01" }));

    const erro = await api.post("/api/Agendamentos", {}).catch(e => e);

    expect(erro).toBeInstanceOf(ApiError);
    expect(erro.status).toBe(400);
    expect(erro.message).toBe("Horário indisponível.");
    expect(erro.traceId).toBe("00-abc-01");
  });

  it("erro de validação traz os erros por campo", async () => {
    fetchFalso.mockResolvedValue(resposta(400, { title: "Requisição inválida", detail: "A nova data deve ser no futuro.", message: "A nova data deve ser no futuro.", errors: { NovaDataHora: ["A nova data deve ser no futuro."] } }));

    const erro = (await api.patch("/x", {}).catch(e => e)) as ApiError;

    expect(erro.erros).toEqual({ NovaDataHora: ["A nova data deve ser no futuro."] });
  });

  it("erro sem corpo usa uma mensagem padrão pelo status", async () => {
    fetchFalso.mockResolvedValue(resposta(403));

    const erro = (await api.get("/x").catch(e => e)) as ApiError;

    expect(erro.message).toBe("Você não tem permissão para esta ação.");
  });

  it("erro em texto puro usa o próprio texto", async () => {
    fetchFalso.mockResolvedValue(resposta(400, "Status inválido."));

    const erro = (await api.get("/x").catch(e => e)) as ApiError;

    expect(erro.message).toBe("Status inválido.");
  });

  it("mensagemDeErro trata falha de rede e erro desconhecido", () => {
    expect(mensagemDeErro(new ApiError(409, "Conflito de agenda."))).toBe("Conflito de agenda.");
    expect(mensagemDeErro(new TypeError("Failed to fetch"))).toMatch(/Sem conexão/);
    expect(mensagemDeErro(new Error("x"), "Padrão.")).toBe("Padrão.");
  });
});
