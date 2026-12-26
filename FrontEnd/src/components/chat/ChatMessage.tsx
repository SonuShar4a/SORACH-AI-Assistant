import React, { useState } from 'react';
import ReactMarkdown from 'react-markdown';
import remarkGfm from 'remark-gfm';
import { Bot, User, Copy, Check } from 'lucide-react';
import type { UIMessage } from '../../types/chat';
import { SourceList } from './SourceList';
import { TypingIndicator } from './TypingIndicator';
import { formatDateTime } from '../../lib/utils';

interface ChatMessageProps {
  message: UIMessage;
}

export const ChatMessage: React.FC<ChatMessageProps> = ({ message }) => {
  const [copied, setCopied] = useState(false);

  const isUser = message.role === 'user';

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(message.content);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      // Fallback
    }
  };

  // If pending and has not yet streamed any tokens, show typing indicator
  if (message.isPending && !message.content) {
    return <TypingIndicator phase={message.statusPhase} />;
  }

  return (
    <div
      className={`group flex items-start gap-3.5 my-4 max-w-4xl w-full animate-in fade-in duration-200 ${
        isUser ? 'ml-auto flex-row-reverse max-w-2xl' : 'mr-auto'
      }`}
    >
      {/* Avatar */}
      <div
        className={`w-8 h-8 rounded-full flex items-center justify-center flex-shrink-0 mt-0.5 shadow-sm text-xs font-semibold ${
          isUser
            ? 'bg-slate-900 text-white'
            : 'bg-gradient-to-tr from-primary-600 to-primary-400 text-white'
        }`}
        aria-hidden="true"
      >
        {isUser ? <User className="w-4 h-4" /> : <Bot className="w-4 h-4" />}
      </div>

      {/* Message Card/Bubble */}
      <div
        className={`relative flex flex-col rounded-bubble px-5 py-4 transition-all duration-150 ${
          isUser
            ? 'bg-primary-600 text-white shadow-subtle rounded-tr-sm'
            : 'bg-white text-slate-900 border border-slate-200/90 shadow-card rounded-tl-sm w-full'
        }`}
      >
        {/* Header / Actions for Assistant */}
        {!isUser && (
          <div className="flex items-center justify-between pb-2 mb-2 border-b border-slate-100">
            <span className="text-xs font-semibold text-slate-700 flex items-center gap-1.5">
              SORACH
              {message.isPending && (
                <span className="inline-flex items-center px-1.5 py-0.5 rounded text-[10px] font-medium bg-primary-50 text-primary-600 animate-pulse">
                  Streaming…
                </span>
              )}
              <span className="text-[10px] font-normal text-slate-400 font-mono">
                {message.createdAt ? formatDateTime(message.createdAt) : ''}
              </span>
            </span>

            {!message.isPending && (
              <button
                type="button"
                onClick={handleCopy}
                className="p-1 text-slate-400 hover:text-slate-700 rounded transition-colors"
                title="Copy answer to clipboard"
                aria-label="Copy answer"
              >
                {copied ? (
                  <span className="flex items-center gap-1 text-[11px] text-emerald-600 font-medium">
                    <Check className="w-3.5 h-3.5" />
                    Copied
                  </span>
                ) : (
                  <Copy className="w-3.5 h-3.5" />
                )}
              </button>
            )}
          </div>
        )}

        {/* Content */}
        {isUser ? (
          <div className="whitespace-pre-wrap break-words text-sm leading-relaxed font-normal">
            {message.content}
          </div>
        ) : (
          <div className="markdown-content">
            <ReactMarkdown remarkPlugins={[remarkGfm]}>{message.content}</ReactMarkdown>
            {message.isPending && (
              <span className="inline-block w-2 h-4 ml-0.5 bg-primary-500 animate-pulse align-middle" />
            )}
          </div>
        )}

        {/* User timestamp */}
        {isUser && message.createdAt && (
          <span className="text-[10px] text-primary-200 mt-1.5 self-end">
            {formatDateTime(message.createdAt)}
          </span>
        )}

        {/* Sources citations */}
        {!isUser && message.sources && message.sources.length > 0 && (
          <SourceList sources={message.sources} answerText={message.content} />
        )}
      </div>
    </div>
  );
};
