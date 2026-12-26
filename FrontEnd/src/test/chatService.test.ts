import { describe, it, expect, vi } from 'vitest';
import { chatService } from '../services/chatService';

describe('chatService.streamMessage', () => {
  it('parses SSE stream correctly and fires callbacks in order', async () => {
    const ssePayload = 
      'event: meta\n' +
      'data: {"ConversationId":"c1","Title":"Test","Sources":[]}\n\n' +
      'event: token\n' +
      'data: {"Text":"Hello "}\n\n' +
      'event: token\n' +
      'data: {"Text":"World!"}\n\n' +
      'event: done\n' +
      'data: {"ConversationId":"c1","FullAnswer":"Hello World!"}\n\n';

    const mockResponse = {
      ok: true,
      status: 200,
      body: {
        getReader: () => {
          let readCount = 0;
          const encoder = new TextEncoder();
          return {
            read: async () => {
              if (readCount === 0) {
                readCount++;
                return { done: false, value: encoder.encode(ssePayload) };
              }
              return { done: true, value: undefined };
            },
            releaseLock: () => {},
          };
        },
      },
    };

    global.fetch = vi.fn().mockResolvedValue(mockResponse);

    const onMeta = vi.fn();
    const onToken = vi.fn();
    const onDone = vi.fn();

    await chatService.streamMessage(
      { question: 'Test question' },
      { onMeta, onToken, onDone }
    );

    expect(onMeta).toHaveBeenCalledWith({
      conversationId: 'c1',
      title: 'Test',
      sources: [],
    });
    expect(onToken).toHaveBeenCalledTimes(2);
    expect(onToken).toHaveBeenNthCalledWith(1, 'Hello ');
    expect(onToken).toHaveBeenNthCalledWith(2, 'World!');
    expect(onDone).toHaveBeenCalledWith({
      conversationId: 'c1',
      fullAnswer: 'Hello World!',
    });
  });

  it('handles server errors and propagates error callback', async () => {
    const mockResponse = {
      ok: false,
      status: 429,
      statusText: 'Too Many Requests',
      json: async () => ({ Error: 'Queue is full.' }),
    };

    global.fetch = vi.fn().mockResolvedValue(mockResponse);

    const onError = vi.fn();

    await expect(
      chatService.streamMessage(
        { question: 'Test question' },
        { onError }
      )
    ).rejects.toThrow();

    expect(onError).toHaveBeenCalled();
  });
});
