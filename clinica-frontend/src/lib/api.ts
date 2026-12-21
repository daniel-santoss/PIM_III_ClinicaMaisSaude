import { API_URL } from "../constants/api";
import { storageKeys } from "../constants/storage";

// Cliente único da API no portal (ver docs/adr/0012). Toda chamada nova passa por aqui:
// - põe o token da sessão (a renovação automática continua no fetchInterceptor);
// - resposta fora de 2xx LANÇA ApiError com a mensagem que a API mandou, em vez de cada tela
//   checar res.ok e adivinhar onde está o texto do erro;
// - devolve o JSON já convertido (ou nada, no 204).
// O ESLint proíbe fetch() direto fora deste arquivo; as telas antigas migram aos poucos.

export class ApiError extends Error {
  readonly status: number;
  readonly traceId?: string;
  /** Erros de validação por campo (quando a API manda "errors"). */
  readonly erros?: Record<string, string[]>;

  constructor(status: number, mensagem: string, traceId?: string, erros?: Record<string, string[]>) {
    super(mensagem);
    this.name = "ApiError";
    this.status = status;
    this.traceId = traceId;
    this.erros = erros;
  }
}

const MENSAGEM_PADRAO: Record<number, string> = {
  401: "Sua sessão expirou. Entre novamente.",
  403: "Você não tem permissão para esta ação.",
  404: "Registro não encontrado.",
  429: "Muitas tentativas seguidas. Aguarde um minuto e tente de novo.",
};

/** Monta o ApiError a partir da resposta de erro (formato padrão da API, docs/adr/0006). */
export async function erroDaResposta(res: Response): Promise<ApiError> {
  const padrao = MENSAGEM_PADRAO[res.status] ?? (res.status >= 500
    ? "Erro interno. Tente novamente em instantes."
    : "Não foi possível concluir a operação.");
  const traceIdCabecalho = res.headers.get("X-Trace-Id") ?? undefined;

  const texto = await res.text().catch(() => "");
  if (!texto) return new ApiError(res.status, padrao, traceIdCabecalho);
  try {
    const corpo = JSON.parse(texto) as { message?: string; detail?: string; title?: string; traceId?: string; errors?: Record<string, string[]> };
    return new ApiError(res.status, corpo.message || corpo.detail || corpo.title || padrao, corpo.traceId ?? traceIdCabecalho, corpo.errors);
  } catch {
    // Corpo em texto puro (respostas antigas): é a própria mensagem.
    return new ApiError(res.status, texto, traceIdCabecalho);
  }
}

/** Quem usa este cliente mostra o próprio erro; a marca dispensa o aviso genérico do fetchInterceptor. */
export type OpcoesFetch = RequestInit & { semAvisoGlobal?: boolean };

type Metodo = "GET" | "POST" | "PUT" | "PATCH" | "DELETE";

async function requisitar<T>(metodo: Metodo, caminho: string, corpo?: unknown): Promise<T> {
  const cabecalhos = new Headers({ Accept: "application/json" });
  const token = localStorage.getItem(storageKeys.authToken);
  if (token) cabecalhos.set("Authorization", `Bearer ${token}`);

  let body: BodyInit | undefined;
  if (corpo instanceof FormData) {
    body = corpo; // o navegador define o Content-Type com o boundary
  } else if (corpo !== undefined) {
    cabecalhos.set("Content-Type", "application/json");
    body = JSON.stringify(corpo);
  }

  const opcoes: OpcoesFetch = { method: metodo, headers: cabecalhos, body, semAvisoGlobal: true };
  const res = await fetch(`${API_URL}${caminho}`, opcoes);
  if (!res.ok) throw await erroDaResposta(res);
  if (res.status === 204) return undefined as T;

  const tipo = res.headers.get("Content-Type") ?? "";
  return (tipo.includes("json") ? await res.json() : await res.text()) as T;
}

export const api = {
  get: <T>(caminho: string) => requisitar<T>("GET", caminho),
  post: <T = void>(caminho: string, corpo?: unknown) => requisitar<T>("POST", caminho, corpo),
  put: <T = void>(caminho: string, corpo?: unknown) => requisitar<T>("PUT", caminho, corpo),
  patch: <T = void>(caminho: string, corpo?: unknown) => requisitar<T>("PATCH", caminho, corpo),
  delete: <T = void>(caminho: string) => requisitar<T>("DELETE", caminho),
};

/** Texto para mostrar ao usuário a partir de qualquer erro (ApiError, falha de rede ou outro). */
export function mensagemDeErro(erro: unknown, padrao = "Não foi possível concluir a operação."): string {
  if (erro instanceof ApiError) return erro.message;
  if (erro instanceof TypeError) return "Sem conexão com o servidor. Verifique a internet e tente de novo.";
  return padrao;
}
