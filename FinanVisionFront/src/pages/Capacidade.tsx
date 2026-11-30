import { useEffect, useRef, useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { toast } from "sonner";
import { ArrowLeft, ArrowRight, Loader2, Pencil, Save, ShieldCheck, Trash2, UserCheck } from "lucide-react";
import { useAnalisarPerfil, useExcluirPerfil, usePerfil, useSalvarPerfil } from "@/hooks/useApi";
import { useTitle } from "@/hooks/useTitle";
import { useAuth } from "@/context/AuthContext";
import { LoginInvite } from "@/components/LoginInvite";
import { PageHeader } from "@/components/PageHeader";
import { ResultadoCapacidade } from "@/components/ResultadoCapacidade";
import { CurrencyInput, IntegerInput, PercentInput } from "@/components/inputs";
import { LoadingSpinner } from "@/components/LoadingSpinner";
import { Alert, AlertDescription, AlertTitle } from "@/components/ui/alert";
import { AlertDialog, AlertDialogAction, AlertDialogCancel, AlertDialogContent, AlertDialogDescription, AlertDialogFooter, AlertDialogHeader, AlertDialogTitle } from "@/components/ui/alert-dialog";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Form, FormControl, FormDescription, FormField, FormItem, FormLabel, FormMessage } from "@/components/ui/form";
import { Switch } from "@/components/ui/switch";
import { montarPerfil, PASSOS, PERFIL_VAZIO, perfilParaFormulario, perfilSchema, type PerfilValores } from "@/lib/perfil";
import { cn, formatDate, formatPrazo } from "@/lib/utils";
import type { AnalisePerfil } from "@/types/api";

export function Capacidade() {
  useTitle("Capacidade de pagamento");
  const { isAuthenticated, isLoading: carregandoSessao } = useAuth();

  return (
    <div className="container mx-auto px-4 py-10 max-w-4xl">
      <PageHeader
        titulo="Capacidade de pagamento"
        descricao="Descubra quanto de parcela cabe no seu orçamento e se o financiamento que você quer é viável."
        icone={<UserCheck className="h-6 w-6" />}
      />
      {carregandoSessao ? <LoadingSpinner /> : isAuthenticated ? <Conteudo /> : (
        <LoginInvite titulo="Entre para analisar sua capacidade" texto="Esta análise usa dados financeiros pessoais, por isso exige uma conta. Você pode analisar sem salvar nada e apagar tudo quando quiser." />
      )}
    </div>
  );
}

