import React from 'react';
import { Menu, Sparkles, Files, MessageSquare, Database } from 'lucide-react';

interface TopbarProps {
  currentTab: 'chat' | 'documents';
  activeConversationId: string | null;
  activeConversationTitle?: string;
  documentCount: number;
  onOpenMobile: () => void;
  isConnected: boolean;
}

export const Topbar: React.FC<TopbarProps> = ({
  currentTab,
  activeConversationId,
  activeConversationTitle,
  documentCount,
  onOpenMobile,
  isConnected,
}) => {
  return (
    <header className="h-14 bg-white border-b border-slate-200/90 px-4 sm:px-6 flex items-center justify-between flex-shrink-0 z-20">
      <div className="flex items-center gap-3">
        {/* Mobile menu button */}
        <button
          type="button"
          onClick={onOpenMobile}
          className="lg:hidden p-1.5 text-slate-500 hover:text-slate-800 rounded-lg hover:bg-slate-100 transition-colors"
          aria-label="Open navigation menu"
        >
          <Menu className="w-5 h-5" />
        </button>

        {/* Current Context / Breadcrumb */}
        <div className="flex items-center gap-2">
          {currentTab === 'chat' ? (
            <div className="flex items-center gap-2 max-w-md sm:max-w-xl">
              <div className="p-1 rounded-md bg-primary-50 text-primary-600 flex-shrink-0">
                <MessageSquare className="w-4 h-4" />
              </div>
              <span className="text-sm font-semibold text-slate-900 truncate" title={activeConversationTitle}>
                {activeConversationTitle || (activeConversationId ? 'Active Conversation' : 'New Chat Session')}
              </span>
            </div>
          ) : (
            <div className="flex items-center gap-2">
              <div className="p-1 rounded-md bg-primary-50 text-primary-600">
                <Files className="w-4 h-4" />
              </div>
              <span className="text-sm font-semibold text-slate-900">
                Knowledge Library
              </span>
            </div>
          )}
        </div>
      </div>

      {/* Right Controls */}
      <div className="flex items-center gap-3">
        {/* Documents Indexed Badge */}
        <div
          className="hidden sm:flex items-center gap-1.5 px-2.5 py-1 rounded-full bg-slate-50 border border-slate-200 text-slate-600 text-xs font-medium"
          title="Indexed documents in the database"
        >
          <Database className="w-3.5 h-3.5 text-primary-500" />
          <span>{documentCount} Document{documentCount === 1 ? '' : 's'}</span>
        </div>

        {/* Local AI Engine Badge */}
        <div
          className="flex items-center gap-1.5 px-2.5 py-1 rounded-full bg-primary-50 border border-primary-100 text-primary-700 text-xs font-medium"
          title="Connected to Ollama Qwen 2.5 (3B) & BGE-M3 embeddings"
        >
          <Sparkles className="w-3.5 h-3.5 text-primary-600" />
          <span className="hidden md:inline">Qwen 2.5 (3B) • BGE-M3</span>
          <span className="md:hidden">Local AI</span>
        </div>


        {/* Status Dot */}
        <div
          className="flex items-center gap-1.5"
          title={isConnected ? 'Backend API connected' : 'Backend API disconnected'}
        >
          <span
            className={`w-2 h-2 rounded-full ${
              isConnected ? 'bg-emerald-500' : 'bg-rose-500 animate-pulse'
            }`}
          />
        </div>
      </div>
    </header>
  );
};
