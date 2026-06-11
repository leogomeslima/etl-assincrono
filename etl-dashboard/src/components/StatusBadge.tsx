import React from 'react';
import type { EtlJobStatus } from '../types/etl';

interface StatusBadgeProps {
  status: EtlJobStatus;
}

export const StatusBadge: React.FC<StatusBadgeProps> = ({ status }) => {
  let color = 'bg-gray-100 text-gray-800 border-gray-200';
  let text = status as string;
  
  switch (status) {
    case 'Queued': color = 'bg-gray-100 text-gray-800 border-gray-200'; text = 'Na Fila'; break;
    case 'Extracting': color = 'bg-blue-100 text-blue-800 border-blue-200'; text = 'Extraindo'; break;
    case 'Transforming': color = 'bg-yellow-100 text-yellow-800 border-yellow-200'; text = 'Transformando'; break;
    case 'Loading': color = 'bg-teal-100 text-teal-800 border-teal-200'; text = 'Carregando'; break;
    case 'Completed': color = 'bg-green-100 text-green-800 border-green-200'; text = 'Concluído'; break;
    case 'Failed': color = 'bg-red-100 text-red-800 border-red-200'; text = 'Falhou'; break;
    case 'PartiallyFailed': color = 'bg-orange-100 text-orange-800 border-orange-200'; text = 'Falha Parcial'; break;
  }

  return (
    <span className={`px-2.5 py-0.5 rounded-full text-xs font-medium border ${color}`}>
      {text}
    </span>
  );
};
