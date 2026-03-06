export type TaskPriority = 'Low' | 'Medium' | 'High' | 'Critical';

export interface Task {
  id: string;
  columnId: string;
  title: string;
  description?: string;
  position: number;
  priority: TaskPriority;
  dueDate?: string;
  createdById: string;
  assignedToId?: string;
  createdAt: string;
  updatedAt: string;
  tags?: Tag[];
  attachments?: Attachment[];
  comments?: Comment[];
}

export interface Column {
  id: string;
  boardId: string;
  name: string;
  position: number;
  taskLimit?: number;
  createdAt: string;
  tasks?: Task[];
}

export interface Tag {
  id: string;
  boardId: string;
  name: string;
  color: string;
}

export interface Attachment {
  id: string;
  taskId: string;
  fileName: string;
  fileUrl: string;
  fileSize: number;
  uploadedById: string;
  uploadedAt: string;
}

export interface Comment {
  id: string;
  taskId: string;
  userId: string;
  userDisplayName?: string;
  content: string;
  createdAt: string;
  updatedAt: string;
}

export interface MoveTaskDto {
  taskId: string;
  fromColumnId: string;
  toColumnId: string;
  position: number;
}
