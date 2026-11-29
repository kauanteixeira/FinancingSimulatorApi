import { Link } from "wouter";
import { ShieldAlert } from "lucide-react";
import { useTitle } from "@/hooks/useTitle";
import { Button } from "@/components/ui/button";

export default function Forbidden() {
  useTitle("Acesso negado");
  return (
    <div className="container mx-auto px-4 py-24 max-w-md text-center space-y-4">
      <div className="mx-auto h-14 w-14 rounded-full bg-muted flex items-center justify-center text-muted-foreground" aria-hidden="true"><ShieldAlert className="h-7 w-7" /></div>
      <h1 className="text-2xl font-bold text-navy dark:text-foreground">Você não tem permissão para ver esta página</h1>
      <p className="text-muted-foreground">Seu perfil de acesso não permite abrir este conteúdo. Se você acha que isso é um engano, entre com outra conta.</p>
      <Link href="/"><Button>Voltar para a simulação</Button></Link>
    </div>
  );
}
