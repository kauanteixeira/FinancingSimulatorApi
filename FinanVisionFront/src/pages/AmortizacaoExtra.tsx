import { useEffect, useMemo } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useSearch } from "wouter";
import { toast } from "sonner";
import { Loader2, PiggyBank } from "lucide-react";
import { useAmortizacaoExtra } from "@/hooks/useApi";
import { useImpressao } from "@/hooks/useImpressao";
import { AcoesExportacao } from "@/components/AcoesExportacao";
import { baixarCsv, linhasCronogramaComAportes, nomeArquivo } from "@/lib/exportar";
import { useTitle } from "@/hooks/useTitle";
import { CamposFinanciamento } from "@/components/CamposFinanciamento";
import { CurrencyInput, IntegerInput } from "@/components/inputs";
import { PageHeader } from "@/components/PageHeader";
import { EsqueletoResultado } from "@/components/estados";
import { MetricCard } from "@/components/MetricCard";
import { ParcelasAporteTable } from "@/components/ParcelasAporteTable";
import { SaldoComAportesChart } from "@/components/charts/SaldoComAportesChart";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Form, FormControl, FormDescription, FormField, FormItem, FormLabel, FormMessage } from "@/components/ui/form";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { criarSchemaAmortizacaoExtra, FINANCIAMENTO_VAZIO, montarAmortizacaoExtra, type AmortizacaoExtraValores, type FinanciamentoValores } from "@/lib/simulacao";
import { cn, formatCurrency, formatPrazo } from "@/lib/utils";

const OPCOES_TIPO = [
  { valor: "Mensal", titulo: "Todo mês", texto: "O mesmo valor, todo mês, a partir do mês escolhido." },
  { valor: "Unica", titulo: "Uma vez só", texto: "Um aporte único (13º, FGTS, bônus) no mês escolhido." },
] as const;

const OPCOES_EFEITO = [
  { valor: "ReduzirPrazo", titulo: "Reduzir o prazo", texto: "A parcela continua a mesma e o financiamento termina antes." },
  { valor: "ReduzirParcela", titulo: "Reduzir a parcela", texto: "O prazo continua o mesmo e a parcela diminui depois do aporte." },
] as const;

/** Valores iniciais vindos da tela de simulação (parâmetros na URL). */
function valoresDaUrl(busca: string): Partial<AmortizacaoExtraValores> {
  const q = new URLSearchParams(busca);
  const num = (k: string) => (q.has(k) && Number.isFinite(Number(q.get(k))) ? Number(q.get(k)) : undefined);
  const sistema = q.get("sistema") === "PRICE" ? "PRICE" : "SAC";
  return { valorImovel: num("valorImovel"), valorEntrada: num("valorEntrada"), taxaJuros: num("taxaJuros"), prazoFinanciamento: num("prazoFinanciamento"), tipoFinanciamento: sistema };
}

