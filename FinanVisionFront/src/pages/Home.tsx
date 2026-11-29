import { useState } from "react";
import { Link } from "wouter";
import { toast } from "sonner";
import { BarChart3, Calculator, GitCompareArrows, Save, UserCheck } from "lucide-react";
import { useAuth } from "@/context/AuthContext";
import { useSalvarSimulacao, useSimular } from "@/hooks/useApi";
import { ApiError } from "@/services/api";
import { LimiteSimulacoesDialog } from "@/components/LimiteSimulacoesDialog";
import { useTitle } from "@/hooks/useTitle";
import { FinanciamentoForm } from "@/components/FinanciamentoForm";
import { ResultadoSimulacao } from "@/components/ResultadoSimulacao";
import { EsqueletoResultado } from "@/components/estados";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { montarSimulacao } from "@/lib/simulacao";
import type { SimulacaoRequest } from "@/types/api";

const PILARES = [
  { icone: Calculator, titulo: "Simula", texto: "Veja o cronograma completo em SAC ou Price, com parcela real e CET.", href: "/" },
  { icone: GitCompareArrows, titulo: "Compara", texto: "Os dois sistemas lado a lado: qual custa menos e qual começa mais leve.", href: "/comparar" },
  { icone: UserCheck, titulo: "Analisa seu perfil", texto: "Descubra a parcela que cabe no seu orçamento e se o financiamento é viável.", href: "/capacidade" },
];

export function Home() {
  useTitle("Simular financiamento");
  const { isAuthenticated } = useAuth();
  const simular = useSimular();
  const salvar = useSalvarSimulacao();
  const [ultima, setUltima] = useState<SimulacaoRequest | null>(null);
  const [mensagemLimite, setMensagemLimite] = useState<string | null>(null);

  const aoSimular = (valores: Parameters<typeof montarSimulacao>[0], referencias?: Parameters<typeof montarSimulacao>[1]) => {
    const dados = montarSimulacao(valores, referencias);
    setUltima(dados);
    simular.mutate(dados, {
      onError: (e) => toast.error("Não foi possível simular", { description: e.message }),
    });
  };

  const aoSalvar = () => {
    if (!ultima) return;
    salvar.mutate(ultima, {
      onSuccess: () => {
        setMensagemLimite(null);
        toast.success("Simulação salva", { description: "Ela já está no seu histórico." });
      },
      // 409: limite de simulações salvas. O diálogo explica e deixa o usuário excluir uma e tentar de novo.
      onError: (e) => (e instanceof ApiError && e.status === 409
        ? setMensagemLimite(e.message)
        : toast.error("Não foi possível salvar", { description: e.message })),
    });
  };

  return (
    <div>
      <section className="bg-navy text-navy-foreground no-print">
        <div className="container mx-auto px-4 py-12 md:py-16 grid gap-10 lg:grid-cols-5 items-center">
          <div className="lg:col-span-2 space-y-4">
            <p className="text-sm font-medium tracking-wide uppercase text-navy-muted">Simulador de financiamento imobiliário</p>
            <h1 className="text-3xl md:text-4xl font-bold leading-tight text-white">Decida com clareza antes de assinar um contrato de 30 anos.</h1>
            <p className="text-navy-muted max-w-md">Simule, compare SAC e Price e veja o custo real, incluindo seguros e taxas, com a explicação de cada número.</p>
          </div>
          <ul className="lg:col-span-3 grid gap-4 sm:grid-cols-3">
            {PILARES.map(({ icone: Icone, titulo, texto, href }) => (
              <li key={titulo}>
                <Link href={href} className="block h-full rounded-lg border border-white/12 bg-white/5 p-4 hover:bg-white/10 transition-colors">
                  <Icone className="h-5 w-5 text-white mb-3" aria-hidden="true" />
                  <p className="font-semibold text-white">{titulo}</p>
                  <p className="text-sm text-navy-muted mt-1">{texto}</p>
                </Link>
              </li>
            ))}
          </ul>
        </div>
      </section>

      <div className="container mx-auto px-4 py-10 max-w-5xl space-y-10">
        <Card className="shadow-md no-print">
          <CardHeader>
            <CardTitle className="text-navy dark:text-foreground">Nova simulação</CardTitle>
            <CardDescription>Preencha os dados do financiamento para gerar o cronograma de pagamento.</CardDescription>
          </CardHeader>
          <CardContent>
            <FinanciamentoForm comSistema isLoading={simular.isPending} rotuloBotao="Simular financiamento" onSubmit={aoSimular} />
          </CardContent>
        </Card>

        {simular.isPending && <EsqueletoResultado />}

        {simular.data && ultima && (
          <section className="space-y-6" id="resultado-simulacao" aria-live="polite">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 pb-4 border-b">
              <div>
                <h2 className="text-2xl font-bold text-navy dark:text-foreground">Resultado da simulação</h2>
                <p className="text-muted-foreground">Sistema {ultima.tipoFinanciamento === "SAC" ? "SAC" : "Price"}</p>
              </div>
              {isAuthenticated ? (
                <Button onClick={aoSalvar} disabled={salvar.isPending} data-testid="btn-salvar" className="no-print">
                  <Save className="h-4 w-4" />
                  {salvar.isPending ? "Salvando..." : "Salvar simulação"}
                </Button>
              ) : (
                <p className="text-sm bg-muted rounded-lg px-4 py-3 no-print">
                  <Link href="/login" className="text-primary font-medium hover:underline">Entre</Link> ou{" "}
                  <Link href="/cadastro" className="text-primary font-medium hover:underline">crie uma conta</Link> para salvar esta simulação.
                </p>
              )}
            </div>
            <ResultadoSimulacao resultado={simular.data} />
            <p className="text-sm text-muted-foreground no-print">
              Quer ver quanto economizaria pagando a mais?{" "}
              <Link
                href={`/amortizacao-extra?valorImovel=${ultima.valorImovel}&valorEntrada=${ultima.valorEntrada}&taxaJuros=${ultima.taxaJuros}&prazoFinanciamento=${ultima.prazoFinanciamento}&sistema=${ultima.tipoFinanciamento}`}
                className="text-primary font-medium hover:underline"
                data-testid="link-amortizacao-extra"
              >
                Simular amortização extra com estes dados
              </Link>
            </p>
          </section>
        )}

        <LimiteSimulacoesDialog
          aberto={mensagemLimite !== null}
          mensagem={mensagemLimite ?? ""}
          onFechar={() => setMensagemLimite(null)}
          onTentarNovamente={aoSalvar}
          tentando={salvar.isPending}
        />

        {!simular.data && !simular.isPending && (
          <aside className="flex items-start gap-3 text-sm text-muted-foreground no-print">
            <BarChart3 className="h-5 w-5 shrink-0 mt-0.5" aria-hidden="true" />
            <p>O SAC amortiza o mesmo valor todo mês, então a parcela cai ao longo do tempo. O Price mantém a parcela fixa e cobra mais juros no total. Use a aba Comparar para ver a diferença em números.</p>
          </aside>
        )}
      </div>
    </div>
  );
}
