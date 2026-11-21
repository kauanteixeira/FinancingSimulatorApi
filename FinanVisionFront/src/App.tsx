import { lazy, Suspense } from "react";
import { Switch, Route, Router as WouterRouter } from "wouter";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { ThemeProvider } from "next-themes";
import { Toaster } from "@/components/ui/sonner";
import { TooltipProvider } from "@/components/ui/tooltip";
import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";
import { PrintHeader } from "@/components/PrintHeader";
import { LoadingSpinner } from "@/components/LoadingSpinner";
import { ApiError } from "@/services/api";
import { AuthProvider } from "@/context/AuthContext";


// Todas as páginas são carregadas sob demanda: o recharts e o zod só baixam quando a página precisa deles.
const Home = lazy(() => import("@/pages/Home").then((m) => ({ default: m.Home })));
const Login = lazy(() => import("@/pages/Login").then((m) => ({ default: m.Login })));
const Register = lazy(() => import("@/pages/Register").then((m) => ({ default: m.Register })));
const NotFound = lazy(() => import("@/pages/not-found"));
const Forbidden = lazy(() => import("@/pages/Forbidden"));
const Comparar = lazy(() => import("@/pages/Comparar").then((m) => ({ default: m.Comparar })));
const Capacidade = lazy(() => import("@/pages/Capacidade").then((m) => ({ default: m.Capacidade })));
const QuantoPossoComprar = lazy(() => import("@/pages/QuantoPossoComprar").then((m) => ({ default: m.QuantoPossoComprar })));
const AmortizacaoExtra = lazy(() => import("@/pages/AmortizacaoExtra").then((m) => ({ default: m.AmortizacaoExtra })));
const History = lazy(() => import("@/pages/History").then((m) => ({ default: m.History })));
const SimulationDetail = lazy(() => import("@/pages/SimulationDetail").then((m) => ({ default: m.SimulationDetail })));

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      // Erros da API (4xx e 5xx com mensagem) não se resolvem repetindo; só falha de rede tenta de novo.
      retry: (tentativas, erro) => !(erro instanceof ApiError && erro.status !== 0) && tentativas < 1,
      refetchOnWindowFocus: false,
    },
  },
});

function Router() {
  return (
    <div className="min-h-screen flex flex-col bg-background">
      <a href="#conteudo" className="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-50 focus:bg-card focus:px-3 focus:py-2 focus:rounded-md focus:shadow-lg">Pular para o conteúdo</a>
      <Navbar />
      <main id="conteudo" className="flex-1">
        <PrintHeader />
        <Suspense fallback={<LoadingSpinner />}>
          <Switch>
            <Route path="/" component={Home} />
            <Route path="/comparar" component={Comparar} />
            <Route path="/capacidade" component={Capacidade} />
            <Route path="/quanto-posso-comprar" component={QuantoPossoComprar} />
            <Route path="/amortizacao-extra" component={AmortizacaoExtra} />
            <Route path="/historico" component={History} />
            <Route path="/simulacao/:id">{(params) => <SimulationDetail id={params.id} />}</Route>
            <Route path="/login" component={Login} />
            <Route path="/cadastro" component={Register} />
            <Route path="/acesso-negado" component={Forbidden} />
            <Route component={NotFound} />
          </Switch>
        </Suspense>
      </main>
      <Footer />
    </div>
  );
}

function App() {
  return (
    <ThemeProvider attribute="class" defaultTheme="system" enableSystem disableTransitionOnChange>
      <QueryClientProvider client={queryClient}>
        <AuthProvider>
          <TooltipProvider>
            <WouterRouter base={import.meta.env.BASE_URL.replace(/\/$/, "")}>
              <Router />
            </WouterRouter>
            <Toaster />
          </TooltipProvider>
        </AuthProvider>
      </QueryClientProvider>
    </ThemeProvider>
  );
}

export default App;
