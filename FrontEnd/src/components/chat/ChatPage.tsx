import React, { useState, useEffect, useRef, useCallback } from 'react';
import type { UIMessage } from '../../types/chat';
import { ChatMessage } from './ChatMessage';
import { ChatComposer } from './ChatComposer';
import { SuggestedPrompts } from './SuggestedPrompts';
import { chatService } from '../../services/chatService';
import { conversationService } from '../../services/conversationService';
import { ApiError } from '../../services/api';
import { useToast } from '../ui/Toast';
import { AlertCircle, RotateCcw, ArrowDown } from 'lucide-react';

interface ChatPageProps {
  activeConversationId: string | null;
  onConversationCreated: (conversationId: string) => void;
  onRefreshConversations: () => void;
  documentCount: number;
  onNavigateToDocuments: () => void;
}

export const ChatPage: React.FC<ChatPageProps> = ({
  activeConversationId,
  onConversationCreated,
  onRefreshConversations,
  documentCount,
  onNavigateToDocuments,
}) => {
  const [messages, setMessages] = useState<UIMessage[]>([]);
  const [input, setInput] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [isLoadingHistory, setIsLoadingHistory] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [showScrollBottom, setShowScrollBottom] = useState(false);

  const { error: toastError } = useToast();
  const messagesEndRef = useRef<HTMLDivElement>(null);
  const scrollContainerRef = useRef<HTMLDivElement>(null);
  const abortControllerRef = useRef<AbortController | null>(null);

  const isStreamingRef = useRef(false);

  // Load conversation messages when activeConversationId changes
  useEffect(() => {
    // If we just created this conversation from the current message turn, don't overwrite current state or abort
    if (isStreamingRef.current) {
      return;
    }

    if (!activeConversationId) {
      setMessages([]);
      setErrorMessage(null);
      return;
    }

    let isSubscribed = true;
    setIsLoadingHistory(true);
    setErrorMessage(null);

    conversationService
      .getConversationMessages(activeConversationId)
      .then((res) => {
        if (!isSubscribed) return;
        const mappedMessages: UIMessage[] = (res.messages || []).map((m) => ({
          id: m.id,
          role: m.role,
          content: m.content,
          createdAt: m.createdAt,
        }));
        setMessages(mappedMessages);
      })
      .catch((err) => {
        if (!isSubscribed) return;
        const msg = err instanceof Error ? err.message : 'Failed to load conversation history.';
        setErrorMessage(msg);
        toastError('Failed to load conversation', msg);
      })
      .finally(() => {
        if (isSubscribed) setIsLoadingHistory(false);
      });

    return () => {
      isSubscribed = false;
      if (abortControllerRef.current) {
        abortControllerRef.current.abort();
      }
    };
  }, [activeConversationId, toastError]);

  // Scroll to bottom
  const scrollToBottom = useCallback((smooth = true) => {
    messagesEndRef.current?.scrollIntoView({
      behavior: smooth ? 'smooth' : 'auto',
    });
  }, []);

  useEffect(() => {
    if (messages.length > 0) {
      scrollToBottom();
    }
  }, [messages, scrollToBottom]);

  // Track scroll position to show scroll-to-bottom button
  const handleScroll = () => {
    if (!scrollContainerRef.current) return;
    const { scrollTop, scrollHeight, clientHeight } = scrollContainerRef.current;
    const isFarFromBottom = scrollHeight - scrollTop - clientHeight > 150;
    setShowScrollBottom(isFarFromBottom);
  };

  const handleStopGeneration = () => {
    if (abortControllerRef.current) {
      abortControllerRef.current.abort();
      abortControllerRef.current = null;
    }
    setIsLoading(false);
    // Mark any pending message as no longer pending so streamed tokens stay visible
    setMessages((prev) =>
      prev.map((m) => (m.isPending ? { ...m, isPending: false } : m))
    );
  };

  const handleSendMessage = async (textToSend?: string) => {
    const questionText = (textToSend || input).trim();
    if (!questionText || questionText.length < 3 || isLoading) return;

    setErrorMessage(null);
    const userMsgId = crypto.randomUUID();
    const assistantTempId = crypto.randomUUID();

    const newMessages: UIMessage[] = [
      ...messages,
      {
        id: userMsgId,
        role: 'user',
        content: questionText,
        createdAt: new Date().toISOString(),
      },
      {
        id: assistantTempId,
        role: 'assistant',
        content: '',
        createdAt: new Date().toISOString(),
        isPending: true,
        statusPhase: 'searching',
      },
    ];

    setMessages(newMessages);
    setInput('');
    setIsLoading(true);

    const controller = new AbortController();
    abortControllerRef.current = controller;

    let assignedConversationId: string | null = activeConversationId;

    isStreamingRef.current = true;

    try {
      const response = await chatService.sendMessage(
        {
          question: questionText,
          conversationId: activeConversationId || null,
          topK: 6,
        },
        controller.signal
      );

      assignedConversationId = response.conversationId;

      setMessages((prev) =>
        prev.map((msg) => {
          if (msg.id === assistantTempId) {
            return {
              ...msg,
              content: response.answer,
              sources: response.sources,
              isPending: false,
              statusPhase: null,
            };
          }
          return msg;
        })
      );

      if (!activeConversationId && assignedConversationId) {
        onConversationCreated(assignedConversationId);
      }
      onRefreshConversations();
    } catch (err: unknown) {
      if (err instanceof DOMException && err.name === 'AbortError') {
        // User stopped generation intentionally
        setMessages((prev) =>
          prev.map((m) => (m.id === assistantTempId ? { ...m, isPending: false } : m))
        );
        return;
      }

      // Check if any tokens were already streamed
      setMessages((prev) => {
        const target = prev.find((m) => m.id === assistantTempId);
        if (target && target.content.trim().length > 0) {
          // Keep whatever partial answer arrived
          return prev.map((m) => (m.id === assistantTempId ? { ...m, isPending: false } : m));
        }
        // Remove empty pending message and failed user message, then restore prompt
        setInput(questionText);
        return prev.filter((m) => m.id !== assistantTempId && m.id !== userMsgId);
      });

      const errorText =
        err instanceof ApiError
          ? err.message
          : err instanceof Error
          ? err.message
          : 'Failed to generate answer. Please try again.';

      setErrorMessage(errorText);
      toastError('Answer Generation Error', errorText);
    } finally {
      setIsLoading(false);
      abortControllerRef.current = null;
      // Allow parent state to settle before releasing streaming guard
      setTimeout(() => {
        isStreamingRef.current = false;
      }, 500);
    }
  };

  return (
    <div className="flex flex-col h-full relative">
      {/* Messages Scroll Area */}
      <div
        ref={scrollContainerRef}
        onScroll={handleScroll}
        className="flex-1 overflow-y-auto px-4 sm:px-8 py-6"
      >
        {isLoadingHistory ? (
          <div className="flex flex-col items-center justify-center h-64 gap-3">
            <div className="w-8 h-8 rounded-full border-2 border-primary-500 border-t-transparent animate-spin" />
            <p className="text-sm text-slate-500 font-medium">Loading conversation messages…</p>
          </div>
        ) : messages.length === 0 ? (
          <div className="flex items-center justify-center min-h-[60vh]">
            <SuggestedPrompts
              onSelectPrompt={(prompt) => {
                setInput(prompt);
                handleSendMessage(prompt);
              }}
              documentCount={documentCount}
              onNavigateToDocuments={onNavigateToDocuments}
            />
          </div>
        ) : (
          <div className="max-w-4xl mx-auto">
            {messages.map((message) => (
              <ChatMessage key={message.id} message={message} />
            ))}
            <div ref={messagesEndRef} />
          </div>
        )}
      </div>

      {/* Scroll to bottom floating button */}
      {showScrollBottom && (
        <button
          type="button"
          onClick={() => scrollToBottom(true)}
          className="absolute bottom-24 right-8 p-2.5 rounded-full bg-white border border-slate-200 shadow-float text-slate-600 hover:text-slate-900 transition-all z-20 hover:scale-105"
          aria-label="Scroll to newest messages"
        >
          <ArrowDown className="w-4 h-4" />
        </button>
      )}

      {/* Recoverable Error Banner */}
      {errorMessage && (
        <div className="max-w-4xl mx-auto px-4 w-full animate-in slide-in-from-bottom-2">
          <div className="flex items-start gap-3 p-3.5 rounded-card bg-rose-50 border border-rose-200 text-rose-800 text-xs shadow-sm">
            <AlertCircle className="w-4 h-4 text-rose-600 flex-shrink-0 mt-0.5" />
            <div className="flex-1 min-w-0">
              <p className="font-semibold text-rose-900">Request couldn't be completed</p>
              <p className="mt-0.5 text-rose-700">{errorMessage}</p>
            </div>
            <button
              type="button"
              onClick={() => handleSendMessage()}
              className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-rose-100 hover:bg-rose-200 text-rose-900 font-medium transition-colors"
            >
              <RotateCcw className="w-3 h-3" />
              <span>Retry</span>
            </button>
          </div>
        </div>
      )}

      {/* Sticky Bottom Composer */}
      <div className="sticky bottom-0 bg-canvas/80 backdrop-blur-md pt-1 border-t border-slate-200/60 z-10">
        <ChatComposer
          input={input}
          setInput={setInput}
          onSend={() => handleSendMessage()}
          onStop={handleStopGeneration}
          isLoading={isLoading}
        />
      </div>
    </div>
  );
};
