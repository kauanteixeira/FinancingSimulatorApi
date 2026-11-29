import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { toast } from "sonner";
import { Home as HomeIcon, Loader2, Sparkles } from "lucide-react";
import { useAnalisarPerfil, usePerfil, useReversa } from "@/hooks/useApi";
import { useAuth } from "@/context/AuthContext";
import { useTitle } from "@/hooks/useTitle";
import { PageHeader } from "@/components/PageHeader";
import { CurrencyInput, IntegerInput, PercentInput } from "@/components/inputs";
import { EsqueletoResultado } from "@/components/estados";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Form, FormControl, FormDescription, FormField, FormItem, FormLabel, FormMessage } from "@/components/ui/form";
import { formatCurrency, formatPrazo } from "@/lib/utils";
import { perfilParaFormulario, montarPerfil } from "@/lib/perfil";
import type { ResultadoReversa } from "@/types/api";

const schema = z.object({
  parcelaMaxima: z.number({ message: "Informe a parcela máxima" }).min(0.01, "A parcela deve ser de pelo menos R$ 0,01").max(10_000_000, "A parcela máxima é R$ 10.000.000,00"),
  taxaJuros: z.number({ message: "Informe a taxa mensal" }).min(0.01, "A taxa mínima é 0,01% ao mês").max(15, "A taxa máxima é 15% ao mês"),
  prazoMeses: z.number({ message: "Informe o prazo em meses" }).int("Informe meses inteiros").min(1, "O prazo mínimo é 1 mês").max(420, "O prazo máximo é 420 meses"),
  valorEntrada: z.number().min(0, "A entrada não pode ser negativa").max(100_000_000, "A entrada máxima é R$ 100.000.000,00").optional(),
});
type Valores = z.infer<typeof schema>;

function CartaoResultado({ nome, descricao, r }: { nome: string; descricao: string; r: ResultadoReversa }) {
  return (
    <Card data-testid={`reversa-${nome.toLowerCase()}`}>
      <CardHeader className="pb-3">
        <CardTitle className="text-xl text-navy dark:text-foreground">{nome}</CardTitle>
        <CardDescription>{descricao}</CardDescription>
      </CardHeader>
      <CardContent className="space-y-4">
        <div>
          <p className="text-sm text-muted-foreground">Imóvel de até</p>
          <p className="text-3xl font-bold num text-primary" data-testid={`imovel-maximo-${nome.toLowerCase()}`}>{formatCurrency(r.imovelMaximo)}</p>
          {r.limitadoAoTeto && <p className="text-xs text-warning dark:text-amber-400 mt-1">Limitado ao teto de R$ 100.000.000,00 do simulador.</p>}
        </div>
        <dl className="grid grid-cols-2 gap-x-4 gap-y-3 text-sm">
          <div><dt className="text-muted-foreground">Valor financiável</dt><dd className="font-semibold num">{formatCurrency(r.valorFinanciavel)}</dd></div>
          <div><dt className="text-muted-foreground">Primeira parcela</dt><dd className="font-semibold num">{formatCurrency(r.primeiraParcela)}</dd></div>
          <div className="col-span-2"><dt className="text-muted-foreground">Total de juros no prazo</dt><dd className="font-semibold num">{formatCurrency(r.totalJuros)}</dd></div>
        </dl>
      </CardContent>
    </Card>
  );
}

