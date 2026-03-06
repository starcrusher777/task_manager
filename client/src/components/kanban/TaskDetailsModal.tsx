'use client';

import { useState, useCallback } from 'react';
import { Modal } from '@/components/ui/Modal';
import { Button } from '@/components/ui/Button';
import { Input } from '@/components/ui/Input';
import type { Task, Comment } from '@/types/task';
import { PRIORITY_COLORS } from '@/utils/constants';
import { formatDate } from '@/utils/helpers';
import { cn } from '@/utils/helpers';

interface TaskDetailsModalProps {
  task: Task | null;
  isOpen: boolean;
  onClose: () => void;
  onUpdate: (id: string, payload: { title?: string; description?: string; priority?: string }) => Promise<void>;
  onDelete: (id: string) => Promise<void>;
  onAddComment: (taskId: string, content: string) => Promise<Comment>;
  onTyping?: (taskId: string) => void;
}

const PRIORITIES = ['Low', 'Medium', 'High', 'Critical'] as const;

export function TaskDetailsModal({
  task,
  isOpen,
  onClose,
  onUpdate,
  onDelete,
  onAddComment,
  onTyping,
}: TaskDetailsModalProps) {
  const [title, setTitle] = useState(task?.title ?? '');
  const [description, setDescription] = useState(task?.description ?? '');
  const [priority, setPriority] = useState(task?.priority ?? 'Medium');
  const [comment, setComment] = useState('');
  const [, setLoading] = useState(false);
  const [commentLoading, setCommentLoading] = useState(false);

  if (task) {
    if (title !== task.title) setTitle(task.title);
    if (description !== (task.description ?? '')) setDescription(task.description ?? '');
    if (priority !== task.priority) setPriority(task.priority);
  }

  const handleSave = useCallback(async () => {
    if (!task) return;
    setLoading(true);
    try {
      await onUpdate(task.id, { title, description: description || undefined, priority });
    } finally {
      setLoading(false);
    }
  }, [task, title, description, priority, onUpdate]);

  const handleDelete = useCallback(async () => {
    if (!task || !confirm('Delete this task?')) return;
    await onDelete(task.id);
    onClose();
  }, [task, onDelete, onClose]);

  const handleAddComment = useCallback(
    async (e: React.FormEvent) => {
      e.preventDefault();
      if (!task || !comment.trim()) return;
      setCommentLoading(true);
      try {
        await onAddComment(task.id, comment.trim());
        setComment('');
      } finally {
        setCommentLoading(false);
      }
    },
    [task, comment, onAddComment]
  );

  if (!task) return null;

  return (
    <Modal isOpen={isOpen} onClose={onClose} title="" className="max-w-2xl">
      <div className="space-y-4">
        <div>
          <Input
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            onBlur={handleSave}
            className="text-lg font-semibold border-0 border-b rounded-none px-0 focus:ring-0"
          />
          <div className="flex items-center gap-2 mt-2">
            <span
              className={cn(
                'text-xs px-2 py-0.5 rounded',
                PRIORITY_COLORS[priority] ?? PRIORITY_COLORS.Medium
              )}
            >
              {priority}
            </span>
            <select
              value={priority}
              onChange={(e) => {
                const v = e.target.value as Task['priority'];
                setPriority(v);
                onUpdate(task.id, { priority: e.target.value });
              }}
              className="text-xs border border-slate-200 dark:border-slate-600 rounded bg-transparent"
            >
              {PRIORITIES.map((p) => (
                <option key={p} value={p}>
                  {p}
                </option>
              ))}
            </select>
            {task.dueDate && (
              <span className="text-sm text-slate-500 dark:text-slate-400">
                Due {formatDate(task.dueDate)}
              </span>
            )}
          </div>
        </div>

        <div>
          <label className="block text-sm font-medium text-slate-700 dark:text-slate-300 mb-1">Description</label>
          <textarea
            value={description}
            onChange={(e) => setDescription(e.target.value)}
            onBlur={handleSave}
            className="w-full px-3 py-2 border border-slate-300 dark:border-slate-600 rounded-lg bg-white dark:bg-slate-800 resize-none h-24"
            rows={4}
          />
        </div>

        {task.tags && task.tags.length > 0 && (
          <div className="flex flex-wrap gap-1">
            {task.tags.map((tag) => (
              <span
                key={tag.id}
                className="text-xs px-2 py-0.5 rounded"
                style={{ backgroundColor: tag.color + '30', color: tag.color }}
              >
                {tag.name}
              </span>
            ))}
          </div>
        )}

        <div>
          <h4 className="text-sm font-medium text-slate-700 dark:text-slate-300 mb-2">Comments</h4>
          <ul className="space-y-2 mb-3 max-h-40 overflow-auto">
            {(task.comments ?? []).map((c) => (
              <li key={c.id} className="text-sm p-2 rounded bg-slate-100 dark:bg-slate-800">
                <span className="font-medium text-slate-700 dark:text-slate-300">
                  {c.userDisplayName ?? c.userId}
                </span>
                <span className="text-slate-500 dark:text-slate-400 text-xs ml-2">
                  {formatDate(c.createdAt)}
                </span>
                <p className="mt-1 text-slate-800 dark:text-slate-200">{c.content}</p>
              </li>
            ))}
          </ul>
          <form onSubmit={handleAddComment} className="flex gap-2">
            <input
              type="text"
              value={comment}
              onChange={(e) => {
                setComment(e.target.value);
                onTyping?.(task.id);
              }}
              placeholder="Write a comment..."
              className="flex-1 px-3 py-2 border border-slate-300 dark:border-slate-600 rounded-lg bg-white dark:bg-slate-800 text-sm"
            />
            <Button type="submit" size="sm" loading={commentLoading} disabled={!comment.trim()}>
              Send
            </Button>
          </form>
        </div>

        <div className="flex justify-between pt-4 border-t border-slate-200 dark:border-slate-700">
          <Button variant="danger" size="sm" onClick={handleDelete}>
            Delete task
          </Button>
          <Button onClick={onClose}>Close</Button>
        </div>
      </div>
    </Modal>
  );
}
