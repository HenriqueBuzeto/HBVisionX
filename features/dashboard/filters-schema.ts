import { z } from "zod";

export const dashboardFiltersSchema = z.object({
  period: z.enum(["today", "week", "month", "quarter"]),
  branch: z.enum(["all", "Matriz", "Centro", "Sul"]),
  seller: z.enum(["all", "Ana", "Carlos", "Julia"]),
  saleType: z.enum(["all", "pdv", "nfe", "nfce", "condicional"]),
  status: z.enum(["all", "open", "closed", "pending"]),
  paymentMethod: z.enum(["all", "cartao", "pix", "dinheiro", "convenio"])
});

export type DashboardFiltersValues = z.infer<typeof dashboardFiltersSchema>;

export const dashboardFiltersDefaults: DashboardFiltersValues = {
  period: "month",
  branch: "all",
  seller: "all",
  saleType: "all",
  status: "all",
  paymentMethod: "all"
};

