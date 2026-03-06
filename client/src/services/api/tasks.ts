import { apiClient } from './client';
import type { Task, Comment, Attachment } from '@/types/task';

export const tasksApi = {
  async getByColumn(columnId: string): Promise<Task[]> {
    const { data } = await apiClient.get<Task[]>(`/columns/${columnId}/tasks`);
    return data;
  },

  async getById(id: string): Promise<Task> {
    const { data } = await apiClient.get<Task>(`/tasks/${id}`);
    return data;
  },

  async create(
    columnId: string,
    payload: {
      title: string;
      description?: string;
      priority?: string;
      dueDate?: string;
      assignedToId?: string;
      tagIds?: string[];
    }
  ): Promise<Task> {
    const { data } = await apiClient.post<Task>(`/columns/${columnId}/tasks`, payload);
    return data;
  },

  async update(
    id: string,
    payload: {
      title?: string;
      description?: string;
      priority?: string;
      dueDate?: string;
      assignedToId?: string;
      tagIds?: string[];
    }
  ): Promise<Task> {
    const { data } = await apiClient.put<Task>(`/tasks/${id}`, payload);
    return data;
  },

  async delete(id: string): Promise<void> {
    await apiClient.delete(`/tasks/${id}`);
  },

  async move(id: string, targetColumnId: string, position: number): Promise<Task> {
    const { data } = await apiClient.patch<Task>(`/tasks/${id}/move`, { targetColumnId, position });
    return data;
  },

  async addComment(taskId: string, content: string): Promise<Comment> {
    const { data } = await apiClient.post<Comment>(`/tasks/${taskId}/comments`, { content });
    return data;
  },

  async uploadAttachment(taskId: string, file: File): Promise<Attachment> {
    const formData = new FormData();
    formData.append('formFile', file);
    const { data } = await apiClient.post<Attachment>(`/tasks/${taskId}/attachments`, formData);
    return data;
  },
};
