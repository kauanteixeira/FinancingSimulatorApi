import { Link } from "wouter";
import { SearchX } from "lucide-react";
import { useTitle } from "@/hooks/useTitle";
import { Button } from "@/components/ui/button";

export default function NotFound() {
  useTitle("Página não encontrada");
  return (
    <div className="container mx-auto px-4 py-24 max-w-md text-center space-y-4">
      <div className="mx-auto h-14 w-14 rounded-full bg-muted flex items-center justify-center text-muted-foreground" aria-hidden="true"><SearchX className="h-7 w-7" /></div>
      <h1 className="text-2xl font-bold text-navy dark:text-foreground">Página não encontrada</h1>
      <p className="text-muted-foreground">O endereço que você tentou abrir não existe ou foi movido.</p>
      <Link href="/"><Button>Voltar para a simulação</Button></Link>
    </div>
  );
}
