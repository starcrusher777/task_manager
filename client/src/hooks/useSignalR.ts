'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import * as signalR from '@microsoft/signalr';
import { createHubConnection } from '@/services/signalR/hubConnection';
import type { Task, Column, MoveTaskDto } from '@/types/task';

interface UseSignalROptions {
  boardId: string | null;
  onTaskCreated?: (task: Task) => void;
  onTaskUpdated?: (task: Task) => void;
  onTaskDeleted?: (taskId: string) => void;
  onTaskMoved?: (move: MoveTaskDto) => void;
  onColumnUpdated?: (column: Column) => void;
  onColumnDeleted?: (columnId: string) => void;
  onUserTyping?: (taskId: string, userId: string, displayName?: string) => void;
}

export function useSignalR(options: UseSignalROptions) {
  const { boardId } = options;
  const [connected, setConnected] = useState(false);
  const handlers = useRef(options);
  handlers.current = options;

  useEffect(() => {
    if (!boardId) {
      setConnected(false);
      return;
    }
    const connection = createHubConnection();

    const start = async () => {
      try {
        if (connection.state === signalR.HubConnectionState.Disconnected) {
          await connection.start();
        }
        setConnected(connection.state === signalR.HubConnectionState.Connected);
        await connection.invoke('JoinBoard', boardId);
      } catch (e) {
        console.error('SignalR connection failed', e);
        setConnected(false);
      }
    };

    connection.on('TaskCreated', (task: Task) => handlers.current.onTaskCreated?.(task));
    connection.on('TaskUpdated', (task: Task) => handlers.current.onTaskUpdated?.(task));
    connection.on('TaskDeleted', (taskId: string) => handlers.current.onTaskDeleted?.(taskId));
    connection.on('TaskMoved', (move: MoveTaskDto) => handlers.current.onTaskMoved?.(move));
    connection.on('ColumnUpdated', (column: Column) => handlers.current.onColumnUpdated?.(column));
    connection.on('ColumnDeleted', (columnId: string) => handlers.current.onColumnDeleted?.(columnId));
    connection.on('UserTyping', (taskId: string, userId: string, displayName?: string) =>
      handlers.current.onUserTyping?.(taskId, userId, displayName)
    );

    connection.onreconnected(() => {
      setConnected(true);
      connection.invoke('JoinBoard', boardId).catch(console.error);
    });
    connection.onreconnecting(() => setConnected(false));
    connection.onclose(() => setConnected(false));

    start();
    return () => {
      connection.invoke('LeaveBoard', boardId).catch(() => {});
      connection.off('TaskCreated');
      connection.off('TaskUpdated');
      connection.off('TaskDeleted');
      connection.off('TaskMoved');
      connection.off('ColumnUpdated');
      connection.off('ColumnDeleted');
      connection.off('UserTyping');
    };
  }, [boardId]);

  const sendTyping = useCallback(
    (taskId: string) => {
      if (!boardId) return;
      const connection = createHubConnection();
      if (connection.state === signalR.HubConnectionState.Connected) {
        connection.invoke('UserTyping', boardId, taskId).catch(() => {});
      }
    },
    [boardId]
  );

  return { connected, sendTyping };
}
