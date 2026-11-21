import { Link } from "wouter";
import { BrandMark, BrandName } from "@/components/Brand";
import { ShieldCheck } from "lucide-react";

export function Footer() {
  return (
    <footer className="no-print bg-navy text-navy-muted mt-16">
      <div className="container mx-auto px-4 py-10 grid gap-8 md:grid-cols-3">
        <div className="space-y-3">
          <div className="flex items-center gap-2.5 text-white">
            <BrandMark className="h-7 w-7" />
            <BrandName />
          </div>
          <p className="text-sm leading-relaxed max-w-xs">
            Simulador educacional de financiamento imobiliário com os sistemas SAC e Price. Projeto de conclusão de curso.
          </p>
        </div>

        <nav aria-label="Rodapé" className="grid grid-cols-2 gap-x-6 gap-y-2 text-sm content-start">
          <Link href="/" className="hover:text-white">Simular</Link>
          <Link href="/capacidade" className="hover:text-white">Capacidade de pagamento</Link>
          <Link href="/comparar" className="hover:text-white">Comparar SAC e Price</Link>
          <Link href="/quanto-posso-comprar" className="hover:text-white">Quanto posso comprar</Link>
          <Link href="/amortizacao-extra" className="hover:text-white">Amortização extra</Link>
          <Link href="/historico" className="hover:text-white">Histórico</Link>
          <Link href="/cadastro" className="hover:text-white">Criar conta</Link>
        </nav>

        <div className="space-y-3 text-sm">
          <p className="inline-flex items-center gap-2 text-white">
            <ShieldCheck className="h-4 w-4" aria-hidden="true" />
            Seus dados protegidos
          </p>
          <p className="leading-relaxed">
            Senhas guardadas com hash (BCrypt) e sessão por token JWT. Em produção, use sempre HTTPS.
          </p>
        </div>
      </div>
      <div className="border-t border-white/10">
        <p className="container mx-auto px-4 py-4 text-xs">
          Simulação educacional. Não constitui oferta de crédito.
        </p>
      </div>
    </footer>
  );
}
