import { Link, useLocation } from "wouter";
import { z } from "zod";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation } from "@tanstack/react-query";
import { toast } from "sonner";
import { Check, Circle, Loader2 } from "lucide-react";
import { useTitle } from "@/hooks/useTitle";
import { api } from "@/services/api";
import { BrandMark } from "@/components/Brand";
import { Form, FormControl, FormField, FormItem, FormLabel, FormMessage } from "@/components/ui/form";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import { cn } from "@/lib/utils";

// Mesma política da API: 8 a 72 bytes, com maiúscula, minúscula, número e caractere especial.
const REGRAS_SENHA = [
  { chave: "tamanho", texto: "De 8 a 72 caracteres", ok: (s: string) => s.length >= 8 && new TextEncoder().encode(s).length <= 72 },
  { chave: "maiuscula", texto: "Uma letra maiúscula", ok: (s: string) => /\p{Lu}/u.test(s) },
  { chave: "minuscula", texto: "Uma letra minúscula", ok: (s: string) => /\p{Ll}/u.test(s) },
  { chave: "numero", texto: "Um número", ok: (s: string) => /\d/.test(s) },
  { chave: "especial", texto: "Um caractere especial (por exemplo ! @ # $ %)", ok: (s: string) => /[^\p{L}\p{N}]/u.test(s) },
];

const registerSchema = z.object({
  nome: z.string().min(3, "O nome deve ter no mínimo 3 caracteres").max(100, "O nome pode ter no máximo 100 caracteres"),
  email: z.string().min(1, "Informe o e-mail").email("E-mail inválido").max(254, "O e-mail pode ter no máximo 254 caracteres"),
  senha: z.string().min(1, "Informe a senha").refine((s) => REGRAS_SENHA.every((r) => r.ok(s)), "A senha ainda não atende a todas as regras abaixo"),
});
type RegisterInput = z.infer<typeof registerSchema>;

export function Register() {
  useTitle("Criar conta");
  const [, setLocation] = useLocation();
  const form = useForm<RegisterInput>({ resolver: zodResolver(registerSchema), defaultValues: { nome: "", email: "", senha: "" }, mode: "onChange" });
  const senha = form.watch("senha");

  const cadastrar = useMutation({
    mutationFn: async (dados: RegisterInput) => api.post("/api/Usuarios", dados),
    onSuccess: () => {
      toast.success("Conta criada com sucesso", { description: "Faça login para continuar." });
      setLocation("/login");
    },
    // 409 (e-mail já cadastrado), 429 e erros de validação chegam com a mensagem da API.
    onError: (e) => toast.error("Não foi possível criar a conta", { description: e.message }),
  });

  return (
    <div className="min-h-[calc(100vh-14rem)] flex items-center justify-center p-4">
      <Card className="w-full max-w-md shadow-lg">
        <CardHeader className="space-y-3 text-center">
          <div className="flex justify-center"><BrandMark className="h-12 w-12" /></div>
          <CardTitle className="text-2xl text-navy dark:text-foreground">Crie sua conta</CardTitle>
          <CardDescription>Salve simulações e acompanhe seu histórico.</CardDescription>
        </CardHeader>
        <CardContent>
          <Form {...form}>
            <form onSubmit={form.handleSubmit((d) => cadastrar.mutate(d))} className="space-y-4" noValidate>
              <FormField control={form.control} name="nome" render={({ field }) => (
                <FormItem><FormLabel>Nome</FormLabel><FormControl><Input autoComplete="name" placeholder="Seu nome" data-testid="input-nome" {...field} /></FormControl><FormMessage /></FormItem>
              )} />
              <FormField control={form.control} name="email" render={({ field }) => (
                <FormItem><FormLabel>E-mail</FormLabel><FormControl><Input type="email" autoComplete="email" placeholder="seu@email.com" data-testid="input-email" {...field} /></FormControl><FormMessage /></FormItem>
              )} />
              <FormField control={form.control} name="senha" render={({ field }) => (
                <FormItem>
                  <FormLabel>Senha</FormLabel>
                  <FormControl><Input type="password" autoComplete="new-password" placeholder="Crie uma senha forte" data-testid="input-senha" {...field} /></FormControl>
                  <ul className="space-y-1 pt-1" aria-label="Regras da senha" data-testid="regras-senha">
                    {REGRAS_SENHA.map((r) => {
                      const ok = r.ok(senha ?? "");
                      return (
                        <li key={r.chave} className={cn("flex items-center gap-2 text-xs", ok ? "text-success dark:text-green-400" : "text-muted-foreground")}>
                          {ok ? <Check className="h-3.5 w-3.5" aria-hidden="true" /> : <Circle className="h-3.5 w-3.5" aria-hidden="true" />}
                          <span>{r.texto}</span>
                          <span className="sr-only">{ok ? "atendida" : "pendente"}</span>
                        </li>
                      );
                    })}
                  </ul>
                  <FormMessage />
                </FormItem>
              )} />
              <Button type="submit" className="w-full" disabled={cadastrar.isPending} data-testid="button-register">
                {cadastrar.isPending ? <Loader2 className="h-4 w-4 animate-spin" /> : "Criar conta"}
              </Button>
            </form>
          </Form>
        </CardContent>
        <CardFooter className="flex justify-center border-t p-4">
          <p className="text-sm text-muted-foreground">
            Já tem uma conta?{" "}
            <Link href="/login" className="text-primary hover:underline font-medium" data-testid="link-login">Entrar</Link>
          </p>
        </CardFooter>
      </Card>
    </div>
  );
}
