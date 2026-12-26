import React, { useRef, useEffect } from 'react';
import { SendHorizontal, Loader2, Sparkles, CornerDownLeft, Square } from 'lucide-react';

interface ChatComposerProps {
  input: string;
  setInput: (value: string) => void;
  onSend: () => void;
  onStop?: () => void;
  isLoading: boolean;
  disabled?: boolean;
}

export const ChatComposer: React.FC<ChatComposerProps> = ({
  input,
  setInput,
  onSend,
  onStop,
  isLoading,
  disabled = false,
}) => {
  const textareaRef = useRef<HTMLTextAreaElement>(null);

  // Auto-resize textarea up to max-h
  useEffect(() => {
    if (textareaRef.current) {
      textareaRef.current.style.height = 'auto';
      textareaRef.current.style.height = `${Math.min(
        textareaRef.current.scrollHeight,
        180
      )}px`;
    }
  }, [input]);

  const handleKeyDown = (e: React.KeyboardEvent<HTMLTextAreaElement>) => {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault();
      if (!isLoading && !disabled && input.trim().length >= 3) {
        onSend();
      }
    }
  };

  const canSend = !isLoading && !disabled && input.trim().length >= 3;

  return (
    <div className="w-full max-w-4xl mx-auto px-4 pb-3 pt-2">
      <div className="relative rounded-card bg-white border border-slate-200/90 shadow-float focus-within:border-primary-400 focus-within:ring-2 focus-within:ring-primary-500/20 transition-all duration-200">
        <textarea
          ref={textareaRef}
          value={input}
          onChange={(e) => setInput(e.target.value)}
          onKeyDown={handleKeyDown}
          placeholder="Ask a question about your uploaded documents… (Enter to send, Shift+Enter for new line)"
          disabled={isLoading || disabled}
          rows={1}
          className="w-full py-3.5 pl-4 pr-14 text-sm text-slate-800 placeholder:text-slate-400 bg-transparent resize-none focus:outline-none max-h-44 min-h-[50px] leading-relaxed disabled:opacity-60"
          aria-label="Ask a question about your documents"
        />

        <div className="absolute right-2.5 bottom-2.5 flex items-center gap-1.5">
          {isLoading ? (
            <button
              type="button"
              onClick={onStop}
              className="p-2 rounded-xl flex items-center justify-center bg-rose-50 hover:bg-rose-100 text-rose-600 border border-rose-200 shadow-sm cursor-pointer transition-colors"
              title="Stop generation"
              aria-label="Stop generation"
            >
              <Square className="w-4 h-4 fill-current" />
            </button>
          ) : (
            <button
              type="button"
              onClick={onSend}
              disabled={!canSend}
              className={`p-2 rounded-xl flex items-center justify-center transition-all duration-200 ${canSend
                ? 'bg-primary-600 hover:bg-primary-700 text-white shadow-sm cursor-pointer'
                : 'bg-slate-100 text-slate-400 cursor-not-allowed'
                }`}
              title={
                input.trim().length < 3
                  ? 'Enter at least 3 characters'
                  : 'Send question (Enter)'
              }
              aria-label="Send message"
            >
              <SendHorizontal className="w-4 h-4" />
            </button>
          )}
        </div>
      </div>

      {/* <div className="flex items-center justify-between mt-2 px-1 text-[11px] text-slate-400">
        <div className="flex items-center gap-1.5">
          <Sparkles className="w-3 h-3 text-primary-500" />
          <span>Answers are grounded in your uploaded documents.</span>
        </div>

        <div className="hidden sm:flex items-center gap-1 font-mono">
          <span>Shift + Enter for new line</span>
          <CornerDownLeft className="w-2.5 h-2.5" />
        </div>
      </div> */}

      {/* ChatGPT-style disclaimer note */}
      <p className="text-center text-[11px] text-slate-400/90 mt-2 select-none">
        Sorach can make mistakes. Check important info.
      </p>
    </div>
  );
};