export function AmortizacaoExtra() {
  useTitle("Amortização extra");
  const busca = useSearch();
  const calcular = useAmortizacaoExtra();
  const { imprimir } = useImpressao();
  const inicial = useMemo(() => valoresDaUrl(busca), [busca]);

  const form = useForm<AmortizacaoExtraValores>({
    resolver: zodResolver(criarSchemaAmortizacaoExtra()),
    defaultValues: { ...FINANCIAMENTO_VAZIO, aporteTipo: "Mensal", aporteEfeito: "ReduzirPrazo", ...inicial } as AmortizacaoExtraValores,
  });
  useEffect(() => { form.reset({ ...form.getValues(), ...inicial }); }, [inicial, form]);

  const aoCalcular = (v: AmortizacaoExtraValores) =>
    calcular.mutate(montarAmortizacaoExtra(v), { onError: (e) => toast.error("Não foi possível calcular", { description: e.message }) });

  const r = calcular.data;
  const reduzirPrazo = form.watch("aporteEfeito") === "ReduzirPrazo";

  return (
    <div className="container mx-auto px-4 py-10 max-w-5xl">
      <PageHeader titulo="Amortização extra" descricao="Veja quanto você economiza em juros se pagar a mais, todo mês ou uma vez só." icone={<PiggyBank className="h-6 w-6" />}
        acoes={calcular.data && <AcoesExportacao onCsv={() => baixarCsv(nomeArquivo("amortizacao-extra"), linhasCronogramaComAportes(calcular.data!.comAportes.parcelas))} onImprimir={imprimir} />}
      />

      <Card className="shadow-md mb-10 no-print">
        <CardHeader>
          <CardTitle className="text-navy dark:text-foreground">Dados do financiamento e do aporte</CardTitle>
          <CardDescription>O aporte do mês abate o saldo depois de pagar a parcela daquele mês.</CardDescription>
        </CardHeader>
        <CardContent>
          <Form {...form}>
            <form onSubmit={form.handleSubmit(aoCalcular)} className="space-y-8" noValidate>
              <CamposFinanciamento form={form as unknown as import("react-hook-form").UseFormReturn<FinanciamentoValores>} comSistema comCustos={false} />

              <div className="space-y-5 rounded-lg border bg-muted/40 p-4">
                <h3 className="font-semibold">Aporte</h3>
                <FormField control={form.control} name="aporteTipo" render={({ field }) => (
                  <FormItem>
                    <FormLabel>Como você vai pagar a mais</FormLabel>
                    <FormControl>
                      <RadioGroup value={field.value} onValueChange={field.onChange} className="grid gap-3 sm:grid-cols-2">
                        {OPCOES_TIPO.map((o) => (
                          <label key={o.valor} className={cn("flex items-start gap-3 rounded-lg border bg-card p-4 cursor-pointer", field.value === o.valor ? "border-primary ring-1 ring-primary" : "hover:border-primary/50")}>
                            <RadioGroupItem value={o.valor} className="mt-0.5" data-testid={`radio-tipo-${o.valor.toLowerCase()}`} />
                            <span><span className="block font-medium">{o.titulo}</span><span className="block text-sm text-muted-foreground">{o.texto}</span></span>
                          </label>
                        ))}
                      </RadioGroup>
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )} />
                <div className="grid gap-5 md:grid-cols-2">
                  <FormField control={form.control} name="aporteValor" render={({ field }) => (
                    <FormItem><FormLabel>Valor do aporte</FormLabel><FormControl><CurrencyInput {...field} data-testid="input-aporte-valor" /></FormControl><FormMessage /></FormItem>
                  )} />
                  <FormField control={form.control} name="aporteMes" render={({ field }) => (
                    <FormItem><FormLabel>{form.watch("aporteTipo") === "Mensal" ? "Começa no mês" : "No mês"}</FormLabel>
                      <FormControl><IntegerInput {...field} sufixo="mês" max={420} data-testid="input-aporte-mes" /></FormControl>
                      <FormDescription>Entre 1 e o prazo do financiamento.</FormDescription><FormMessage /></FormItem>
                  )} />
                </div>
                <FormField control={form.control} name="aporteEfeito" render={({ field }) => (
                  <FormItem>
                    <FormLabel>O que o aporte deve fazer</FormLabel>
                    <FormControl>
                      <RadioGroup value={field.value} onValueChange={field.onChange} className="grid gap-3 sm:grid-cols-2">
                        {OPCOES_EFEITO.map((o) => (
                          <label key={o.valor} className={cn("flex items-start gap-3 rounded-lg border bg-card p-4 cursor-pointer", field.value === o.valor ? "border-primary ring-1 ring-primary" : "hover:border-primary/50")}>
                            <RadioGroupItem value={o.valor} className="mt-0.5" data-testid={`radio-efeito-${o.valor.toLowerCase()}`} />
                            <span><span className="block font-medium">{o.titulo}</span><span className="block text-sm text-muted-foreground">{o.texto}</span></span>
                          </label>
                        ))}
                      </RadioGroup>
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )} />
              </div>

              <Button type="submit" size="lg" disabled={calcular.isPending} data-testid="btn-calcular-aporte">
                {calcular.isPending && <Loader2 className="h-4 w-4 animate-spin" />}
                {calcular.isPending ? "Calculando..." : "Calcular economia"}
              </Button>
            </form>
          </Form>
        </CardContent>
      </Card>

      {calcular.isPending && <EsqueletoResultado />}

      {r && (
        <section className="space-y-8 animate-in fade-in duration-300" aria-live="polite" data-testid="resultado-aporte">
          <div className="rounded-xl bg-accent p-6 text-center space-y-1" data-testid="destaque-economia">
            <p className="text-lg text-accent-foreground">
              Você economiza <strong className="num text-2xl text-primary" data-testid="economia-juros">{formatCurrency(r.jurosEconomizados)}</strong> em juros
              {r.mesesEconomizados > 0 && <> e <strong className="num text-2xl text-primary" data-testid="economia-meses">{r.mesesEconomizados} {r.mesesEconomizados === 1 ? "mês" : "meses"}</strong></>}
            </p>
            {!reduzirPrazo && <p className="text-sm text-muted-foreground">{r.mesesEconomizados > 0 ? "A parcela é recalculada para o prazo restante; como os aportes continuam todo mês, o saldo zera um pouco antes do fim do prazo." : "O prazo continua o mesmo; o ganho vem de uma parcela menor e de menos juros."}</p>}
            {r.jurosEconomizados === 0 && <p className="text-sm text-muted-foreground">Com estes dados o aporte não muda o resultado (por exemplo, aporte no último mês).</p>}
          </div>

          <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
            <MetricCard rotulo="Novo prazo" valor={formatPrazo(r.novoPrazo)} dica={`Antes: ${r.original.parcelas.length} meses`} tom="primario" />
            <MetricCard rotulo="Total pago antes" valor={formatCurrency(r.totalPagoOriginal)} />
            <MetricCard rotulo="Total pago com aportes" valor={formatCurrency(r.totalPagoComAportes)} dica={`Inclui ${formatCurrency(r.comAportes.totalAportes)} em aportes`} />
            <MetricCard rotulo="Nova parcela inicial" valor={r.novaParcelaInicial === null ? "Não muda" : formatCurrency(r.novaParcelaInicial)} dica={r.novaParcelaInicial === null ? "A parcela original continua" : "Primeira parcela depois do aporte"} />
          </div>

          <section className="space-y-3" aria-label="Saldo devedor">
            <h2 className="text-lg font-semibold text-navy dark:text-foreground">Saldo devedor: original e com aportes</h2>
            <Card><CardContent className="pt-6"><SaldoComAportesChart original={r.original.parcelas} comAportes={r.comAportes} /></CardContent></Card>
          </section>

          <section className="space-y-3" aria-label="Cronograma com aportes">
            <h2 className="text-lg font-semibold text-navy dark:text-foreground">Cronograma com aportes</h2>
            <ParcelasAporteTable parcelas={r.comAportes.parcelas} />
          </section>
        </section>
      )}
    </div>
  );
}
