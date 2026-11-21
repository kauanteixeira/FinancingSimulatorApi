import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api, ApiError } from "@/services/api";
import type {
  AmortizacaoExtraRequest,
  AmortizacaoExtraResponse,
  AnalisePerfil,
  ComparacaoSalvasResponse,
  ComparacaoRequest,
  ComparacaoResponse,
  PerfilRequest,
  PerfilSalvo,
  ReferenciasCustos,
  ReversaRequest,
  ReversaResponse,
  SimulacaoHistorico,
  SimulacaoRequest,
  SimulacaoResponse,
} from "@/types/api";

// Chamadas à API com cache e estados de carregamento (react-query).

export const useReferenciasCustos = () =>
  useQuery({
    queryKey: ["referencias-custos"],
    queryFn: async () => (await api.get<ReferenciasCustos>("/api/Referencias/custos")).data,
    staleTime: Infinity,
  });

export const useHistorico = (habilitado = true) =>
  useQuery({
    queryKey: ["historico"],
    queryFn: async () => (await api.get<SimulacaoHistorico[]>("/api/Simulacao/historico")).data ?? [],
    enabled: habilitado,
  });

export const useSimulacao = (id: string) =>
  useQuery({
    queryKey: ["simulacao", id],
    queryFn: async () => (await api.get<SimulacaoResponse>(`/api/Simulacao/${id}`)).data,
  });

/** Perfil salvo do usuário logado. `null` quando ainda não existe (a API responde 404, que aqui não é erro). */
export const usePerfil = (habilitado = true) =>
  useQuery({
    queryKey: ["perfil"],
    queryFn: async (): Promise<PerfilSalvo | null> => {
      try {
        return (await api.get<PerfilSalvo>("/api/Perfil")).data;
      } catch (e) {
        if (e instanceof ApiError && e.status === 404) return null;
        throw e;
      }
    },
    enabled: habilitado,
  });

export const useSimular = () =>
  useMutation({ mutationFn: async (dados: SimulacaoRequest) => (await api.post<SimulacaoResponse>("/api/Simulacao", dados)).data });

export const useComparar = () =>
  useMutation({ mutationFn: async (dados: ComparacaoRequest) => (await api.post<ComparacaoResponse>("/api/Simulacao/comparar", dados)).data });

export const useReversa = () =>
  useMutation({ mutationFn: async (dados: ReversaRequest) => (await api.post<ReversaResponse>("/api/Simulacao/reversa", dados)).data });

export const useAnalisarPerfil = () =>
  useMutation({ mutationFn: async (dados: PerfilRequest) => (await api.post<AnalisePerfil>("/api/Perfil/analisar", dados)).data });

export const useSalvarSimulacao = () => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async (dados: SimulacaoRequest) => (await api.post<SimulacaoResponse>("/api/Simulacao/salvar", dados)).data,
    onSuccess: () => qc.invalidateQueries({ queryKey: ["historico"] }),
  });
};

export const useSalvarPerfil = () => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async (dados: PerfilRequest) => (await api.put<PerfilSalvo>("/api/Perfil", dados)).data,
    onSuccess: (salvo) => qc.setQueryData(["perfil"], salvo),
  });
};

export const useExcluirPerfil = () => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async () => api.delete("/api/Perfil"),
    onSuccess: () => qc.setQueryData(["perfil"], null),
  });
};

export const useAmortizacaoExtra = () =>
  useMutation({
    mutationFn: async (dados: AmortizacaoExtraRequest) =>
      (await api.post<AmortizacaoExtraResponse>("/api/Simulacao/amortizacao-extra", dados)).data,
  });

export const useExcluirSimulacao = () => {
  const qc = useQueryClient();
  return useMutation({
    mutationFn: async (id: number) => api.delete(`/api/Simulacao/${id}`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ["historico"] }),
  });
};

export const useCompararSalvas = () =>
  useMutation({
    mutationFn: async (ids: number[]) => (await api.post<ComparacaoSalvasResponse>("/api/Simulacao/comparar-salvas", { ids })).data,
  });
