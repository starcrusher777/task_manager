'use client';

import { useCallback, useState } from 'react';
import {
  DndContext,
  DragOverlay,
  closestCorners,
  type DragEndEvent,
  type DragStartEvent,
  PointerSensor,
  useSensor,
  useSensors,
} from '@dnd-kit/core';
import type { Board } from '@/types/board';
import type { Task } from '@/types/task';
import { KanbanColumn } from './KanbanColumn';
import { KanbanCard } from './KanbanCard';
import { AddColumnForm } from './AddColumnForm';
import { AddTaskModal } from './AddTaskModal';
import { TaskDetailsModal } from './TaskDetailsModal';
import { LoadingSpinner } from '@/components/common/LoadingSpinner';
import { useSignalR } from '@/hooks/useSignalR';
import { columnsApi } from '@/services/api/columns';
import { tasksApi } from '@/services/api/tasks';
import toast from 'react-hot-toast';

interface KanbanBoardProps {
  board: Board | null;
  loading: boolean;
}

export function KanbanBoard({ board, loading }: KanbanBoardProps) {
  const [activeTask, setActiveTask] = useState<Task | null>(null);
  const [addColumn, setAddColumn] = useState(false);
  const [addTaskColumnId, setAddTaskColumnId] = useState<string | null>(null);
  const [selectedTask, setSelectedTask] = useState<Task | null>(null);
  const [columns, setColumns] = useState(board?.columns ?? []);
  const [localBoard, setLocalBoard] = useState(board);

  if (board && board !== localBoard) {
    setLocalBoard(board);
    setColumns(board.columns ?? []);
  }

  const applyTaskCreated = useCallback((task: Task) => {
    setColumns((prev) =>
      prev.map((col) =>
        col.id === task.columnId
          ? { ...col, tasks: [...(col.tasks ?? []), task].sort((a, b) => a.position - b.position) }
          : col
      )
    );
  }, []);

  const applyTaskUpdated = useCallback((task: Task) => {
    setColumns((prev) =>
      prev.map((col) => ({
        ...col,
        tasks: (col.tasks ?? []).map((t) => (t.id === task.id ? task : t)),
      }))
    );
    if (selectedTask?.id === task.id) setSelectedTask(task);
  }, [selectedTask?.id]);

  const applyTaskDeleted = useCallback((taskId: string) => {
    setColumns((prev) =>
      prev.map((col) => ({
        ...col,
        tasks: (col.tasks ?? []).filter((t) => t.id !== taskId),
      }))
    );
    if (selectedTask?.id === taskId) setSelectedTask(null);
  }, [selectedTask?.id]);

  const applyTaskMoved = useCallback(
    (move: { taskId: string; fromColumnId: string; toColumnId: string; position: number }) => {
      setColumns((prev) => {
        const fromCol = prev.find((c) => c.id === move.fromColumnId);
        const toCol = prev.find((c) => c.id === move.toColumnId);
        if (!fromCol || !toCol) return prev;
        const task = fromCol.tasks?.find((t) => t.id === move.taskId);
        if (!task) return prev;
        const newTask = { ...task, columnId: move.toColumnId, position: move.position };
        return prev.map((col) => {
          if (col.id === move.fromColumnId) {
            return { ...col, tasks: (col.tasks ?? []).filter((t) => t.id !== move.taskId) };
          }
          if (col.id === move.toColumnId) {
            const list = [...(col.tasks ?? []), newTask].sort((a, b) => a.position - b.position);
            return { ...col, tasks: list };
          }
          return col;
        });
      });
    },
    []
  );

  const applyColumnUpdated = useCallback((column: (typeof columns)[0]) => {
    setColumns((prev) => {
      const idx = prev.findIndex((c) => c.id === column.id);
      if (idx >= 0) {
        const next = [...prev];
        next[idx] = { ...next[idx], ...column };
        return next;
      }
      return [...prev, column];
    });
  }, []);

  const applyColumnDeleted = useCallback((columnId: string) => {
    setColumns((prev) => prev.filter((c) => c.id !== columnId));
  }, []);

  useSignalR({
    boardId: board?.id ?? null,
    onTaskCreated: applyTaskCreated,
    onTaskUpdated: applyTaskUpdated,
    onTaskDeleted: applyTaskDeleted,
    onTaskMoved: applyTaskMoved,
    onColumnUpdated: applyColumnUpdated,
    onColumnDeleted: applyColumnDeleted,
  });

  const sensors = useSensors(
    useSensor(PointerSensor, {
      activationConstraint: { distance: 8 },
    })
  );

  const handleDragStart = (e: DragStartEvent) => {
    const id = e.active.id as string;
    for (const col of columns) {
      const t = col.tasks?.find((x) => x.id === id);
      if (t) {
        setActiveTask(t);
        break;
      }
    }
  };

  const handleDragEnd = async (e: DragEndEvent) => {
    setActiveTask(null);
    const { active, over } = e;
    if (!over || active.id === over.id) return;
    const taskId = active.id as string;
    const overId = over.id as string;
    let targetColumnId: string | undefined;
    let position = 0;
    const overCol = columns.find((c) => c.id === overId);
    if (overCol) {
      targetColumnId = overCol.id;
      position = overCol.tasks?.length ?? 0;
    } else {
      const col = columns.find((c) => c.tasks?.some((t) => t.id === overId));
      if (col) {
        targetColumnId = col.id;
        const idx = col.tasks?.findIndex((t) => t.id === overId) ?? 0;
        position = idx;
      }
    }
    if (!targetColumnId) return;
    const task = columns.flatMap((c) => c.tasks ?? []).find((t) => t.id === taskId);
    if (!task || task.columnId === targetColumnId) return;
    try {
      await tasksApi.move(taskId, targetColumnId, position);
      applyTaskMoved({
        taskId,
        fromColumnId: task.columnId,
        toColumnId: targetColumnId,
        position,
      });
      toast.success('Task moved');
    } catch {
      toast.error('Failed to move task');
    }
  };

  const handleAddColumn = async (name: string) => {
    if (!board) return;
    try {
      const col = await columnsApi.create(board.id, name);
      setColumns((prev) => [...prev, { ...col, tasks: [] }]);
      setAddColumn(false);
      toast.success('Column added');
    } catch {
      toast.error('Failed to add column');
    }
  };

  const handleAddTask = async (payload: { title: string; description?: string; priority?: string }) => {
    if (!addTaskColumnId) return;
    try {
      const task = await tasksApi.create(addTaskColumnId, payload);
      applyTaskCreated(task);
      setAddTaskColumnId(null);
      toast.success('Task created');
    } catch {
      toast.error('Failed to create task');
    }
  };

  const handleUpdateTask = async (
    id: string,
    payload: { title?: string; description?: string; priority?: string }
  ) => {
    try {
      const task = await tasksApi.update(id, payload);
      applyTaskUpdated(task);
      toast.success('Task updated');
    } catch {
      toast.error('Failed to update task');
    }
  };

  const handleDeleteTask = async (id: string) => {
    try {
      await tasksApi.delete(id);
      applyTaskDeleted(id);
      toast.success('Task deleted');
    } catch {
      toast.error('Failed to delete task');
    }
  };

  const handleAddComment = async (taskId: string, content: string) => {
    return tasksApi.addComment(taskId, content);
  };

  if (loading || !board) {
    return (
      <div className="flex items-center justify-center min-h-[400px]">
        <LoadingSpinner size="lg" />
      </div>
    );
  }

  const columnList = columns.length ? columns : board.columns ?? [];

  return (
    <>
      <DndContext sensors={sensors} collisionDetection={closestCorners} onDragStart={handleDragStart} onDragEnd={handleDragEnd}>
        <div className="flex gap-4 overflow-x-auto pb-4 min-h-[calc(100vh-8rem)]">
          {columnList.map((col) => (
            <KanbanColumn
              key={col.id}
              column={col}
              tasks={col.tasks ?? []}
              onTaskClick={async (task) => {
                try {
                  const full = await tasksApi.getById(task.id);
                  setSelectedTask(full);
                } catch {
                  setSelectedTask(task);
                }
              }}
              onAddTask={() => setAddTaskColumnId(col.id)}
            />
          ))}
          {addColumn ? (
            <AddColumnForm onAdd={handleAddColumn} onCancel={() => setAddColumn(false)} />
          ) : (
            <button
              type="button"
              onClick={() => setAddColumn(true)}
              className="flex-shrink-0 w-72 rounded-xl border-2 border-dashed border-slate-300 dark:border-slate-600 bg-transparent hover:bg-slate-100 dark:hover:bg-slate-800/30 text-slate-500 dark:text-slate-400 flex items-center justify-center"
            >
              + Add column
            </button>
          )}
        </div>

        <DragOverlay>
          {activeTask ? (
            <div className="w-72 p-2">
              <KanbanCard task={activeTask} onClick={() => {}} />
            </div>
          ) : null}
        </DragOverlay>
      </DndContext>

      <AddTaskModal
        columnId={addTaskColumnId ?? ''}
        columnName={columnList.find((c) => c.id === addTaskColumnId)?.name ?? ''}
        isOpen={!!addTaskColumnId}
        onClose={() => setAddTaskColumnId(null)}
        onCreate={handleAddTask}
      />

      <TaskDetailsModal
        task={selectedTask}
        isOpen={!!selectedTask}
        onClose={() => setSelectedTask(null)}
        onUpdate={handleUpdateTask}
        onDelete={handleDeleteTask}
        onAddComment={handleAddComment}
      />
    </>
  );
}
