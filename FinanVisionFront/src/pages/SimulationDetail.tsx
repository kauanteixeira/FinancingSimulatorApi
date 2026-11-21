import { Link } from "wouter";
import { ArrowLeft, FileText, Home as HomeIcon } from "lucide-react";
import { useSimulacao } from "@/hooks/useApi";
import { useImpressao } from "@/hooks/useImpressao";
import { AcoesExportacao } from "@/components/AcoesExportacao";
import { GraficosSimulacao } from "@/components/charts/GraficosSimulacao";
import { baixarCsv, linhasCronograma, nomeArquivo } from "@/lib/exportar";
import { useTitle } from "@/hooks/useTitle";
import { ResultadoSimulacao } from "@/components/ResultadoSimulacao";
import { EsqueletoResultado, EstadoErro } from "@/components/estados";
import { PageHeader } from "@/components/PageHeader";
import { Button } from "@/components/ui/button";
import { ApiError } from "@/services/api";

export function SimulationDetail({ id }: { id: string }) {
  useTitle("Detalhes da simulação");
  const simulacao = useSimulacao(id);
  const { imprimindo, imprimir } = useImpressao();
  const naoEncontrada = simulacao.error instanceof ApiError && simulacao.error.status === 404;

  return (
    <div className="container mx-auto px-4 py-10 max-w-5xl">
      <div className="flex items-center gap-2 text-sm text-muted-foreground mb-4 no-print">
        <Link href="/historico" className="hover:text-foreground flex items-center"><ArrowLeft className="h-4 w-4 mr-1" />Histórico</Link>
        <span aria-hidden="true">/</span>
        <span className="text-foreground font-medium">Detalhes da simulação</span>
      </div>

      <PageHeader
        titulo="Detalhes do financiamento"
        descricao="Resultado recalculado com base na simulação salva."
        icone={<FileText className="h-6 w-6" />}
        acoes={
          <>
            {simulacao.data && <AcoesExportacao onCsv={() => baixarCsv(nomeArquivo(`simulacao-${id}`), linhasCronograma(simulacao.data.parcelas))} onImprimir={imprimir} />}
            <Link href="/"><Button size="sm"><HomeIcon className="h-4 w-4" /> Nova simulação</Button></Link>
          </>
        }
      />

      {simulacao.isLoading && <EsqueletoResultado />}
      {simulacao.isError && (
        <EstadoErro
          mensagem={naoEncontrada ? "A simulação solicitada não existe ou você não tem permissão para acessá-la." : simulacao.error.message}
          aoTentarNovamente={naoEncontrada ? undefined : () => simulacao.refetch()}
        />
      )}
      {simulacao.data && (
        <div className="space-y-10">
          <ResultadoSimulacao resultado={simulacao.data} semPaginacao={imprimindo} />
          <section className="space-y-3" aria-label="Gráficos">
            <h3 className="text-lg font-semibold text-navy dark:text-foreground">Gráficos</h3>
            <GraficosSimulacao parcelas={simulacao.data.parcelas} />
          </section>
        </div>
      )}
    </div>
  );
}
