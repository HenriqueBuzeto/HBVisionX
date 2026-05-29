import { type ClassValue, clsx } from "clsx"
import { twMerge } from "tailwind-merge"

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs))
}

export function formatDate(date: string): string {
  return new Date(date).toLocaleString('pt-BR')
}

export function formatTime(date: string): string {
  return new Date(date).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' })
}

export function getRiskColor(level: string): string {
  switch (level.toLowerCase()) {
    case 'critical':
      return 'bg-red-500'
    case 'high':
      return 'bg-orange-500'
    case 'medium':
      return 'bg-yellow-500'
    case 'low':
      return 'bg-green-500'
    default:
      return 'bg-gray-500'
  }
}

export function getStatusColor(status: string): string {
  switch (status.toLowerCase()) {
    case 'online':
    case 'passed':
    case 'ready':
    case 'success':
      return 'text-green-500'
    case 'partial':
    case 'warning':
      return 'text-yellow-500'
    case 'offline':
    case 'blocked':
    case 'failed':
      return 'text-red-500'
    default:
      return 'text-gray-500'
  }
}
