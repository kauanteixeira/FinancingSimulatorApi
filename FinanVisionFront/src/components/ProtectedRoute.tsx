import { ComponentType } from "react";
import { useAuth } from "@/context/AuthContext";
import { LoadingSpinner } from "@/components/LoadingSpinner";
import { LoginInvite } from "@/components/LoginInvite";

/** Páginas que exigem login mostram um convite para entrar (a navegação continua visível). */
export function ProtectedRoute<P extends object>({ component: Component, titulo, texto, ...rest }: {
  component: ComponentType<P>;
  titulo: string;
  texto: string;
} & P) {
  const { isAuthenticated, isLoading } = useAuth();

  if (isLoading) {
    return <LoadingSpinner />;
  }
  if (!isAuthenticated) {
    return (
      <div className="container mx-auto px-4 py-16">
        <LoginInvite titulo={titulo} texto={texto} />
      </div>
    );
  }
  return <Component {...(rest as unknown as P)} />;
}
