'use client';

import { useDroppable } from '@dnd-kit/core';
import { SortableContext, verticalListSortingStrategy } from '@dnd-kit/sortable';
import type { Column, Task } from '@/types/task';
import { KanbanCard } from './KanbanCard';

interface KanbanColumnProps {
  column: Column;
  tasks: Task[];
  onTaskClick: (task: Task) => void;
  onAddTask: () => void;
}

export function KanbanColumn({ column, tasks, onTaskClick, onAddTask }: KanbanColumnProps) {
  const { setNodeRef, isOver } = useDroppable({ id: column.id });

  return (
    <div
      ref={setNodeRef}
      className={`flex-shrink-0 w-72 rounded-xl border bg-slate-50/80 dark:bg-slate-800/50 dark:border-slate-700 transition-colors ${
        isOver ? 'ring-2 ring-indigo-400 dark:ring-indigo-500' : ''
      }`}
    >
      <div className="p-3 border-b border-slate-200 dark:border-slate-700 flex items-center justify-between">
        <h3 className="font-semibold text-slate-800 dark:text-slate-200">{column.name}</h3>
        <span className="text-sm text-slate-500 dark:text-slate-400">{tasks.length}</span>
      </div>
      <div className="p-2 min-h-[120px]">
        <SortableContext items={tasks.map((t) => t.id)} strategy={verticalListSortingStrategy}>
          {tasks.map((task) => (
            <div key={task.id} className="mb-2">
              <KanbanCard task={task} onClick={() => onTaskClick(task)} />
            </div>
          ))}
        </SortableContext>
      </div>
      <button
        type="button"
        onClick={onAddTask}
        className="w-full p-2 text-left text-sm text-slate-500 dark:text-slate-400 hover:bg-slate-100 dark:hover:bg-slate-700/50 rounded-lg transition-colors"
      >
        + Add task
      </button>
    </div>
  );
}
