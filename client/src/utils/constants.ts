export const PRIORITY_COLORS: Record<string, string> = {
  Low: 'bg-slate-100 text-slate-700 dark:bg-slate-700 dark:text-slate-300',
  Medium: 'bg-blue-100 text-blue-700 dark:bg-blue-900/50 dark:text-blue-300',
  High: 'bg-amber-100 text-amber-700 dark:bg-amber-900/50 dark:text-amber-300',
  Critical: 'bg-red-100 text-red-700 dark:bg-red-900/50 dark:text-red-300',
};

export const BOARD_TEMPLATES = [
  { name: 'Default', columns: ['To Do', 'In Progress', 'Done'] },
  { name: 'Simple', columns: ['Backlog', 'Doing', 'Done'] },
  { name: 'Sprint', columns: ['Backlog', 'To Do', 'In Progress', 'Review', 'Done'] },
];
