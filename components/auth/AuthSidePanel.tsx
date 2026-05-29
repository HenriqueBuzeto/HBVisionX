import Image from "next/image";
import { AuthBrand } from "@/components/auth/AuthBrand";

export function AuthSidePanel() {
  return (
    <aside className="relative hidden overflow-hidden bg-card/60 shadow-sm backdrop-blur lg:block">
      <div className="absolute inset-0">
        <Image
          alt="Painel visual de autenticação"
          src="https://images.unsplash.com/photo-1755869980879-1cc345f1980c?ixlib=rb-4.1.0&q=85&fm=jpg&crop=entropy&cs=srgb"
          fill
          sizes="(min-width: 1024px) 50vw, 0px"
          className="object-cover"
          priority
        />
      </div>

      <div className="absolute inset-0 bg-gradient-to-br from-primary/25 via-primary/10 to-transparent" />
      <div className="absolute inset-0 bg-gradient-to-br from-background/70 via-background/30 to-background/70" />
      <div className="absolute inset-0 bg-gradient-to-t from-background/80 via-transparent to-transparent" />

      <div className="absolute -right-24 -top-24 h-72 w-72 rounded-full bg-primary/12 blur-3xl" />
      <div className="absolute -bottom-28 -left-24 h-80 w-80 rounded-full bg-primary/10 blur-3xl" />

      <div className="relative flex h-full flex-col justify-between p-10">
        <AuthBrand className="opacity-95" />

        <div className="max-w-md">
          <p className="text-xs font-semibold uppercase tracking-[0.22em] text-foreground/60">Ótica • Sistema</p>
          <h2 className="mt-3 text-3xl font-semibold tracking-tight text-foreground">
            Operação limpa. Experiência premium.
          </h2>
          <p className="mt-4 text-sm leading-relaxed text-muted-foreground">
            Login e cadastro com o mesmo cuidado visual do seu dia a dia no PDV.
          </p>
        </div>
      </div>
    </aside>
  );
}
