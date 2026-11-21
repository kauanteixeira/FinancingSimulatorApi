import { useEffect } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2 } from "lucide-react";
import { Form, FormControl, FormDescription, FormField, FormItem, FormLabel, FormMessage } from "@/components/ui/form";
import { Button } from "@/components/ui/button";
import { Switch } from "@/components/ui/switch";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { CurrencyInput, IntegerInput, PercentInput } from "@/components/inputs";
import { useReferenciasCustos } from "@/hooks/useApi";
import { criarSchemaFinanciamento, FINANCIAMENTO_VAZIO, type FinanciamentoValores } from "@/lib/simulacao";
import { formatPrazo, cn } from "@/lib/utils";
import type { ReferenciasCustos } from "@/types/api";

interface Props {
  /** Mostra a escolha entre SAC e Price (na comparação os dois são calculados). */
  comSistema: boolean;
  onSubmit: (valores: FinanciamentoValores, referencias?: ReferenciasCustos) => void;
  isLoading: boolean;
  rotuloBotao: string;
  valoresIniciais?: Partial<FinanciamentoValores>;
}

const CAMPOS_CUSTOS = ["mipPercentualMensal", "dfiPercentualMensal", "taxaAdministracaoMensal", "itbiPercentual", "registroPercentual", "avaliacao"] as const;

