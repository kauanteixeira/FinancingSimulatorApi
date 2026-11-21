import { Link } from "wouter";
import { Calculator, LayoutGrid } from "lucide-react";
import { useHistorico } from "@/hooks/useApi";
import { useAuth } from "@/context/AuthContext";
import { useTitle } from "@/hooks/useTitle";
import { HistoryCard } from "@/components/HistoryCard";
import { EstadoErro, EstadoVazio } from "@/components/estados";
import { LoginInvite } from "@/components/LoginInvite";
import { LoadingSpinner } from "@/components/LoadingSpinner";
import { PageHeader } from "@/components/PageHeader";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";

export function History() {
  useTitle("Histórico");
  const { isAuthenticated, isLoading: carregandoSessao } = useAuth();

  return (
    <div className="container mx-auto px-4 py-10 max-w-5xl">
      <PageHeader
        titulo="Seu histórico"
        descricao="Consulte as simulações que você salvou."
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

  if (historico.isLoading) {
    return (
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6" aria-busy="true">
        {Array.from({ length: 3 }).map((_, i) => <Card key={i}><CardContent className="p-6 space-y-3"><Skeleton className="h-6 w-32" /><Skeleton className="h-4 w-full" /><Skeleton className="h-9 w-full" /></CardContent></Card>)}
      </div>
    );
  }
  if (historico.isError) return <EstadoErro mensagem={historico.error.message} aoTentarNovamente={() => historico.refetch()} />;
  if (!historico.data || historico.data.length === 0) {
    return (
      <EstadoVazio
        icone={<Calculator className="h-7 w-7" />}
        titulo="Você ainda não possui simulações salvas."
        texto="Faça uma simulação de financiamento e clique em salvar para que ela apareça aqui."
        acao={<Link href="/"><Button variant="outline">Ir para a simulação</Button></Link>}
      />
    );
  }
  return (
    <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
      {historico.data.map((item) => <HistoryCard key={item.id} item={item} />)}
    </div>
  );
}
