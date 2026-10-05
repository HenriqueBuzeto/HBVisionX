import React from 'react';
import { OpticalServiceOrderSummary } from '../types';

interface ServiceOrderKpiCardsProps {
  summary: OpticalServiceOrderSummary | null;
  loading?: boolean;
  onFilterStatus?: (status: string | null) => void;
  selectedStatus?: string | null;
}

export const ServiceOrderKpiCards: React.FC<ServiceOrderKpiCardsProps> = ({
  summary,
  loading = false,
  onFilterStatus,
  selectedStatus,
}) => {
  const cards = [
    { label: 'Abertas', value: summary?.totalOpen ?? 0, color: 'border-blue-500 text-blue-600', status: null },
    { label: 'Rascunho', value: summary?.draft ?? 0, color: 'border-gray-400 text-gray-600', status: 'DRAFT' },
    { label: 'Aguard. Armação', value: summary?.awaitingFrame ?? 0, color: 'border-amber-500 text-amber-600', status: 'AWAITING_FRAME' },
    { label: 'Pronto p/ Lab', value: summary?.readyForLab ?? 0, color: 'border-purple-500 text-purple-600', status: 'READY_FOR_LAB' },
    { label: 'No Laboratório', value: summary?.sentToLab ?? 0, color: 'border-indigo-500 text-indigo-600', status: 'SENT_TO_LAB' },
    { label: 'Em Produção', value: summary?.inProduction ?? 0, color: 'border-cyan-500 text-cyan-600', status: 'IN_PRODUCTION' },
    { label: 'Em Inspeção', value: summary?.inInspection ?? 0, color: 'border-orange-500 text-orange-600', status: 'IN_INSPECTION' },
    { label: 'Prontas p/ Entrega', value: summary?.readyForDelivery ?? 0, color: 'border-emerald-500 text-emerald-600', status: 'READY_FOR_DELIVERY' },
    { label: 'Atrasadas', value: summary?.overdue ?? 0, color: 'border-rose-500 text-rose-600 font-bold', status: 'OVERDUE' },
  ];

  return (
    <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-9 gap-3 mb-6">
      {cards.map((card, idx) => {
        const isSelected = selectedStatus === card.status;
        return (
          <button
            key={idx}
            onClick={() => onFilterStatus && onFilterStatus(card.status)}
            className={`p-3 bg-white rounded-lg border-l-4 shadow-sm text-left transition-all hover:shadow-md ${card.color} ${
              isSelected ? 'ring-2 ring-indigo-500 bg-indigo-50/20' : ''
            }`}
          >
            <span className="block text-xs font-medium text-gray-500 truncate">{card.label}</span>
            <span className="block text-xl font-bold mt-1">
              {loading ? '...' : card.value}
            </span>
          </button>
        );
      })}
    </div>
  );
};