export function FinanciamentoForm({ comSistema, onSubmit, isLoading, rotuloBotao, valoresIniciais }: Props) {
  const referencias = useReferenciasCustos();
  const form = useForm<FinanciamentoValores>({
    resolver: zodResolver(criarSchemaFinanciamento()),
    defaultValues: { ...FINANCIAMENTO_VAZIO, ...valoresIniciais },
  });

  const usarCustos = form.watch("usarCustos");
  const prazo = form.watch("prazoFinanciamento");

  // Ao ligar os custos, pré-preenche com a referência didática (só os campos ainda vazios).
  useEffect(() => {
    if (!usarCustos || !referencias.data) return;
    for (const campo of CAMPOS_CUSTOS) {
      if (form.getValues(campo) === undefined) form.setValue(campo, referencias.data[campo]);
    }
  }, [usarCustos, referencias.data, form]);

  return (
    <Form {...form}>
      <form onSubmit={form.handleSubmit((v) => onSubmit(v, referencias.data))} className="space-y-6" noValidate>
        <div className="grid gap-5 md:grid-cols-2">
          <FormField control={form.control} name="valorImovel" render={({ field }) => (
            <FormItem>
              <FormLabel>Valor do imóvel</FormLabel>
              <FormControl><CurrencyInput {...field} data-testid="input-valor-imovel" /></FormControl>
              <FormMessage />
            </FormItem>
          )} />
          <FormField control={form.control} name="valorEntrada" render={({ field }) => (
            <FormItem>
              <FormLabel>Valor da entrada</FormLabel>
              <FormControl><CurrencyInput {...field} data-testid="input-valor-entrada" /></FormControl>
              <FormMessage />
            </FormItem>
          )} />
          <FormField control={form.control} name="taxaJuros" render={({ field }) => (
            <FormItem>
              <FormLabel>Taxa de juros</FormLabel>
              <FormControl><PercentInput {...field} data-testid="input-taxa" /></FormControl>
              <FormDescription>Percentual ao mês. Exemplo: 0,9 para 0,9% ao mês.</FormDescription>
              <FormMessage />
            </FormItem>
          )} />
          <FormField control={form.control} name="prazoFinanciamento" render={({ field }) => (
            <FormItem>
              <FormLabel>Prazo</FormLabel>
              <FormControl><IntegerInput {...field} sufixo="meses" max={9999} data-testid="input-prazo" /></FormControl>
              <FormDescription>{prazo ? formatPrazo(prazo) : "De 1 a 420 meses."}</FormDescription>
              <FormMessage />
            </FormItem>
          )} />
        </div>

        {comSistema && (
          <FormField control={form.control} name="tipoFinanciamento" render={({ field }) => (
            <FormItem>
              <FormLabel>Sistema de amortização</FormLabel>
              <FormControl>
                <RadioGroup value={field.value} onValueChange={field.onChange} className="grid gap-3 sm:grid-cols-2">
                  {[
                    { valor: "SAC", titulo: "SAC", texto: "Parcelas decrescentes e menos juros no total." },
                    { valor: "PRICE", titulo: "Price", texto: "Parcelas fixas, começa com a parcela menor." },
                  ].map((o) => (
                    <label key={o.valor} className={cn(
                      "flex items-start gap-3 rounded-lg border bg-card p-4 cursor-pointer transition-colors",
                      field.value === o.valor ? "border-primary ring-1 ring-primary" : "hover:border-primary/50",
                    )}>
                      <RadioGroupItem value={o.valor} className="mt-0.5" data-testid={`radio-${o.valor.toLowerCase()}`} />
                      <span><span className="block font-medium">{o.titulo}</span><span className="block text-sm text-muted-foreground">{o.texto}</span></span>
                    </label>
                  ))}
                </RadioGroup>
              </FormControl>
              <FormMessage />
            </FormItem>
          )} />
        )}

        <div className="rounded-lg border bg-muted/40 p-4 space-y-4">
          <FormField control={form.control} name="usarCustos" render={({ field }) => (
            <FormItem className="flex items-start justify-between gap-4 space-y-0">
              <div className="space-y-1">
                <FormLabel className="text-base">Custos adicionais (parcela real e CET)</FormLabel>
                <FormDescription>Seguros, taxa de administração e custos iniciais para ver o custo real do financiamento.</FormDescription>
              </div>
              <FormControl><Switch checked={field.value} onCheckedChange={field.onChange} aria-label="Incluir custos adicionais" data-testid="switch-custos" /></FormControl>
            </FormItem>
          )} />

          {usarCustos && (
            <div className="space-y-4" data-testid="secao-custos">
              <p className="text-sm font-medium text-warning dark:text-amber-400" data-testid="rotulo-referencia">
                Valores de {referencias.data?.rotulo ?? "referência didática, confirme com seu banco"}.
              </p>
              <div className="grid gap-4 md:grid-cols-3">
                <FormField control={form.control} name="mipPercentualMensal" render={({ field }) => (
                  <FormItem><FormLabel>Seguro MIP</FormLabel>
                    <FormControl><PercentInput {...field} casas={4} /></FormControl>
                    <FormDescription>Sobre o saldo devedor, ao mês.</FormDescription><FormMessage /></FormItem>
                )} />
                <FormField control={form.control} name="dfiPercentualMensal" render={({ field }) => (
                  <FormItem><FormLabel>Seguro DFI</FormLabel>
                    <FormControl><PercentInput {...field} casas={4} /></FormControl>
                    <FormDescription>Sobre o valor do imóvel, ao mês.</FormDescription><FormMessage /></FormItem>
                )} />
                <FormField control={form.control} name="taxaAdministracaoMensal" render={({ field }) => (
                  <FormItem><FormLabel>Taxa de administração</FormLabel>
                    <FormControl><CurrencyInput {...field} /></FormControl>
                    <FormDescription>Valor fixo por mês.</FormDescription><FormMessage /></FormItem>
                )} />
                <FormField control={form.control} name="itbiPercentual" render={({ field }) => (
                  <FormItem><FormLabel>ITBI</FormLabel>
                    <FormControl><PercentInput {...field} sufixo="%" /></FormControl>
                    <FormDescription>Do valor do imóvel, pago uma vez.</FormDescription><FormMessage /></FormItem>
                )} />
                <FormField control={form.control} name="registroPercentual" render={({ field }) => (
                  <FormItem><FormLabel>Escritura e registro</FormLabel>
                    <FormControl><PercentInput {...field} sufixo="%" /></FormControl>
                    <FormDescription>Do valor do imóvel, pago uma vez.</FormDescription><FormMessage /></FormItem>
                )} />
                <FormField control={form.control} name="avaliacao" render={({ field }) => (
                  <FormItem><FormLabel>Avaliação do imóvel</FormLabel>
                    <FormControl><CurrencyInput {...field} /></FormControl>
                    <FormDescription>Valor fixo, pago uma vez.</FormDescription><FormMessage /></FormItem>
                )} />
              </div>
            </div>
          )}
        </div>

        <Button type="submit" size="lg" className="w-full sm:w-auto" disabled={isLoading} data-testid="btn-simular">
          {isLoading && <Loader2 className="h-4 w-4 animate-spin" />}
          {isLoading ? "Calculando..." : rotuloBotao}
        </Button>
      </form>
    </Form>
  );
}
