import { useState } from "react";
import { Link, useLocation } from "wouter";
import { useAuth } from "@/context/AuthContext";
import { Button } from "@/components/ui/button";
import { Sheet, SheetContent, SheetTitle, SheetTrigger } from "@/components/ui/sheet";
import { BrandMark, BrandName } from "@/components/Brand";
import { ThemeToggle } from "@/components/ThemeToggle";
import { cn } from "@/lib/utils";
import { LogIn, LogOut, Menu, UserPlus } from "lucide-react";

const ITENS = [
  { href: "/", rotulo: "Simular", testid: "nav-home" },
  { href: "/comparar", rotulo: "Comparar", testid: "nav-comparar" },
  { href: "/capacidade", rotulo: "Capacidade de pagamento", testid: "nav-capacidade" },
  { href: "/quanto-posso-comprar", rotulo: "Quanto posso comprar", testid: "nav-reversa" },
  { href: "/historico", rotulo: "Histórico", testid: "nav-history" },
];

export function Navbar() {
  const { isAuthenticated, user, logout } = useAuth();
  const [location] = useLocation();
  const [aberto, setAberto] = useState(false);

  const ativo = (href: string) => (href === "/" ? location === "/" : location.startsWith(href));

  return (
    <header className="no-print bg-navy text-navy-foreground border-b border-white/10 sticky top-0 z-40">
      <div className="container mx-auto px-4 h-16 flex items-center justify-between gap-4">
        <Link href="/" className="flex items-center gap-2.5 shrink-0" data-testid="nav-logo">
          <BrandMark />
          <BrandName />
        </Link>

        <nav className="hidden lg:flex items-center gap-1" aria-label="Navegação principal">
          {ITENS.map((item) => (
            <Link
              key={item.href}
              href={item.href}
              data-testid={item.testid}
              aria-current={ativo(item.href) ? "page" : undefined}
              className={cn(
                "px-3 py-2 rounded-md text-sm font-medium transition-colors",
                ativo(item.href) ? "bg-white/12 text-white" : "text-navy-muted hover:text-white hover:bg-white/8",
              )}
            >
              {item.rotulo}
            </Link>
          ))}
        </nav>

        <div className="flex items-center gap-1">
          <ThemeToggle className="text-navy-muted hover:text-white hover:bg-white/10" />
          <div className="hidden lg:flex items-center gap-2 ml-1">
            {isAuthenticated ? (
              <>
                {user && <span className="text-sm text-navy-muted max-w-40 truncate" title={user.userEmail}>{user.userName}</span>}
                <Button variant="ghost" size="sm" onClick={logout} className="text-navy-muted hover:text-white hover:bg-white/10" data-testid="nav-logout">
                  <LogOut className="h-4 w-4" />
                  Sair
                </Button>
              </>
            ) : (
              <>
                <Link href="/login" data-testid="nav-login">
                  <Button variant="ghost" size="sm" className="text-white hover:bg-white/10">
                    <LogIn className="h-4 w-4" />
                    Entrar
                  </Button>
                </Link>
                <Link href="/cadastro" data-testid="nav-register">
                  <Button size="sm" className="bg-white text-navy hover:bg-white/90 border-transparent">
                    <UserPlus className="h-4 w-4" />
                    Criar conta
                  </Button>
                </Link>
              </>
            )}
          </div>

          <Sheet open={aberto} onOpenChange={setAberto}>
            <SheetTrigger asChild>
              <Button variant="ghost" size="icon" className="lg:hidden text-white hover:bg-white/10" aria-label="Abrir menu" data-testid="nav-menu">
                <Menu className="h-5 w-5" />
              </Button>
            </SheetTrigger>
            <SheetContent side="right" className="bg-navy text-navy-foreground border-white/10 w-72">
              <SheetTitle className="text-white mb-4">Menu</SheetTitle>
              <nav className="flex flex-col gap-1" aria-label="Navegação principal">
                {ITENS.map((item) => (
                  <Link
                    key={item.href}
                    href={item.href}
                    onClick={() => setAberto(false)}
                    className={cn(
                      "px-3 py-2.5 rounded-md text-sm font-medium",
                      ativo(item.href) ? "bg-white/12 text-white" : "text-navy-muted hover:text-white hover:bg-white/8",
                    )}
                  >
                    {item.rotulo}
                  </Link>
                ))}
              </nav>
              <div className="mt-6 pt-4 border-t border-white/10 flex flex-col gap-2">
                {isAuthenticated ? (
                  <Button variant="ghost" onClick={logout} className="justify-start text-navy-muted hover:text-white hover:bg-white/10">
                    <LogOut className="h-4 w-4" />
                    Sair
                  </Button>
                ) : (
                  <>
                    <Link href="/login" onClick={() => setAberto(false)}>
                      <Button variant="ghost" className="w-full justify-start text-white hover:bg-white/10">
                        <LogIn className="h-4 w-4" />
                        Entrar
                      </Button>
                    </Link>
                    <Link href="/cadastro" onClick={() => setAberto(false)}>
                      <Button className="w-full bg-white text-navy hover:bg-white/90 border-transparent">
                        <UserPlus className="h-4 w-4" />
                        Criar conta
                      </Button>
                    </Link>
                  </>
                )}
              </div>
            </SheetContent>
          </Sheet>
        </div>
      </div>
    </header>
  );
}

