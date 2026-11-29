import { ReactNode } from "react";
import { AlertCircle, Inbox } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { Card, CardContent } from "@/components/ui/card";
import { cn } from "@/lib/utils";

/** Estado de erro com a mensagem vinda da API. */
export function EstadoErro({ mensagem, aoTentarNovamente, className }: { mensagem: string; aoTentarNovamente?: () => void; className?: string }) {
  return (
    <div role="alert" className={cn("rounded-lg border border-destructive/30 bg-destructive/5 p-6 text-center space-y-3", className)}>
      <AlertCircle className="h-8 w-8 text-destructive mx-auto" aria-hidden="true" />
      <p className="text-foreground">{mensagem}</p>
      {aoTentarNovamente && <Button variant="outline" size="sm" onClick={aoTentarNovamente}>Tentar novamente</Button>}
    </div>
  );
}

export function EstadoVazio({ titulo, texto, acao, icone }: { titulo: string; texto: string; acao?: ReactNode; icone?: ReactNode }) {
  return (
    <div className="rounded-lg border border-dashed p-12 text-center space-y-3 bg-card">
      <div className="mx-auto h-14 w-14 rounded-full bg-muted flex items-center justify-center text-muted-foreground" aria-hidden="true">
        {icone ?? <Inbox className="h-7 w-7" />}
      </div>
      <h3 className="text-lg font-semibold">{titulo}</h3>
      <p className="text-muted-foreground max-w-md mx-auto">{texto}</p>
      {acao}
    </div>
  );
}

/** Esqueleto de carregamento para blocos de resultado (cartões e tabela). */
export function EsqueletoResultado() {
  return (
    <div className="space-y-6" aria-busy="true" aria-label="Carregando resultado">
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
        {Array.from({ length: 4 }).map((_, i) => (
          <Card key={i}><CardContent className="p-5 space-y-3"><Skeleton className="h-4 w-24" /><Skeleton className="h-8 w-32" /></CardContent></Card>
        ))}
      </div>
      <Skeleton className="h-64 w-full" />
    </div>
  );
}
