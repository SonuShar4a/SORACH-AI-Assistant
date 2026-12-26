export interface ConversationItem {
  id: string;
  title?: string;
  createdAt: string;
  updatedAt: string;
  messageCount: number;
}

export interface BackendChatMessage {
  id: string;
  role: 'user' | 'assistant';
  content: string;
  createdAt: string;
}

export interface ConversationDetailResponse {
  conversationId: string;
  title?: string;
  messages: BackendChatMessage[];
}

