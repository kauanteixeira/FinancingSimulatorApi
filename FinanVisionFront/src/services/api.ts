// "??" e não "||": VITE_API_BASE_URL="" (produção atrás do Nginx) gera URLs relativas, na mesma origem.
export const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5024";

export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
}

/** Erro da API: `message` é o texto do envelope (já em português) e `status` o código HTTP. */
export class ApiError extends Error {
  status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

const MENSAGENS_PADRAO: Record<number, string> = {
  403: "Você não tem permissão para realizar esta ação.",
  404: "Não encontramos o que você procurou.",
  409: "Esta ação conflita com o estado atual dos seus dados.",
  413: "Os dados enviados são grandes demais.",
  429: "Muitas tentativas em pouco tempo. Aguarde um instante e tente novamente.",
};

async function request<T>(endpoint: string, options: RequestInit = {}): Promise<ApiResponse<T>> {
  const url = `${API_BASE_URL}${endpoint}`;

  const headers = new Headers(options.headers);
  headers.set("Content-Type", "application/json");

  const token = localStorage.getItem("finanvision_token");
  if (token) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  let response: Response;
  try {
    response = await fetch(url, { ...options, headers });
  } catch {
    throw new ApiError("Não foi possível conectar ao servidor. Verifique sua conexão.", 0);
  }

  // Mesmo com erro HTTP, a API responde no envelope { success, message, data }.
  const data: ApiResponse<T> | null = await response.json().catch(() => null);

  if (!response.ok) {
    if (data && data.message) {
      throw new ApiError(data.message, response.status);
    }
    // 401 sem corpo: token ausente, inválido ou expirado. Limpa a sessão e volta ao login.
    if (response.status === 401) {
      localStorage.removeItem("finanvision_token");
      window.location.href = "/login";
      throw new ApiError("Sessão expirada. Faça login novamente.", 401);
    }
    throw new ApiError(MENSAGENS_PADRAO[response.status] ?? `Erro na requisição: ${response.statusText}`, response.status);
  }

  if (data && data.success === false) {
    throw new ApiError(data.message || "Erro desconhecido.", response.status);
  }

  return data as ApiResponse<T>;
}

export const api = {
  get: <T = unknown>(endpoint: string) => request<T>(endpoint, { method: "GET" }),
  post: <T = unknown>(endpoint: string, body?: unknown) => request<T>(endpoint, { method: "POST", body: JSON.stringify(body) }),
  put: <T = unknown>(endpoint: string, body?: unknown) => request<T>(endpoint, { method: "PUT", body: JSON.stringify(body) }),
  delete: <T = unknown>(endpoint: string) => request<T>(endpoint, { method: "DELETE" }),
};
