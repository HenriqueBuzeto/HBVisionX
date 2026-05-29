export const storageKeys = {
  theme: "otica-theme-v1",
  sidebarCollapsed: "otica-sidebar-collapsed-v1",
  pdvSaleGridColumns: "pdv-sale-grid-columns-v1",
  pdvBalcaoDrafts: "pdv-balcao-drafts-v1",
  pdvBalcaoDraftsCounter: "pdv-balcao-drafts-counter-v1",
  pdvOpenSaleHeader: "pdv-open-sale-header-v1",
  nfceIssued: "pdv-nfce-issued-v1",
  nfceCheckoutDraft: "pdv-nfce-checkout-draft-v1"
} as const;

export type StorageKey = (typeof storageKeys)[keyof typeof storageKeys];

