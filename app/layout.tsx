import type { Metadata } from "next";
import "./globals.css";
import { QueryProvider } from "@/components/providers/QueryProvider";
import { ThemeProvider } from "@/components/providers/ThemeProvider";
import { PremiumBackground } from "@/components/background/PremiumBackground";
import { GeistSans } from "geist/font/sans";
import { cn } from "@/lib/utils";
import { TooltipProvider } from "@/components/ui/tooltip";
import { Toaster } from "sonner";
import { AuthProvider } from "@/components/providers/AuthProvider";
import { SecurityProvider } from "@/components/providers/SecurityProvider";

export const metadata: Metadata = {
  title: "HBVisionX",
  description: "Plataforma de gestão óptica inteligente e de alta performance."
};

export default function RootLayout({
  children
}: {
  children: React.ReactNode;
}) {
  return (
    <html lang="pt-BR" className={cn("light", GeistSans.variable, "font-sans")} suppressHydrationWarning>
      <body>
        <ThemeProvider>
          <PremiumBackground />
          <TooltipProvider>
            <AuthProvider>
              <QueryProvider>
                <SecurityProvider>{children}</SecurityProvider>
              </QueryProvider>
            </AuthProvider>
            <Toaster richColors position="top-right" />
          </TooltipProvider>
        </ThemeProvider>
      </body>
    </html>
  );
}

