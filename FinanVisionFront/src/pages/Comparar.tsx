import { toast } from "sonner";
import { GitCompareArrows, Info, Trophy } from "lucide-react";
import { useComparar } from "@/hooks/useApi";
import { useImpressao } from "@/hooks/useImpressao";
import { AcoesExportacao } from "@/components/AcoesExportacao";
import { baixarCsv, linhasComparacao, nomeArquivo } from "@/lib/exportar";
import { useTitle } from "@/hooks/useTitle";
import { FinanciamentoForm } from "@/components/FinanciamentoForm";
import { ParcelasTable } from "@/components/ParcelasTable";
import { ComparacaoChart } from "@/components/charts/ComparacaoChart";
import { PageHeader } from "@/components/PageHeader";
import { EsqueletoResultado } from "@/components/estados";
import { MetricCard } from "@/components/MetricCard";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { montarComparacao } from "@/lib/simulacao";
import { formatCurrency, formatNumber } from "@/lib/utils";
import type { ComparacaoResponse, SimulacaoResponse } from "@/types/api";

function CartaoSistema({ nome, resultado, menorCusto, menorParcela }: { nome: "SAC" | "Price"; resultado: SimulacaoResponse; menorCusto: boolean; menorParcela: boolean }) {
  const primeira = resultado.parcelas[0];
  const ultima = resultado.parcelas[resultado.parcelas.length - 1];
  return (
    <Card className={menorCusto ? "border-primary ring-1 ring-primary" : undefined} data-testid={`cartao-${nome.toLowerCase()}`}>
      <CardHeader className="pb-3">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <CardTitle className="text-xl text-navy dark:text-foreground">{nome === "SAC" ? "SAC" : "Price"}</CardTitle>
          <div className="flex flex-wrap gap-2">
            {menorCusto && <Badge className="gap-1" data-testid={`selo-custo-${nome.toLowerCase()}`}><Trophy className="h-3 w-3" aria-hidden="true" />Menor custo total</Badge>}
            {menorParcela && <Badge variant="secondary" data-testid={`selo-parcela-${nome.toLowerCase()}`}>Menor parcela inicial</Badge>}
          </div>
        </div>
        <CardDescription>{nome === "SAC" ? "Amortização constante: a parcela diminui ao longo do tempo." : "Parcela fixa: o valor se mantém, com mais juros no total."}</CardDescription>
      </CardHeader>
      <CardContent className="grid grid-cols-2 gap-x-4 gap-y-3 text-sm">
        <Linha rotulo="Primeira parcela" valor={formatCurrency(primeira.valor)} forte />
        <Linha rotulo="Última parcela" valor={formatCurrency(ultima.valor)} />
        <Linha rotulo="Total pago" valor={formatCurrency(resultado.totalPago)} forte />
        <Linha rotulo="Total de juros" valor={formatCurrency(resultado.totalJuros)} />
        {resultado.custos && (
          <>
            <Linha rotulo="CET ao ano" valor={resultado.custos.cetAnual === null ? "Indefinido" : `${formatNumber(resultado.custos.cetAnual, 2)}%`} />
            <Linha rotulo="Custo total da operação" valor={formatCurrency(resultado.custos.custoTotalOperacao)} />
          </>
        )}
      </CardContent>
    </Card>
  );
}

function Linha({ rotulo, valor, forte }: { rotulo: string; valor: string; forte?: boolean }) {
  return (
    <div>
      <p className="text-muted-foreground">{rotulo}</p>
      <p className={forte ? "text-lg font-bold num" : "font-medium num"}>{valor}</p>
    </div>
  );
}

