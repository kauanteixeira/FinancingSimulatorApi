import { useState } from "react";
import { Link } from "wouter";
import { toast } from "sonner";
import { Calculator, GitCompareArrows, LayoutGrid, Loader2 } from "lucide-react";
import { useCompararSalvas, useExcluirSimulacao, useHistorico } from "@/hooks/useApi";
import { useImpressao } from "@/hooks/useImpressao";
import { AcoesExportacao } from "@/components/AcoesExportacao";
import { baixarCsv, linhasComparacaoSalvas, nomeArquivo } from "@/lib/exportar";
import { useAuth } from "@/context/AuthContext";
import { useTitle } from "@/hooks/useTitle";
import { HistoryCard } from "@/components/HistoryCard";
import { ComparacaoSalvasTable } from "@/components/ComparacaoSalvasTable";
import { EstadoErro, EstadoVazio } from "@/components/estados";
import { LoginInvite } from "@/components/LoginInvite";
import { LoadingSpinner } from "@/components/LoadingSpinner";
import { PageHeader } from "@/components/PageHeader";
import { AlertDialog, AlertDialogAction, AlertDialogCancel, AlertDialogContent, AlertDialogDescription, AlertDialogFooter, AlertDialogHeader, AlertDialogTitle } from "@/components/ui/alert-dialog";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { LIMITE_SIMULACOES_SALVAS } from "@/lib/simulacao";
import { formatCurrency } from "@/lib/utils";
import type { ItemComparacaoSalva, SimulacaoHistorico } from "@/types/api";

const MAXIMO_NA_COMPARACAO = 3;

export function History() {
  useTitle("Histórico");
  const { isAuthenticated, isLoading: carregandoSessao } = useAuth();

  return (
    <div className="container mx-auto px-4 py-10 max-w-5xl">
      <PageHeader
        titulo="Seu histórico"
        descricao="Consulte, compare e exclua as simulações que você salvou."
        icone={<LayoutGrid className="h-6 w-6" />}
        acoes={<Link href="/"><Button data-testid="btn-nova-simulacao"><Calculator className="h-4 w-4" /> Nova simulação</Button></Link>}
      />
      {carregandoSessao ? <LoadingSpinner /> : isAuthenticated ? <Lista /> : (
        <LoginInvite titulo="Entre para ver seu histórico" texto="As simulações salvas ficam vinculadas à sua conta. Entre ou crie uma conta gratuita para salvar e consultar." />
      )}
    </div>
  );
}

function Lista() {
  const historico = useHistorico();
  const excluir = useExcluirSimulacao();
  const comparar = useCompararSalvas();
  const [selecionadas, setSelecionadas] = useState<number[]>([]);
  const [paraExcluir, setParaExcluir] = useState<SimulacaoHistorico | null>(null);
  const [comparacao, setComparacao] = useState<ItemComparacaoSalva[] | null>(null);
  const { imprimir } = useImpressao();

  if (historico.isLoading) {
    return (
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6" aria-busy="true">
        {Array.from({ length: 3 }).map((_, i) => <Card key={i}><CardContent className="p-6 space-y-3"><Skeleton className="h-6 w-32" /><Skeleton className="h-4 w-full" /><Skeleton className="h-9 w-full" /></CardContent></Card>)}
      </div>
    );
  }
  if (historico.isError) return <EstadoErro mensagem={historico.error.message} aoTentarNovamente={() => historico.refetch()} />;

  const itens = historico.data ?? [];
  if (itens.length === 0) {
    return (
      <EstadoVazio
        icone={<Calculator className="h-7 w-7" />}
        titulo="Você ainda não possui simulações salvas."
        texto="Faça uma simulação de financiamento e clique em salvar para que ela apareça aqui."
        acao={<Link href="/"><Button variant="outline">Ir para a simulação</Button></Link>}
      />
    );
  }

  const cheio = itens.length >= LIMITE_SIMULACOES_SALVAS;
  const alternar = (id: number, marcada: boolean) => {
    setComparacao(null);
    setSelecionadas((atual) => (marcada ? [...atual, id] : atual.filter((x) => x !== id)));
  };

  const aoComparar = () =>
    comparar.mutate(selecionadas, {
      onSuccess: (r) => setComparacao(r.simulacoes),
      onError: (e) => toast.error("Não foi possível comparar", { description: e.message }),
    });

  const aoConfirmarExclusao = () => {
    if (!paraExcluir) return;
    const id = paraExcluir.id;
    excluir.mutate(id, {
      onSuccess: () => {
        toast.success("Simulação excluída");
        setSelecionadas((s) => s.filter((x) => x !== id));
        setComparacao(null);
      },
      onError: (e) => toast.error("Não foi possível excluir", { description: e.message }),
      onSettled: () => setParaExcluir(null),
    });
  };

  return (
    <div className="space-y-8">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <p className={cheio ? "font-medium text-warning dark:text-amber-400" : "text-muted-foreground"} aria-live="polite" data-testid="contador-simulacoes">
          <span className="num font-semibold">{itens.length} de {LIMITE_SIMULACOES_SALVAS}</span> simulações salvas
          {cheio && " - limite atingido: exclua uma para salvar outra."}
        </p>
        <div className="flex items-center gap-3">
          <span className="text-sm text-muted-foreground" aria-live="polite">{selecionadas.length === 0 ? "Marque 2 ou 3 para comparar" : `${selecionadas.length} selecionada${selecionadas.length > 1 ? "s" : ""}`}</span>
          <Button onClick={aoComparar} disabled={selecionadas.length < 2 || comparar.isPending} data-testid="btn-comparar-selecionadas">
            {comparar.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : <GitCompareArrows className="h-4 w-4" />}
            Comparar selecionadas
          </Button>
        </div>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
        {itens.map((item) => (
          <HistoryCard
            key={item.id}
            item={item}
            selecionada={selecionadas.includes(item.id)}
            podeSelecionar={selecionadas.length < MAXIMO_NA_COMPARACAO}
            onSelecionar={(m) => alternar(item.id, m)}
            onExcluir={() => setParaExcluir(item)}
          />
        ))}
      </div>

      {comparacao && (
        <section className="space-y-3 animate-in fade-in duration-300" aria-label="Comparação das simulações selecionadas">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <h2 className="text-lg font-semibold text-navy dark:text-foreground">Comparação das simulações selecionadas</h2>
            <AcoesExportacao onCsv={() => baixarCsv(nomeArquivo("comparacao-simulacoes"), linhasComparacaoSalvas(comparacao))} onImprimir={imprimir} />
          </div>
          <ComparacaoSalvasTable itens={comparacao} />
        </section>
      )}

      <AlertDialog open={paraExcluir !== null} onOpenChange={(o) => !o && setParaExcluir(null)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Excluir esta simulação?</AlertDialogTitle>
            <AlertDialogDescription>
              {paraExcluir && <>A simulação de {formatCurrency(paraExcluir.valorImovel)} ({paraExcluir.sistemaAmortizacao === "SAC" ? "SAC" : "Price"}, {paraExcluir.prazoMeses} meses) será removida do seu histórico. Isso libera uma vaga das {LIMITE_SIMULACOES_SALVAS} simulações salvas.</>}
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Cancelar</AlertDialogCancel>
            <AlertDialogAction onClick={aoConfirmarExclusao} data-testid="confirmar-excluir">Excluir</AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}