function Conteudo() {
  const perfil = usePerfil();
  const analisar = useAnalisarPerfil();
  const salvar = useSalvarPerfil();
  const excluir = useExcluirPerfil();

  const [passo, setPasso] = useState(0);
  const [analise, setAnalise] = useState<AnalisePerfil | null>(null);
  const [confirmarExclusao, setConfirmarExclusao] = useState(false);
  const preenchido = useRef(false);

  const form = useForm<PerfilValores>({ resolver: zodResolver(perfilSchema), defaultValues: PERFIL_VAZIO });
  const avaliarObjetivo = form.watch("avaliarObjetivo");
  const ultimo = PASSOS.length - 1;

  // Ao abrir, se existir perfil salvo, pré-preenche o formulário (uma vez só).
  useEffect(() => {
    if (perfil.data && !preenchido.current) {
      preenchido.current = true;
      form.reset(perfilParaFormulario(perfil.data));
    }
  }, [perfil.data, form]);

  const proximo = async () => {
    if (await form.trigger([...PASSOS[passo].campos])) setPasso((p) => Math.min(ultimo, p + 1));
  };

  const aoAnalisar = (valores: PerfilValores) => {
    analisar.mutate(montarPerfil(valores), {
      onSuccess: (resultado) => setAnalise(resultado),
      onError: (e) => toast.error("Não foi possível analisar", { description: e.message }),
    });
  };

  const aoSalvar = () => {
    salvar.mutate(montarPerfil(form.getValues()), {
      onSuccess: () => toast.success("Perfil salvo", { description: "Ele será preenchido automaticamente na próxima vez." }),
      onError: (e) => toast.error("Não foi possível salvar o perfil", { description: e.message }),
    });
  };

  const aoApagar = () => {
    excluir.mutate(undefined, {
      onSuccess: () => {
        toast.success("Perfil apagado", { description: "Seus dados financeiros salvos foram removidos." });
        preenchido.current = false;
        form.reset(PERFIL_VAZIO);
        setAnalise(null);
        setPasso(0);
      },
      onError: (e) => toast.error("Não foi possível apagar", { description: e.message }),
      onSettled: () => setConfirmarExclusao(false),
    });
  };

  if (perfil.isLoading) return <LoadingSpinner />;

  return (
    <div className="space-y-8">
      <Alert data-testid="aviso-privacidade" className="no-print">
        <ShieldCheck className="h-4 w-4" aria-hidden="true" />
        <AlertTitle>Seus dados financeiros são sensíveis</AlertTitle>
        <AlertDescription>
          Usamos estes valores só para esta análise e para o perfil que você escolher salvar. Não pedimos idade, não registramos os valores em logs e você pode apagar o perfil a qualquer momento.
          {perfil.data && <> Perfil salvo em {formatDate(perfil.data.dataAtualizacao)}.</>}
        </AlertDescription>
      </Alert>

      {analise ? (
        <>
          <ResultadoCapacidade analise={analise} />
          <div className="flex flex-wrap gap-3 no-print">
            <Button onClick={aoSalvar} disabled={salvar.isPending} data-testid="btn-salvar-perfil">
              {salvar.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : <Save className="h-4 w-4" />}
              {perfil.data ? "Atualizar meu perfil" : "Salvar meu perfil"}
            </Button>
            <Button variant="outline" onClick={() => { setAnalise(null); setPasso(0); }} data-testid="btn-editar-perfil">
              <Pencil className="h-4 w-4" />
              Editar
            </Button>
            {perfil.data && (
              <Button variant="outline" onClick={() => setConfirmarExclusao(true)} className="text-destructive hover:text-destructive" data-testid="btn-apagar-perfil">
                <Trash2 className="h-4 w-4" />
                Apagar perfil
              </Button>
            )}
          </div>
        </>
      ) : (
        <Card className="shadow-md">
          <CardContent className="pt-6 space-y-8">
            <ol className="flex flex-wrap gap-2" aria-label="Etapas">
              {PASSOS.map((p, i) => (
                <li key={p.titulo} aria-current={i === passo ? "step" : undefined}
                  className={cn("flex items-center gap-2 rounded-full border px-3 py-1.5 text-sm",
                    i === passo ? "bg-primary text-primary-foreground border-primary" : i < passo ? "bg-accent text-accent-foreground" : "text-muted-foreground")}>
                  <span className="font-bold num">{i + 1}</span>
                  <span className={cn(i !== passo && "hidden sm:inline")}>{p.titulo}</span>
                </li>
              ))}
            </ol>

            <Form {...form}>
              <form
                onSubmit={form.handleSubmit(aoAnalisar)}
                // Enter num campo das etapas anteriores avança de etapa; só a última envia.
                onKeyDown={(e) => {
                  if (e.key === "Enter" && passo < ultimo && e.target instanceof HTMLInputElement) {
                    e.preventDefault();
                    void proximo();
                  }
                }}
                className="space-y-6"
                noValidate
              >
                {passo === 0 && (
                  <div className="grid gap-5 md:grid-cols-2">
                    <FormField control={form.control} name="rendaBruta" render={({ field }) => (
                      <FormItem><FormLabel>Renda bruta mensal</FormLabel><FormControl><CurrencyInput {...field} data-testid="input-renda-bruta" /></FormControl><FormDescription>Antes dos descontos.</FormDescription><FormMessage /></FormItem>
                    )} />
                    <FormField control={form.control} name="rendaLiquida" render={({ field }) => (
                      <FormItem><FormLabel>Renda líquida mensal</FormLabel><FormControl><CurrencyInput {...field} data-testid="input-renda-liquida" /></FormControl><FormDescription>O que cai na conta, depois dos descontos.</FormDescription><FormMessage /></FormItem>
                    )} />
                    <FormField control={form.control} name="rendaAdicional" render={({ field }) => (
                      <FormItem className="md:col-span-2"><FormLabel>Renda adicional (opcional)</FormLabel><FormControl><CurrencyInput {...field} /></FormControl><FormDescription>Cônjuge ou familiar que vai compor a renda do financiamento.</FormDescription><FormMessage /></FormItem>
                    )} />
                  </div>
                )}

                {passo === 1 && (
                  <div className="grid gap-5 md:grid-cols-2">
                    <FormField control={form.control} name="despesasFixas" render={({ field }) => (
                      <FormItem><FormLabel>Despesas fixas mensais</FormLabel><FormControl><CurrencyInput {...field} data-testid="input-despesas" /></FormControl><FormDescription>Moradia, contas, alimentação, transporte e outras que se repetem todo mês.</FormDescription><FormMessage /></FormItem>
                    )} />
                    <FormField control={form.control} name="parcelasDividas" render={({ field }) => (
                      <FormItem><FormLabel>Parcelas de dívidas por mês</FormLabel><FormControl><CurrencyInput {...field} data-testid="input-dividas" /></FormControl><FormDescription>Cartão parcelado, empréstimos e financiamentos atuais. Informe R$ 0,00 se não houver.</FormDescription><FormMessage /></FormItem>
                    )} />
                  </div>
                )}

                {passo === 2 && (
                  <div className="grid gap-5 md:grid-cols-2">
                    <FormField control={form.control} name="tempoServicoMeses" render={({ field }) => (
                      <FormItem><FormLabel>Tempo no emprego atual</FormLabel><FormControl><IntegerInput {...field} sufixo="meses" max={600} data-testid="input-tempo-servico" /></FormControl><FormDescription>{field.value ? formatPrazo(field.value) : "Em meses."}</FormDescription><FormMessage /></FormItem>
                    )} />
                    <FormField control={form.control} name="tempoRegistroMeses" render={({ field }) => (
                      <FormItem><FormLabel>Tempo total de carteira assinada</FormLabel><FormControl><IntegerInput {...field} sufixo="meses" max={600} data-testid="input-tempo-registro" /></FormControl><FormDescription>{field.value ? formatPrazo(field.value) : "Somando todos os empregos registrados."}</FormDescription><FormMessage /></FormItem>
                    )} />
                    <FormField control={form.control} name="reservaFinanceira" render={({ field }) => (
                      <FormItem className="md:col-span-2"><FormLabel>Reserva financeira ou FGTS (opcional)</FormLabel><FormControl><CurrencyInput {...field} data-testid="input-reserva" /></FormControl><FormDescription>Quanto você tem guardado e poderia usar.</FormDescription><FormMessage /></FormItem>
                    )} />
                  </div>
                )}

                {passo === 3 && (
                  <div className="space-y-5">
                    <FormField control={form.control} name="avaliarObjetivo" render={({ field }) => (
                      <FormItem className="flex items-start justify-between gap-4 space-y-0 rounded-lg border bg-muted/40 p-4">
                        <div className="space-y-1"><FormLabel className="text-base">Quero avaliar um financiamento</FormLabel><FormDescription>Compara SAC e Price com a parcela que cabe no seu orçamento.</FormDescription></div>
                        <FormControl><Switch checked={field.value} onCheckedChange={field.onChange} aria-label="Avaliar um financiamento" data-testid="switch-objetivo" /></FormControl>
                      </FormItem>
                    )} />
                    {avaliarObjetivo && (
                      <div className="grid gap-5 md:grid-cols-2">
                        <FormField control={form.control} name="objValorImovel" render={({ field }) => (<FormItem><FormLabel>Valor do imóvel</FormLabel><FormControl><CurrencyInput {...field} data-testid="input-obj-imovel" /></FormControl><FormMessage /></FormItem>)} />
                        <FormField control={form.control} name="objValorEntrada" render={({ field }) => (<FormItem><FormLabel>Valor da entrada</FormLabel><FormControl><CurrencyInput {...field} data-testid="input-obj-entrada" /></FormControl><FormMessage /></FormItem>)} />
                        <FormField control={form.control} name="objTaxaJuros" render={({ field }) => (<FormItem><FormLabel>Taxa de juros</FormLabel><FormControl><PercentInput {...field} data-testid="input-obj-taxa" /></FormControl><FormDescription>Percentual ao mês.</FormDescription><FormMessage /></FormItem>)} />
                        <FormField control={form.control} name="objPrazoMeses" render={({ field }) => (<FormItem><FormLabel>Prazo</FormLabel><FormControl><IntegerInput {...field} sufixo="meses" max={9999} data-testid="input-obj-prazo" /></FormControl><FormDescription>{field.value ? formatPrazo(field.value) : "De 1 a 420 meses."}</FormDescription><FormMessage /></FormItem>)} />
                      </div>
                    )}
                  </div>
                )}

                <div className="flex items-center justify-between pt-2">
                  <Button type="button" variant="outline" onClick={() => setPasso((p) => Math.max(0, p - 1))} disabled={passo === 0}>
                    <ArrowLeft className="h-4 w-4" /> Voltar
                  </Button>
                  {/* Keys distintas: sem elas o React reaproveita o <button> e só troca o type durante o clique em "Próximo", que acabava enviando o formulário. */}
                  {passo < ultimo ? (
                    <Button key="proximo" type="button" onClick={proximo} data-testid="btn-proximo">Próximo <ArrowRight className="h-4 w-4" /></Button>
                  ) : (
                    <Button key="analisar" type="submit" disabled={analisar.isPending} data-testid="btn-analisar">
                      {analisar.isPending && <Loader2 className="h-4 w-4 animate-spin" />}
                      {analisar.isPending ? "Analisando..." : "Analisar minha capacidade"}
                    </Button>
                  )}
                </div>
              </form>
            </Form>
          </CardContent>
        </Card>
      )}

      <AlertDialog open={confirmarExclusao} onOpenChange={setConfirmarExclusao}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Apagar o perfil salvo?</AlertDialogTitle>
            <AlertDialogDescription>Seus dados financeiros salvos serão removidos de forma definitiva. Você poderá fazer uma nova análise quando quiser.</AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Cancelar</AlertDialogCancel>
            <AlertDialogAction onClick={aoApagar} data-testid="confirmar-apagar-perfil">Apagar perfil</AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
}
