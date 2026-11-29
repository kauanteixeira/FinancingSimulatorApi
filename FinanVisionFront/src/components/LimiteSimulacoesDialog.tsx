import { Loader2, Trash2 } from "lucide-react";
import { toast } from "sonner";
import { useExcluirSimulacao, useHistorico } from "@/hooks/useApi";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Skeleton } from "@/components/ui/skeleton";
import { LIMITE_SIMULACOES_SALVAS } from "@/lib/simulacao";
import { formatCurrency, formatDate } from "@/lib/utils";

interface Props {
  aberto: boolean;
  onFechar: () => void;
  /** Mensagem devolvida pela API no 409. */
  mensagem: string;
  onTentarNovamente: () => void;
  tentando: boolean;
}

/** Aviso do limite de simulações salvas: mostra a mensagem da API e deixa o usuário excluir uma e tentar de novo. */
export function LimiteSimulacoesDialog({ aberto, onFechar, mensagem, onTentarNovamente, tentando }: Props) {
  const historico = useHistorico(aberto);
  const excluir = useExcluirSimulacao();
  const temVaga = (historico.data?.length ?? LIMITE_SIMULACOES_SALVAS) < LIMITE_SIMULACOES_SALVAS;

  return (
    <Dialog open={aberto} onOpenChange={(o) => !o && onFechar()}>
      <DialogContent className="max-w-lg" data-testid="dialogo-limite">
        <DialogHeader>
          <DialogTitle>Limite de simulações salvas</DialogTitle>
          <DialogDescription data-testid="mensagem-limite">{mensagem}</DialogDescription>
        </DialogHeader>

        <div className="space-y-2 max-h-72 overflow-y-auto" aria-label="Simulações salvas">
          {historico.isLoading && <Skeleton className="h-12 w-full" />}
          {historico.data?.map((s) => (
            <div key={s.id} className="flex items-center justify-between gap-3 rounded-lg border p-3">
              <div className="text-sm">
                <p className="font-medium num">{formatCurrency(s.valorImovel)} <span className="text-muted-foreground font-normal">({s.sistemaAmortizacao === "SAC" ? "SAC" : "Price"}, {s.prazoMeses} meses)</span></p>
                <p className="text-xs text-muted-foreground">{formatDate(s.dataCriacao)}</p>
              </div>
              <Button
                variant="outline" size="icon" className="text-destructive hover:text-destructive shrink-0"
                disabled={excluir.isPending}
                aria-label={`Excluir a simulação de ${formatCurrency(s.valorImovel)}`}
                data-testid={`dialogo-excluir-${s.id}`}
                onClick={() => excluir.mutate(s.id, {
                  onSuccess: () => toast.success("Simulação excluída"),
                  onError: (e) => toast.error("Não foi possível excluir", { description: e.message }),
                })}
              >
                <Trash2 className="h-4 w-4" />
              </Button>
            </div>
          ))}
        </div>

        <DialogFooter className="gap-2 sm:gap-2">
          <Button variant="outline" onClick={onFechar} data-testid="btn-simular-sem-salvar">Simular sem salvar</Button>
          <Button onClick={onTentarNovamente} disabled={!temVaga || tentando} data-testid="btn-tentar-salvar-de-novo">
            {tentando && <Loader2 className="h-4 w-4 animate-spin" />}
            Tentar salvar de novo
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
