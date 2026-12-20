import { describe, expect, it } from "vitest";
import { instanteDaApi } from "./dates";

describe("instanteDaApi", () => {
  it("lê o horário de Brasília com o fuso que a API manda", () => {
    const data = instanteDaApi("2026-12-20T15:37:02.123-03:00");
    expect(data?.toISOString()).toBe("2026-12-20T18:37:02.123Z");
  });

  it("aceita UTC explícito", () => {
    expect(instanteDaApi("2026-12-20T18:37:02Z")?.toISOString()).toBe("2026-12-20T18:37:02.000Z");
  });

  it("valor sem fuso (formato antigo) é tratado como UTC", () => {
    expect(instanteDaApi("2026-12-20T18:37:02")?.toISOString()).toBe("2026-12-20T18:37:02.000Z");
  });

  it("vazio ou inválido vira null, nunca Invalid Date", () => {
    expect(instanteDaApi(undefined)).toBeNull();
    expect(instanteDaApi("")).toBeNull();
    expect(instanteDaApi("não é data")).toBeNull();
  });
});
