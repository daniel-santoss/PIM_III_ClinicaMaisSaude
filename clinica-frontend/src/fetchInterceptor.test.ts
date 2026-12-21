import { afterAll, beforeAll, beforeEach, describe, expect, it, vi } from "vitest";

const servidor = vi.fn();
const avisos: string[] = [];
const anotarAviso = (e: Event) => avisos.push((e as CustomEvent<{ message: string }>).detail.message);

beforeAll(async () => {
  // O interceptor guarda o fetch que existe quando é importado, então o falso entra antes.
  vi.stubGlobal("fetch", servidor);
  window.addEventListener("addToast", anotarAviso);
  await import("./fetchInterceptor");
});

afterAll(() => {
  window.removeEventListener("addToast", anotarAviso);
  vi.unstubAllGlobals();
});

beforeEach(() => {
  avisos.length = 0;
  servidor.mockReset();
  servidor.mockImplementation(async () => new Response(JSON.stringify({ detail: "Paciente não encontrado." }), {
    status: 404, headers: { "Content-Type": "application/problem+json" },
  }));
});

describe("aviso genérico do interceptor", () => {
  it("aparece nas telas que ainda usam fetch direto", async () => {
    await window.fetch("/api/Pacientes/1");

    expect(avisos).toEqual(["Registro não encontrado."]);
  });

  it("não aparece quando a chamada vem de lib/api, que já mostra a mensagem da API", async () => {
    const { api, mensagemDeErro } = await import("./lib/api");

    const erro = await api.get("/api/Pacientes/1").catch((e: unknown) => e);

    expect(mensagemDeErro(erro)).toBe("Paciente não encontrado.");
    expect(avisos).toEqual([]);
  });
});
