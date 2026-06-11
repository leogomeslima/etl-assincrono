import React, { useMemo } from 'react';
import type { EtlProgressEvent } from '../types/etl';
import { Clock, Activity, ListChecks } from 'lucide-react';

interface BatchMetricsProps {
  progress: EtlProgressEvent;
}

function formatDuration(ms: number) {
  const minutes = Math.floor(ms / 60000);
  const seconds = Math.floor((ms % 60000) / 1000);
  return `${minutes}m ${seconds}s`;
}

export const BatchMetrics: React.FC<BatchMetricsProps> = ({ progress }) => {
  const recordsPerSecond = useMemo(() => {
    if (progress.elapsedMs === 0) return 0;
    return Math.round(progress.processedRecords / (progress.elapsedMs / 1000));
  }, [progress.processedRecords, progress.elapsedMs]);

  return (
    <div className="grid grid-cols-1 md:grid-cols-3 gap-4 mt-4">
      <div className="bg-white border rounded-lg p-4 flex items-center shadow-sm">
        <ListChecks className="w-8 h-8 text-blue-500 mr-3" />
        <div>
          <p className="text-sm text-gray-500">Lotes Processados</p>
          <p className="text-lg font-semibold">{progress.currentBatch} / {progress.totalBatches || '?'}</p>
        </div>
      </div>
      
      <div className="bg-white border rounded-lg p-4 flex items-center shadow-sm">
        <Activity className="w-8 h-8 text-green-500 mr-3" />
        <div>
          <p className="text-sm text-gray-500">Velocidade</p>
          <p className="text-lg font-semibold">{recordsPerSecond} reg/s</p>
        </div>
      </div>

      <div className="bg-white border rounded-lg p-4 flex items-center shadow-sm">
        <Clock className="w-8 h-8 text-purple-500 mr-3" />
        <div>
          <p className="text-sm text-gray-500">Restante / Decorrido</p>
          <p className="text-lg font-semibold">
            {progress.estimatedRemainingMs ? `Restante: ${formatDuration(progress.estimatedRemainingMs)}` : `Decorrido: ${formatDuration(progress.elapsedMs)}`}
          </p>
        </div>
      </div>
    </div>
  );
};
