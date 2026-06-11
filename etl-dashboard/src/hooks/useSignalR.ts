import { useEffect, useState, useRef } from 'react';
import * as signalR from '@microsoft/signalr';
import type { EtlProgressEvent } from '../types/etl';

const HUB_URL = 'http://localhost:5001/hubs/progress';

export function useSignalR(jobId: string | null) {
  const [connectionState, setConnectionState] = useState<string>('Disconnected');
  const [progress, setProgress] = useState<EtlProgressEvent | null>(null);
  const connectionRef = useRef<signalR.HubConnection | null>(null);

  useEffect(() => {
    if (!jobId) return;

    const connect = async () => {
      const connection = new signalR.HubConnectionBuilder()
        .withUrl(HUB_URL)
        .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
        .configureLogging(signalR.LogLevel.Information)
        .build();

      connectionRef.current = connection;

      connection.on('ReceiveJobProgress', (event: EtlProgressEvent) => {
        setProgress(event);
      });

      connection.onreconnecting(() => setConnectionState('Reconnecting'));
      connection.onreconnected(() => {
        setConnectionState('Connected');
        connection.invoke('SubscribeToJob', jobId).catch(console.error);
      });
      connection.onclose(() => setConnectionState('Disconnected'));

      try {
        setConnectionState('Connecting');
        await connection.start();
        setConnectionState('Connected');
        await connection.invoke('SubscribeToJob', jobId);
      } catch (err) {
        console.error('SignalR Connection Error: ', err);
        setConnectionState('Disconnected');
      }
    };

    connect();

    return () => {
      if (connectionRef.current) {
        connectionRef.current.stop();
        connectionRef.current = null;
      }
    };
  }, [jobId]);

  return { connectionState, progress };
}
