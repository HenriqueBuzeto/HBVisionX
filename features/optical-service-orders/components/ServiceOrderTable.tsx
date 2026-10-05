import React from 'react';
import { OpticalServiceOrderDetail, ServiceOrderStatus } from '../types';

interface ServiceOrderTableProps {
  orders: OpticalServiceOrderDetail[];
  loading?: boolean;
  onSelectOrder?: (id: string) => void;
}

export const ServiceOrderTable: React.FC<ServiceOrderTableProps> = ({
  orders,
  loading = false,
  onSelectOrder,
}) => {
  const getStatusBadge = (status: ServiceOrderStatus, isOverdue: boolean) => {
    if (isOverdue && status !== 'DELIVERED' && status !== 'CANCELED') {
      return <span className="px-2 py-1 text-xs font-semibold rounded-full bg-rose-100 text-rose-800">ATRASADA</span>;
    }

    const badgeMap: Record<ServiceOrderStatus, { label: string; class: string }> = {
      DRAFT: { label: 'Rascunho', class: 'bg-gray-100 text-gray-700' },
      AWAITING_FRAME: { label: 'Aguard. Armação', class: 'bg-amber-100 text-amber-800' },
      READY_FOR_LAB: { label: 'Pronto p/ Lab', class: 'bg-purple-100 text-purple-800' },
      SENT_TO_LAB: { label: 'No Laboratório', class: 'bg-indigo-100 text-indigo-800' },
      IN_PRODUCTION: { label: 'Em Produção', class: 'bg-cyan-100 text-cyan-800' },
      RECEIVED_FROM_LAB: { label: 'Recebido do Lab', class: 'bg-blue-100 text-blue-800' },
      IN_INSPECTION: { label: 'Em Inspeção', class: 'bg-orange-100 text-orange-800' },
      READY_FOR_DELIVERY: { label: 'Pronto p/ Entrega', class: 'bg-emerald-100 text-emerald-800' },
      DELIVERED: { label: 'Entregue', class: 'bg-green-100 text-green-800' },
      ON_HOLD: { label: 'Pausada', class: 'bg-yellow-100 text-yellow-800' },
      REMAKE: { label: 'Refazimento', class: 'bg-red-100 text-red-800 font-bold' },
      CANCELED: { label: 'Cancelada', class: 'bg-gray-200 text-gray-500 line-through' },
    };

    const config = badgeMap[status] || { label: status, class: 'bg-gray-100 text-gray-800' };
    return <span className={`px-2 py-1 text-xs font-semibold rounded-full ${config.class}`}>{config.label}</span>;
  };

  if (loading) {
    return (
      <div className="bg-white rounded-lg border shadow-sm p-8 text-center text-gray-500">
        Carregando ordens de serviço...
      </div>
    );
  }

  if (orders.length === 0) {
    return (
      <div className="bg-white rounded-lg border shadow-sm p-8 text-center text-gray-500">
        Nenhuma ordem de serviço encontrada para os filtros selecionados.
      </div>
    );
  }

  return (
    <div className="bg-white rounded-lg border shadow-sm overflow-hidden">
      <table className="min-w-full divide-y divide-gray-200">
        <thead className="bg-gray-50">
          <tr>
            <th className="px-4 py-3 text-left text-xs font-medium text-gray-500 uppercase">OS</th>
            <th className="px-4 py-3 text-left text-xs font-medium text-gray-500 uppercase">Cliente</th>
            <th className="px-4 py-3 text-left text-xs font-medium text-gray-500 uppercase">Vendedor</th>
            <th className="px-4 py-3 text-left text-xs font-medium text-gray-500 uppercase">Previsão</th>
            <th className="px-4 py-3 text-left text-xs font-medium text-gray-500 uppercase">Status</th>
            <th className="px-4 py-3 text-right text-xs font-medium text-gray-500 uppercase">Ações</th>
          </tr>
        </thead>
        <tbody className="bg-white divide-y divide-gray-200 text-sm">
          {orders.map((os) => (
            <tr key={os.id} className="hover:bg-gray-50 transition-colors">
              <td className="px-4 py-3 font-semibold text-indigo-600 cursor-pointer" onClick={() => onSelectOrder && onSelectOrder(os.id)}>
                {os.orderNumber}
              </td>
              <td className="px-4 py-3 font-medium text-gray-900">
                {os.customer.name}
                {os.customer.document && <span className="block text-xs text-gray-500">{os.customer.document}</span>}
              </td>
              <td className="px-4 py-3 text-gray-600">{os.seller.name || '-'}</td>
              <td className="px-4 py-3 text-gray-600">
                {os.labTracking?.expectedAt
                  ? new Date(os.labTracking.expectedAt).toLocaleDateString('pt-BR')
                  : '-'}
              </td>
              <td className="px-4 py-3">{getStatusBadge(os.status, os.isOverdue)}</td>
              <td className="px-4 py-3 text-right">
                <button
                  onClick={() => onSelectOrder && onSelectOrder(os.id)}
                  className="px-3 py-1 bg-gray-100 hover:bg-gray-200 text-gray-700 text-xs font-medium rounded transition-colors"
                >
                  Ver Ficha
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
};
