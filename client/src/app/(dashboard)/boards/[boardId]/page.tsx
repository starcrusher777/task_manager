'use client';

import { useState } from 'react';
import { useParams } from 'next/navigation';
import Link from 'next/link';
import { KanbanBoard } from '@/components/kanban/KanbanBoard';
import { BoardSettings } from '@/components/boards/BoardSettings';
import { useBoard } from '@/hooks/useBoard';
import { boardsApi } from '@/services/api/boards';
import { Button } from '@/components/ui/Button';

export default function BoardPage() {
  const params = useParams();
  const boardId = typeof params.boardId === 'string' ? params.boardId : null;
  const { board, loading, refetch, updateBoard } = useBoard(boardId);
  const [settingsOpen, setSettingsOpen] = useState(false);

  const handleSaveSettings = async (name: string, description?: string) => {
    if (!boardId) return;
    await boardsApi.update(boardId, { name, description });
    updateBoard({ name, description });
    await refetch();
  };

  return (
    <div className="h-full flex flex-col">
      {board && (
        <div className="flex items-center gap-4 mb-4">
          <Link
            href="/boards"
            className="text-slate-400 hover:text-white transition-colors"
            aria-label="Back to boards"
          >
            ←
          </Link>
          <h1 className="text-xl font-bold text-white truncate flex-1">{board.name}</h1>
          <Button variant="ghost" size="sm" onClick={() => setSettingsOpen(true)}>
            Settings
          </Button>
        </div>
      )}
      <KanbanBoard
        board={board}
        loading={loading}
      />
      {board && (
        <BoardSettings
          board={board}
          isOpen={settingsOpen}
          onClose={() => setSettingsOpen(false)}
          onSave={handleSaveSettings}
        />
      )}
    </div>
  );
}
