import React, { useEffect, useState } from 'react';
import { Bot, Sparkles, Database, Clock } from 'lucide-react';

interface TypingIndicatorProps {
  phase?: 'searching' | 'generating' | null;
}

export const TypingIndicator: React.FC<TypingIndicatorProps> = ({ phase = 'searching' }) => {
  const [secondsElapsed, setSecondsElapsed] = useState(0);

  useEffect(() => {
    const timer = setInterval(() => {
      setSecondsElapsed((prev) => prev + 1);
    }, 1000);

    return () => clearInterval(timer);
  }, []);

  // Determine message based on elapsed time or phase
  const isGenerating = phase === 'generating' || secondsElapsed > 3;

  return (
    <div className="flex items-start gap-3.5 my-4 max-w-3xl animate-in fade-in duration-300">
      <div className="w-8 h-8 rounded-full bg-gradient-to-tr from-primary-600 to-primary-400 text-white flex items-center justify-center shadow-sm flex-shrink-0 mt-0.5">
        <Bot className="w-4 h-4" />
      </div>

      <div className="flex-1 bg-white border border-slate-200/90 rounded-bubble p-4 shadow-subtle">
        <div className="flex items-center gap-3">
          <div className="flex items-center gap-1.5 py-1 px-2.5 rounded-full bg-primary-50 border border-primary-100 text-primary-700 text-xs font-medium">
            {isGenerating ? (
              <>
                <Sparkles className="w-3.5 h-3.5 animate-pulse text-primary-600" />
                <span>Generating answer with Qwen 2.5 (3B)…</span>
              </>

            ) : (
              <>
                <Database className="w-3.5 h-3.5 animate-pulse text-primary-600" />
                <span>Searching knowledge base embeddings…</span>
              </>
            )}
          </div>

          <div className="flex items-center gap-1 text-[11px] text-slate-400 ml-auto font-mono">
            <Clock className="w-3 h-3 text-slate-400" />
            <span>{secondsElapsed}s</span>
          </div>
        </div>

        <div className="mt-3 flex items-center gap-2">
          <div className="flex items-center gap-1.5">
            <span className="w-2 h-2 rounded-full bg-primary-500 animate-bounce" style={{ animationDelay: '0ms' }} />
            <span className="w-2 h-2 rounded-full bg-primary-500 animate-bounce" style={{ animationDelay: '150ms' }} />
            <span className="w-2 h-2 rounded-full bg-primary-500 animate-bounce" style={{ animationDelay: '300ms' }} />
          </div>
          <span className="text-xs text-slate-500">
            {secondsElapsed > 15
              ? 'Thinking...'
              : 'Synthesizing context from retrieved document chunks…'}
          </span>
        </div>
      </div>
    </div>
  );
};
