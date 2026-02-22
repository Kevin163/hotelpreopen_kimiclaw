declare module 'dhtmlx-gantt' {
  interface GanttConfig {
    date_format: string;
    scale_height: number;
    row_height: number;
    bar_height: number;
    columns: GanttColumn[];
    scales: GanttScale[];
    drag_progress: boolean;
    drag_links: boolean;
    drag_move: boolean;
    drag_resize: boolean;
    highlight_critical_path: boolean;
  }

  interface GanttColumn {
    name: string;
    label: string;
    align?: string;
    width?: number;
    tree?: boolean;
    template?: (obj: any) => string;
  }

  interface GanttScale {
    unit: 'minute' | 'hour' | 'day' | 'week' | 'month' | 'quarter' | 'year';
    step: number;
    format: string;
  }

  interface GanttData {
    data: any[];
    links?: any[];
  }

  interface GanttStatic {
    config: GanttConfig;
    
    init(container: HTMLElement | string): void;
    parse(data: GanttData): void;
    clearAll(): void;
    render(): void;
    showDate(date: Date): void;
    
    attachEvent(event: string, handler: (...args: any[]) => any): void;
    
    getTask(id: string): any;
    updateTask(id: string, item: any): void;
    addTask(item: any, parent?: string, index?: number): string;
    deleteTask(id: string): void;
    
    getLink(id: string): any;
    addLink(link: any): string;
    deleteLink(id: string): void;
    
    calculateDuration(start: Date, end: Date): number;
  }

  const gantt: GanttStatic;
  export { gantt };
}
