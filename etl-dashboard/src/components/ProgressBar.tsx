import React from 'react';
import type { EtlJobStatus } from '../types/etl';

interface ProgressBarProps {
  progressPercent: number;
  status: EtlJobStatus;
}

const getStatusColor = (status: EtlJobStatus) => {
  switch (status) {
    case 'Extracting': return 'bg-blue-500';
    case 'Transforming': return 'bg-yellow-500';
    case 'Loading':
    case 'Completed': return 'bg-green-500';
    case 'Failed':
    case 'PartiallyFailed': return 'bg-red-500';
    default: return 'bg-gray-300';
  }
};

export const ProgressBar: React.FC<ProgressBarProps> = ({ progressPercent, status }) => {
  const percent = Math.min(Math.max(progressPercent, 0), 100);
  const colorClass = getStatusColor(status);

  return (
    <div className="w-full relative pt-1">
      <div className="flex mb-2 items-center justify-between">
        <div>
          <span className="text-xs font-semibold inline-block py-1 px-2 uppercase rounded-full text-blue-600 bg-blue-200">
            Progresso
          </span>
        </div>
        <div className="text-right">
          <span className="text-xs font-semibold inline-block text-gray-700">
            {percent.toFixed(2)}%
          </span>
        </div>
      </div>
      <div className="overflow-hidden h-6 mb-4 text-xs flex rounded bg-gray-200">
        <div 
          style={{ width: `${percent}%`, transition: 'width 300ms ease-out' }} 
          className={`shadow-none flex flex-col text-center whitespace-nowrap text-white justify-center ${colorClass}`}
        >
          {percent > 5 && `${percent.toFixed(1)}%`}
        </div>
      </div>
    </div>
  );
};
