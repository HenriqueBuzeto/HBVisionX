import type { ReactNode } from "react";

export type RegistryEntityStatus = "active" | "inactive" | "blocked";

export type RegistryBreadcrumbItem = {
  label: string;
  href?: string;
};

export type RegistryHeaderProps = {
  title: string;
  subtitle?: string;
  description?: string;
  breadcrumbs?: RegistryBreadcrumbItem[];
  actions?: ReactNode;
};

export type RegistryStatusCardProps = {
  code: string;
  status: RegistryEntityStatus;
  createdAt?: string;
  updatedAt?: string;
  branchName?: string;
};

export type RegistryTabItem = {
  id: string;
  label: string;
};

export type RegistryTabsProps = {
  items: RegistryTabItem[];
  value: string;
  onValueChange: (next: string) => void;
  panels: Record<string, ReactNode>;
};

export type RegistryActionsBarProps = {
  onNew?: () => void;
  onSave?: () => void;
  onSaveAndContinue?: () => void;
  onToggleActive?: () => void;
  onDelete?: () => void;
  onDuplicate?: () => void;
  onBack?: () => void;
  isSaving?: boolean;
  isDeleting?: boolean;
};

export type RegistryAuditEntry = {
  id: string;
  date: string;
  userName: string;
  action: string;
  note?: string;
};

export type RegistryAttachment = {
  id: string;
  name: string;
  mimeType?: string;
  sizeBytes?: number;
  createdAt?: string;
  url?: string;
};

export type RegistryListColumn<T> = {
  key: keyof T | string;
  header?: string;
  label?: string;
  sortable?: boolean;
  render?: (row: T) => ReactNode;
  className?: string;
};

export type RegistryListAction<T> = {
  id: string;
  label: string;
  onClick: (row: T) => void;
  disabled?: (row: T) => boolean;
  variant?: "default" | "outline" | "ghost" | "destructive";
};

export type RegistryFiltersBarProps = {
  children: ReactNode;
};

export type RegistryPaginationProps = {
  page: number;
  pageSize: number;
  total: number;
  onPageChange: (page: number) => void;
};

