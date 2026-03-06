'use client';

import { useCallback, useEffect, useState } from 'react';
import { boardsApi } from '@/services/api/boards';
import type { Board } from '@/types/board';

export function useBoard(boardId: string | null) {
  const [board, setBoard] = useState<Board | null>(null);
  const [loading, setLoading] = useState(!!boardId);
  const [error, setError] = useState<string | null>(null);

  const refetch = useCallback(async () => {
    if (!boardId) {
      setBoard(null);
      setLoading(false);
      return;
    }
    setLoading(true);
    setError(null);
    try {
      const data = await boardsApi.getById(boardId);
      setBoard(data);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : 'Failed to load board');
    } finally {
      setLoading(false);
    }
  }, [boardId]);

  useEffect(() => {
    refetch();
  }, [refetch]);

  const updateBoard = useCallback(
    (updates: Partial<Board>) => {
      if (board) setBoard({ ...board, ...updates });
    },
    [board]
  );

  return { board, loading, error, refetch, updateBoard };
}
