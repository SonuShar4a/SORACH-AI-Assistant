export interface ChatSource {
  documentId: string;
  fileName: string;
  startPageNumber: number | null;
  endPageNumber: number | null;
  sectionTitle?: string | null;
  text?: string;
  similarity: number;
}

export interface ChatRequest {
  question: string;
  topK?: number;
  conversationId?: string | null;
}

export interface ChatResponse {
  conversationId: string;
  title?: string;
  answer: string;
  sources: ChatSource[];
}


export interface UIMessage {
  id: string;
  role: 'user' | 'assistant';
  content: string;
  createdAt: string;
  sources?: ChatSource[];
  isPending?: boolean;
  statusPhase?: 'searching' | 'generating' | null;
}
