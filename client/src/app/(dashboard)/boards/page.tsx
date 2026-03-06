'use client';

import { useState, useCallback, useEffect } from 'react';
import { BoardCard } from '@/components/boards/BoardCard';
import { CreateBoardModal } from '@/components/boards/CreateBoardModal';
import { LoadingSpinner } from '@/components/common/LoadingSpinner';
import { Button } from '@/components/ui/Button';
import { boardsApi } from '@/services/api/boards';
import { columnsApi } from '@/services/api/columns';
import type { BoardListDto } from '@/types/board';

export default function BoardsPage() {
  const [boards, setBoards] = useState<BoardListDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [createOpen, setCreateOpen] = useState(false);

  const fetchBoards = useCallback(async () => {
    setLoading(true);
    try {
      const data = await boardsApi.getAll();
      setBoards(data);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchBoards();
  }, [fetchBoards]);

  const handleCreate = useCallback(
    async (name: string, description?: string, columnNames?: string[]) => {
      const board = await boardsApi.create(name, description);
      if (columnNames?.length) {
        for (let i = 0; i < columnNames.length; i++) {
          await columnsApi.create(board.id, columnNames[i], i);
        }
      }
      setBoards((prev) => [
        ...prev,
        {
          id: board.id,
          name: board.name,
          description: board.description,
          updatedAt: board.updatedAt,
          isArchived: board.isArchived,
        },
      ]);
    },
    []
  );

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-2xl font-bold text-white">Boards</h1>
        <Button onClick={() => setCreateOpen(true)}>New board</Button>
      </div>

      {loading ? (
        <div className="flex justify-center py-12">
          <LoadingSpinner size="lg" />
        </div>
      ) : (
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-4">
          {boards.map((board) => (
            <BoardCard key={board.id} board={board} />
          ))}
        </div>
      )}

      <CreateBoardModal
        isOpen={createOpen}
        onClose={() => setCreateOpen(false)}
        onCreate={handleCreate}
      />
    </div>
  );
}
