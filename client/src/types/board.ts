import type { Column } from './task';

export interface Board {
  id: string;
  name: string;
  description?: string;
  ownerId: string;
  createdAt: string;
  updatedAt: string;
  isArchived: boolean;
  columns?: Column[];
  members?: BoardMember[];
}

export interface BoardListDto {
  id: string;
  name: string;
  description?: string;
  updatedAt: string;
  isArchived: boolean;
}

export interface BoardMember {
  id: string;
  userId: string;
  userEmail?: string;
  displayName?: string;
  role: string;
  joinedAt: string;
}
