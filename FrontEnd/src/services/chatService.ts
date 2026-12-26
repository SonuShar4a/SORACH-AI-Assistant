import { request, getBaseUrl, getStoredToken, ApiError } from './api';
import type { ChatRequest, ChatResponse, ChatSource } from '../types/chat';

export interface StreamChatCallbacks {
  onMeta?: (meta: { conversationId: string; title?: string; sources: ChatSource[] }) => void;
  onToken?: (token: string) => void;
  onDone?: (result: { conversationId: string; fullAnswer: string }) => void;
  onError?: (error: Error) => void;
}

export const chatService = {
  /**
   * Sends a user question to the standard non-streaming RAG backend endpoint.
   */
  async sendMessage(chatReq: ChatRequest, signal?: AbortSignal): Promise<ChatResponse> {
    return await request<ChatResponse>('/api/chat', {
      method: 'POST',
      body: JSON.stringify({
        question: chatReq.question.trim(),
        topK: chatReq.topK ?? 6,
        conversationId: chatReq.conversationId || null,
      }),
      signal,
      timeoutMs: 600000,
    });
  },

  /**
   * Streams chat responses via Server-Sent Events (SSE) over HTTP POST.
   * Progressively emits metadata (conversationId, sources), incremental tokens, and completion.
   */
  async streamMessage(
    chatReq: ChatRequest,
    callbacks: StreamChatCallbacks,
    signal?: AbortSignal
  ): Promise<void> {
    const baseUrl = getBaseUrl();
    const url = `${baseUrl}/api/chat/stream`;

    const headers: Record<string, string> = {
      'Content-Type': 'application/json',
      Accept: 'text/event-stream',
    };

    const token = getStoredToken();
    if (token) {
      headers['Authorization'] = `Bearer ${token}`;
    }

    let response: Response;
    try {
      response = await fetch(url, {
        method: 'POST',
        headers,
        body: JSON.stringify({
          question: chatReq.question.trim(),
          topK: chatReq.topK ?? 6,
          conversationId: chatReq.conversationId || null,
        }),
        signal,
      });
    } catch (err: unknown) {
      if (err instanceof DOMException && err.name === 'AbortError') {
        return; // Caller cancelled request
      }
      const error = new ApiError(
        'Unable to connect to the backend server. Please verify the ASP.NET Core API is running.',
        0
      );
      callbacks.onError?.(error);
      throw error;
    }

    if (!response.ok) {
      if (response.status === 401) {
        window.dispatchEvent(new CustomEvent('auth:unauthorized'));
      }
      let errorMsg = `Server error ${response.status}: ${response.statusText}`;
      try {
        const errorJson = await response.json();
        if (errorJson.Error) errorMsg = errorJson.Error;
        else if (errorJson.message) errorMsg = errorJson.message;
      } catch {
        // Fallback to text status
      }
      const error = new ApiError(errorMsg, response.status);
      callbacks.onError?.(error);
      throw error;
    }

    if (!response.body) {
      const error = new ApiError('Response body is missing for event stream.', 500);
      callbacks.onError?.(error);
      throw error;
    }

    const reader = response.body.getReader();
    const decoder = new TextDecoder('utf-8');
    let buffer = '';

    try {
      while (true) {
        const { done, value } = await reader.read();
        if (done) break;

        buffer += decoder.decode(value, { stream: true });
        const lines = buffer.split('\n');
        // Keep the last incomplete line in buffer
        buffer = lines.pop() ?? '';

        let currentEvent = 'message';

        for (const rawLine of lines) {
          const line = rawLine.trim();
          if (!line) continue;

          if (line.startsWith('event:')) {
            currentEvent = line.substring(6).trim();
          } else if (line.startsWith('data:')) {
            const dataStr = line.substring(5).trim();
            try {
              const data = JSON.parse(dataStr);

              switch (currentEvent) {
                case 'meta':
                  callbacks.onMeta?.({
                    conversationId: data.ConversationId || data.conversationId,
                    title: data.Title || data.title,
                    sources: data.Sources || data.sources || [],
                  });
                  break;

                case 'token':
                  callbacks.onToken?.(data.Text || data.text || '');
                  break;

                case 'done':
                  callbacks.onDone?.({
                    conversationId: data.ConversationId || data.conversationId,
                    fullAnswer: data.FullAnswer || data.fullAnswer || '',
                  });
                  break;

                case 'error':
                  {
                    const sseErr = new ApiError(data.Error || data.error || 'Streaming error occurred.', data.Code || 500);
                    callbacks.onError?.(sseErr);
                    throw sseErr;
                  }

                default:
                  if (data.Text || data.text) {
                    callbacks.onToken?.(data.Text || data.text);
                  }
                  break;
              }
            } catch (parseErr) {
              if (parseErr instanceof ApiError) throw parseErr;
              // Ignore partial JSON chunks if any
            }
          }
        }
      }
    } catch (streamErr: unknown) {
      if (streamErr instanceof DOMException && streamErr.name === 'AbortError') {
        return; // Caller cancelled cleanly
      }
      if (streamErr instanceof ApiError) {
        throw streamErr;
      }
      const err = new ApiError(
        streamErr instanceof Error ? streamErr.message : 'Error reading response stream.',
        500
      );
      callbacks.onError?.(err);
      throw err;
    } finally {
      reader.releaseLock();
    }
  },
};
