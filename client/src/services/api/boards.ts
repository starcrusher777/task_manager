import { apiClient } from './client';
import type { Board, BoardListDto, BoardMember } from '@/types/board';

export const boardsApi = {
  async getAll(): Promise<BoardListDto[]> {
    const { data } = await apiClient.get<BoardListDto[]>('/boards');
    return data;
  },

  async getById(id: string): Promise<Board> {
    const { data } = await apiClient.get<Board>(`/boards/${id}`);
    return data;
  },

  async create(name: string, description?: string): Promise<Board> {
    const { data } = await apiClient.post<Board>('/boards', { name, description });
    return data;
  },

  async update(id: string, payload: { name?: string; description?: string; isArchived?: boolean }): Promise<Board> {
    const { data } = await apiClient.put<Board>(`/boards/${id}`, payload);
    return data;
  },

  async delete(id: string): Promise<void> {
    await apiClient.delete(`/boards/${id}`);
  },

  async addMember(boardId: string, userId: string, role: string): Promise<BoardMember> {
    const { data } = await apiClient.post<BoardMember>(`/boards/${boardId}/members`, { userId, role });
    return data;
  },

  async removeMember(boardId: string, userId: string): Promise<void> {
    await apiClient.delete(`/boards/${boardId}/members/${userId}`);
  },

  async updateMemberRole(boardId: string, userId: string, role: string): Promise<BoardMember> {
    const { data } = await apiClient.put<BoardMember>(`/boards/${boardId}/members/${userId}/role`, { role });
    return data;
  },
};
