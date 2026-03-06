'use client';

import { useSortable } from '@dnd-kit/sortable';
import { CSS } from '@dnd-kit/utilities';
import type { Task } from '@/types/task';
import { PRIORITY_COLORS } from '@/utils/constants';
import { formatDate, isOverdue } from '@/utils/helpers';
import { cn } from '@/utils/helpers';

interface KanbanCardProps {
  task: Task;
  onClick: () => void;
}

export function KanbanCard({ task, onClick }: KanbanCardProps) {
  const {
    attributes,
    listeners,
    setNodeRef,
    transform,
    transition,
    isDragging,
  } = useSortable({ id: task.id });

  const style = {
    transform: CSS.Transform.toString(transform),
    transition,
  };

  return (
    <div
      ref={setNodeRef}
      style={style}
      onClick={onClick}
      className={cn(
        'p-3 rounded-lg border bg-white dark:bg-slate-800 border-slate-200 dark:border-slate-600 shadow-sm cursor-pointer hover:border-indigo-400 dark:hover:border-indigo-500 transition-colors',
        isDragging && 'opacity-90 shadow-lg z-10'
      )}
      {...attributes}
      {...listeners}
    >
      <p className="font-medium text-slate-900 dark:text-white text-sm line-clamp-2">{task.title}</p>
      <div className="mt-2 flex flex-wrap items-center gap-2">
        <span
          className={cn(
            'text-xs px-1.5 py-0.5 rounded',
            PRIORITY_COLORS[task.priority] ?? PRIORITY_COLORS.Medium
          )}
        >
          {task.priority}
        </span>
        {task.dueDate && (
          <span
            className={cn(
              'text-xs text-slate-500 dark:text-slate-400',
              isOverdue(task.dueDate) && 'text-red-500'
            )}
          >
            {formatDate(task.dueDate)}
          </span>
        )}
        {task.tags && task.tags.length > 0 && (
          <div className="flex gap-1 flex-wrap">
            {task.tags.slice(0, 2).map((tag) => (
              <span
                key={tag.id}
                className="text-xs px-1.5 py-0.5 rounded"
                style={{ backgroundColor: tag.color + '30', color: tag.color }}
              >
                {tag.name}
              </span>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
