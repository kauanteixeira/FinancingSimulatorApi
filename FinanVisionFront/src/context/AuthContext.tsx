import { createContext, useContext, useState, useEffect, useCallback, ReactNode } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { api } from "@/services/api";
import type { UsuarioLogado } from "@/types/api";

interface AuthContextType {
  isAuthenticated: boolean;
  user: UsuarioLogado | null;
  isLoading: boolean;
  login: (token: string) => void;
  logout: () => void;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();
  const [isAuthenticated, setIsAuthenticated] = useState<boolean>(false);
  const [user, setUser] = useState<UsuarioLogado | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);

  const logout = useCallback(() => {
    localStorage.removeItem("finanvision_token");
    setIsAuthenticated(false);
    setUser(null);
    queryClient.clear(); // não deixar dados da sessão anterior (perfil, histórico) no cache
    window.location.href = "/";
  }, [queryClient]);

  const verifyToken = useCallback(async () => {
    try {
      const { data } = await api.get<UsuarioLogado>("/api/Auth/me");
      setUser(data);
    } catch {
      logout();
    } finally {
      setIsLoading(false);
    }
  }, [logout]);

  useEffect(() => {
    const token = localStorage.getItem("finanvision_token");
    if (token) {
      setIsAuthenticated(true);
      verifyToken();
    } else {
      setIsLoading(false);
    }
  }, [verifyToken]);

  const login = (token: string) => {
    localStorage.setItem("finanvision_token", token);
    setIsAuthenticated(true);
    verifyToken();
  };

  return (
    <AuthContext.Provider value={{ isAuthenticated, user, isLoading, login, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (context === undefined) {
    throw new Error("useAuth must be used within an AuthProvider");
  }
  return context;
}