function Resultado({ dados, imprimindo }: { dados: ComparacaoResponse; imprimindo: boolean }) {
  const { resumo } = dados;
  const diferenca = Math.abs(resumo.diferencaTotalPago);
  const maisCaro = resumo.diferencaTotalPago > 0 ? "Price" : "SAC";

  return (
    <div className="space-y-8 animate-in fade-in duration-300" aria-live="polite">
      <div className="grid gap-4 md:grid-cols-2">
        <CartaoSistema nome="SAC" resultado={dados.sac} menorCusto={resumo.sistemaMenorCustoTotal === "SAC"} menorParcela={resumo.sistemaMenorParcelaInicial === "SAC"} />
        <CartaoSistema nome="Price" resultado={dados.price} menorCusto={resumo.sistemaMenorCustoTotal === "Price"} menorParcela={resumo.sistemaMenorParcelaInicial === "Price"} />
      </div>

      <div className="grid gap-4 sm:grid-cols-3">
        <MetricCard rotulo="Diferença no total pago" valor={diferenca === 0 ? "Sem diferença" : formatCurrency(diferenca)} dica={diferenca === 0 ? "Os dois sistemas custam o mesmo" : `O ${maisCaro} custa mais`} tom="atencao" testid="diferenca-total" />
        <MetricCard rotulo="Diferença nos juros" valor={formatCurrency(Math.abs(resumo.diferencaJuros))} dica="Juros do Price menos juros do SAC" />
        <MetricCard rotulo="Mês de cruzamento" valor={resumo.mesCruzamento === null ? "Não há" : `Parcela ${resumo.mesCruzamento}`} dica="Primeiro mês em que o SAC fica abaixo do Price" testid="mes-cruzamento" />
      </div>

      <p className="flex items-start gap-2 text-sm bg-accent text-accent-foreground rounded-lg p-4" data-testid="aviso-cruzamento">
        <Info className="h-4 w-4 mt-0.5 shrink-0" aria-hidden="true" />
        {resumo.mesCruzamento === null
          ? "Neste prazo a parcela do SAC não chega a ficar abaixo da parcela do Price."
          : `No início, a parcela do SAC é maior (${formatCurrency(resumo.primeiraParcelaSac)} contra ${formatCurrency(resumo.primeiraParcelaPrice)} no Price). A partir da parcela ${resumo.mesCruzamento}, a parcela do SAC passa a ser menor que a do Price e continua caindo até ${formatCurrency(resumo.ultimaParcelaSac)}.`}
      </p>

      <section className="space-y-3" aria-label="Gráfico das parcelas">
        <h2 className="text-lg font-semibold text-navy dark:text-foreground">Parcela mês a mês</h2>
        <Card><CardContent className="pt-6"><ComparacaoChart sac={dados.sac.parcelas} price={dados.price.parcelas} /></CardContent></Card>
      </section>

      <section className="space-y-3" aria-label="Cronogramas">
        <h2 className="text-lg font-semibold text-navy dark:text-foreground">Cronogramas</h2>
        {imprimindo ? (
          <div className="space-y-6">
            <div><h3 className="font-semibold mb-2">SAC</h3><ParcelasTable parcelas={dados.sac.parcelas} semPaginacao /></div>
            <div><h3 className="font-semibold mb-2">Price</h3><ParcelasTable parcelas={dados.price.parcelas} semPaginacao /></div>
          </div>
        ) : (
          <Tabs defaultValue="sac">
            <TabsList>
              <TabsTrigger value="sac">SAC</TabsTrigger>
              <TabsTrigger value="price">Price</TabsTrigger>
            </TabsList>
            <TabsContent value="sac"><ParcelasTable parcelas={dados.sac.parcelas} /></TabsContent>
            <TabsContent value="price"><ParcelasTable parcelas={dados.price.parcelas} /></TabsContent>
          </Tabs>
        )}
      </section>
    </div>
  );
}

export function Comparar() {
  useTitle("Comparar SAC e Price");
  const comparar = useComparar();
  const { imprimindo, imprimir } = useImpressao();

  return (
    <div className="container mx-auto px-4 py-10 max-w-5xl">
      <PageHeader
        titulo="Comparar SAC e Price"
        descricao="Informe os dados uma vez e veja os dois sistemas lado a lado."
        icone={<GitCompareArrows className="h-6 w-6" />}
        acoes={comparar.data && (
          <AcoesExportacao
            onCsv={() => baixarCsv(nomeArquivo("comparacao-sac-price"), linhasComparacao(comparar.data!.sac.parcelas, comparar.data!.price.parcelas))}
            onImprimir={imprimir}
          />
        )}
      />
      <Card className="shadow-md mb-10 no-print">
        <CardContent className="pt-6">
          <FinanciamentoForm
            comSistema={false}
            rotuloBotao="Comparar os dois sistemas"
            isLoading={comparar.isPending}
            onSubmit={(v, ref) => comparar.mutate(montarComparacao(v, ref), { onError: (e) => toast.error("Não foi possível comparar", { description: e.message }) })}
          />
        </CardContent>
      </Card>
      {comparar.isPending && <EsqueletoResultado />}
      {comparar.data && <Resultado dados={comparar.data} imprimindo={imprimindo} />}
    </div>
  );
}
