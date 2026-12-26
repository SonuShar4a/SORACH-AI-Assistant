import { request } from './api';
import type { ConversationItem, ConversationDetailResponse } from '../types/conversation';

export const conversationService = {
  /**
   * Lists all existing conversations ordered by latest activity.
   */
  async getConversations(): Promise<ConversationItem[]> {
    const res = await request<ConversationItem[] | { conversations: ConversationItem[] }>('/api/conversations', {
      method: 'GET',
    });

    if (Array.isArray(res)) {
      return res;
    }
    if (res && Array.isArray(res.conversations)) {
      return res.conversations;
    }
    return [];
  },

  /**
   * Retrieves all chat messages for a specific conversation.
   */
  async getConversationMessages(id: string): Promise<ConversationDetailResponse> {
    return await request<ConversationDetailResponse>(`/api/conversations/${id}/messages`, {
      method: 'GET',
    });
  },

  /**
   * Deletes a conversation and all its messages.
   */
  async deleteConversation(id: string): Promise<{ message: string; id: string }> {
    return await request<{ message: string; id: string }>(`/api/conversations/${id}`, {
      method: 'DELETE',
    });
  },
};
