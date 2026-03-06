import { apiClient } from './client';
import type { Column } from '@/types/task';

export const columnsApi = {
  async getByBoard(boardId: string): Promise<Column[]> {
    const { data } = await apiClient.get<Column[]>(`/boards/${boardId}/columns`);
    return data;
  },

  async create(boardId: string, name: string, position?: number, taskLimit?: number): Promise<Column> {
    const { data } = await apiClient.post<Column>(`/boards/${boardId}/columns`, { name, position, taskLimit });
    return data;
  },

  async update(id: string, payload: { name?: string; position?: number; taskLimit?: number }): Promise<Column> {
    const { data } = await apiClient.put<Column>(`/columns/${id}`, payload);
    return data;
  },

  async delete(id: string): Promise<void> {
    await apiClient.delete(`/columns/${id}`);
  },

  async reorder(columnOrders: { columnId: string; position: number }[]): Promise<void> {
    await apiClient.patch('/columns/reorder', {
      columnOrders: columnOrders.map((o) => ({ columnId: o.columnId, position: o.position })),
    });
  },
};
