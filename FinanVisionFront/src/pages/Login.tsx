import { Link, useLocation } from "wouter";
import { z } from "zod";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation } from "@tanstack/react-query";
import { toast } from "sonner";
import { Loader2, ShieldCheck } from "lucide-react";
import { useAuth } from "@/context/AuthContext";
import { useTitle } from "@/hooks/useTitle";
import { api } from "@/services/api";
import { BrandMark } from "@/components/Brand";
import { Form, FormControl, FormField, FormItem, FormLabel, FormMessage } from "@/components/ui/form";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";

const loginSchema = z.object({
  email: z.string().min(1, "Informe o e-mail").email("E-mail inválido"),
  // Sem tamanho mínimo: contas antigas podem ter senhas mais curtas e precisam continuar entrando.
  senha: z.string().min(1, "Informe a senha"),
});
type LoginInput = z.infer<typeof loginSchema>;

export function Login() {
  useTitle("Entrar");
  const { login } = useAuth();
  const [, setLocation] = useLocation();
  const form = useForm<LoginInput>({ resolver: zodResolver(loginSchema), defaultValues: { email: "", senha: "" } });

  const entrar = useMutation({
    mutationFn: async (dados: LoginInput) => (await api.post<{ token: string }>("/api/Auth/login", dados)).data,
    onSuccess: (data) => {
      login(data.token);
      setLocation("/");
    },
    onError: (e) => toast.error("Não foi possível entrar", { description: e.message }),
  });

  return (
    <div className="min-h-[calc(100vh-14rem)] flex items-center justify-center p-4">
      <Card className="w-full max-w-md shadow-lg">
        <CardHeader className="space-y-3 text-center">
          <div className="flex justify-center"><BrandMark className="h-12 w-12" /></div>
          <CardTitle className="text-2xl text-navy dark:text-foreground">Bem-vindo de volta</CardTitle>
          <CardDescription>Entre para salvar simulações e analisar sua capacidade de pagamento.</CardDescription>
        </CardHeader>
        <CardContent>
          <Form {...form}>
            <form onSubmit={form.handleSubmit((d) => entrar.mutate(d))} className="space-y-4" noValidate>
              <FormField control={form.control} name="email" render={({ field }) => (
                <FormItem><FormLabel>E-mail</FormLabel><FormControl><Input type="email" autoComplete="email" placeholder="seu@email.com" data-testid="input-email" {...field} /></FormControl><FormMessage /></FormItem>
              )} />
              <FormField control={form.control} name="senha" render={({ field }) => (
                <FormItem><FormLabel>Senha</FormLabel><FormControl><Input type="password" autoComplete="current-password" placeholder="Sua senha" data-testid="input-senha" {...field} /></FormControl><FormMessage /></FormItem>
              )} />
              <Button type="submit" className="w-full" disabled={entrar.isPending} data-testid="button-login">
                {entrar.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : "Entrar"}
              </Button>
            </form>
          </Form>
          <p className="mt-4 flex items-center justify-center gap-1.5 text-xs text-muted-foreground"><ShieldCheck className="h-3.5 w-3.5" aria-hidden="true" />Seus dados protegidos: senha com hash e sessão por token.</p>
        </CardContent>
        <CardFooter className="flex justify-center border-t p-4">
          <p className="text-sm text-muted-foreground">
            Ainda não tem uma conta?{" "}
            <Link href="/cadastro" className="text-primary hover:underline font-medium" data-testid="link-register">Criar conta</Link>
          </p>
        </CardFooter>
      </Card>
    </div>
  );
}
