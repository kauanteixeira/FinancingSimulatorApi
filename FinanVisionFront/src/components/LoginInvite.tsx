import { Link } from "wouter";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { LockKeyhole } from "lucide-react";

/** Convite para entrar. Aparece no lugar do conteúdo que exige login, sem esconder o resto do site. */
export function LoginInvite({ titulo, texto }: { titulo: string; texto: string }) {
  return (
    <Card className="max-w-xl mx-auto" data-testid="login-invite">
      <CardContent className="py-10 text-center space-y-4">
        <div className="mx-auto h-12 w-12 rounded-full bg-accent text-primary flex items-center justify-center" aria-hidden="true">
          <LockKeyhole className="h-6 w-6" />
        </div>
        <h2 className="text-xl font-semibold text-navy dark:text-foreground">{titulo}</h2>
        <p className="text-muted-foreground">{texto}</p>
        <div className="flex flex-col sm:flex-row gap-2 justify-center pt-2">
          <Link href="/login"><Button className="w-full sm:w-auto">Entrar</Button></Link>
          <Link href="/cadastro"><Button variant="outline" className="w-full sm:w-auto">Criar conta gratuita</Button></Link>
        </div>
      </CardContent>
    </Card>
  );
}
