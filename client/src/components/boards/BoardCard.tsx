'use client';

import Link from 'next/link';
import type { BoardListDto } from '@/types/board';
import { formatDate } from '@/utils/helpers';

interface BoardCardProps {
  board: BoardListDto;
}

export function BoardCard({ board }: BoardCardProps) {
  return (
    <Link
      href={`/boards/${board.id}`}
      className="block p-4 rounded-xl border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-800 hover:border-indigo-300 dark:hover:border-indigo-600 hover:shadow-md transition-all"
    >
      <h3 className="font-semibold text-slate-900 dark:text-white truncate">{board.name}</h3>
      {board.description && (
        <p className="mt-1 text-sm text-slate-500 dark:text-slate-400 line-clamp-2">{board.description}</p>
      )}
      <p className="mt-2 text-xs text-slate-400 dark:text-slate-500">Updated {formatDate(board.updatedAt)}</p>
    </Link>
  );
}