export function QuantoPossoComprar() {
  useTitle("Quanto posso comprar");
  const { isAuthenticated } = useAuth();
  const reversa = useReversa();
  const perfil = usePerfil(isAuthenticated);
  const analisar = useAnalisarPerfil();
  const [entradaUsada, setEntradaUsada] = useState(0);

  const form = useForm<Valores>({ resolver: zodResolver(schema), defaultValues: {} });
  const prazo = form.watch("prazoMeses");

  const usarParcelaRecomendada = () => {
    if (!perfil.data) return;
    analisar.mutate(montarPerfil(perfilParaFormulario(perfil.data)), {
      onSuccess: (a) => {
        form.setValue("parcelaMaxima", a.parcelaMaximaRecomendada, { shouldValidate: true });
        toast.success("Parcela preenchida", { description: `Sua parcela recomendada é ${formatCurrency(a.parcelaMaximaRecomendada)}.` });
      },
      onError: (e) => toast.error("Não foi possível usar o perfil", { description: e.message }),
    });
  };

  const aoCalcular = (v: Valores) => {
    setEntradaUsada(v.valorEntrada ?? 0);
    reversa.mutate({ parcelaMaxima: v.parcelaMaxima, taxaJuros: v.taxaJuros, prazoMeses: v.prazoMeses, valorEntrada: v.valorEntrada ?? 0 }, {
      onError: (e) => toast.error("Não foi possível calcular", { description: e.message }),
    });
  };

  return (
    <div className="container mx-auto px-4 py-10 max-w-5xl">
      <PageHeader titulo="Quanto posso comprar" descricao="Informe a parcela que cabe no seu bolso e veja o maior imóvel que ela financia, em SAC e em Price." icone={<HomeIcon className="h-6 w-6" />} />

      <Card className="shadow-md mb-10">
        <CardContent className="pt-6">
          <Form {...form}>
            <form onSubmit={form.handleSubmit(aoCalcular)} className="space-y-6" noValidate>
              <div className="grid gap-5 md:grid-cols-2">
                <FormField control={form.control} name="parcelaMaxima" render={({ field }) => (
                  <FormItem>
                    <FormLabel>Parcela máxima</FormLabel>
                    <FormControl><CurrencyInput {...field} data-testid="input-parcela-maxima" /></FormControl>
                    <FormDescription>No SAC, a primeira parcela é a maior; é ela que não pode passar deste valor.</FormDescription>
                    <FormMessage />
                  </FormItem>
                )} />
                <FormField control={form.control} name="valorEntrada" render={({ field }) => (
                  <FormItem>
                    <FormLabel>Entrada disponível (opcional)</FormLabel>
                    <FormControl><CurrencyInput {...field} data-testid="input-entrada" /></FormControl>
                    <FormDescription>Somada ao valor financiável para chegar ao imóvel.</FormDescription>
                    <FormMessage />
                  </FormItem>
                )} />
                <FormField control={form.control} name="taxaJuros" render={({ field }) => (
                  <FormItem>
                    <FormLabel>Taxa de juros</FormLabel>
                    <FormControl><PercentInput {...field} data-testid="input-taxa" /></FormControl>
                    <FormDescription>Percentual ao mês.</FormDescription>
                    <FormMessage />
                  </FormItem>
                )} />
                <FormField control={form.control} name="prazoMeses" render={({ field }) => (
                  <FormItem>
                    <FormLabel>Prazo</FormLabel>
                    <FormControl><IntegerInput {...field} sufixo="meses" max={9999} data-testid="input-prazo" /></FormControl>
                    <FormDescription>{prazo ? formatPrazo(prazo) : "De 1 a 420 meses."}</FormDescription>
                    <FormMessage />
                  </FormItem>
                )} />
              </div>

              {isAuthenticated && perfil.data && (
                <Alert className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                  <AlertDescription>Você tem um perfil salvo. Pode usar a parcela recomendada na análise de capacidade.</AlertDescription>
                  <Button type="button" variant="outline" size="sm" onClick={usarParcelaRecomendada} disabled={analisar.isPending} data-testid="btn-usar-parcela">
                    {analisar.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : <Sparkles className="h-4 w-4" />}
                    Usar minha parcela recomendada
                  </Button>
                </Alert>
              )}

              <Button type="submit" size="lg" disabled={reversa.isPending} data-testid="btn-calcular">
                {reversa.isPending && <Loader2 className="h-4 w-4 animate-spin" />}
                {reversa.isPending ? "Calculando..." : "Calcular imóvel máximo"}
              </Button>
            </form>
          </Form>
        </CardContent>
      </Card>

      {reversa.isPending && <EsqueletoResultado />}

      {reversa.data && (
        <section className="space-y-4 animate-in fade-in duration-300" aria-live="polite">
          <div className="grid gap-4 md:grid-cols-2">
            <CartaoResultado nome="SAC" descricao="Amortização constante: financia menos para a mesma parcela inicial." r={reversa.data.sac} />
            <CartaoResultado nome="Price" descricao="Parcela fixa: financia mais para a mesma parcela, com mais juros no total." r={reversa.data.price} />
          </div>
          <p className="text-sm text-muted-foreground">
            Cálculo com entrada de {formatCurrency(entradaUsada)}. Resultado educacional: não é aprovação de crédito e não considera a análise de renda do banco.
          </p>
        </section>
      )}
    </div>
  );
}
