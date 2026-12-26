import React, { useState } from 'react';
import type { ConversationItem } from '../../types/conversation';
import { Modal } from '../ui/Modal';
import { conversationService } from '../../services/conversationService';
import { formatRelativeTime } from '../../lib/utils';
import { useToast } from '../ui/Toast';
import { useAuthStore } from '../../stores/authStore';
import {
  MessageSquare,
  Files,
  Plus,
  Trash2,
  Sparkles,
  ChevronLeft,
  ChevronRight,
  Wifi,
  WifiOff,
  Loader2,
  X,
  LogOut,
  User,
} from 'lucide-react';

interface SidebarProps {
  currentTab: 'chat' | 'documents';
  onSelectTab: (tab: 'chat' | 'documents') => void;
  conversations: ConversationItem[];
  activeConversationId: string | null;
  onSelectConversation: (id: string | null) => void;
  onRefreshConversations: () => void;
  isConnected: boolean;
  connectionError?: string;
  isCollapsed: boolean;
  onToggleCollapse: () => void;
  isMobileOpen: boolean;
  onCloseMobile: () => void;
  onLogout: () => void;
}

export const Sidebar: React.FC<SidebarProps> = ({
  currentTab,
  onSelectTab,
  conversations,
  activeConversationId,
  onSelectConversation,
  onRefreshConversations,
  isConnected,
  connectionError,
  isCollapsed,
  onToggleCollapse,
  isMobileOpen,
  onCloseMobile,
  onLogout,
}) => {
  const [deleteTarget, setDeleteTarget] = useState<ConversationItem | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);
  const { success: toastSuccess, error: toastError } = useToast();
  const user = useAuthStore((s) => s.user);

  const handleDeleteConversation = async () => {
    if (!deleteTarget) return;

    setIsDeleting(true);
    try {
      await conversationService.deleteConversation(deleteTarget.id);
      toastSuccess('Conversation Deleted', 'The chat history was removed.');

      // If deleted conversation is currently active, reset to new chat
      if (activeConversationId === deleteTarget.id) {
        onSelectConversation(null);
      }

      setDeleteTarget(null);
      onRefreshConversations();
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to delete conversation.';
      toastError('Delete Failed', msg);
    } finally {
      setIsDeleting(false);
    }
  };

  const content = (
    <div className="flex flex-col h-full text-slate-300">
      {/* Brand Header */}
      <div className="p-4 border-b border-sidebar-border flex items-center justify-between">
        <div className="flex items-center gap-2.5 min-w-0">
          <div className="w-8 h-8 rounded-xl bg-gradient-to-tr from-primary-600 to-indigo-500 text-white flex items-center justify-center flex-shrink-0 shadow-sm">
            <Sparkles className="w-4 h-4" />
          </div>
          {!isCollapsed && (
            <div className="min-w-0">
              <span className="text-sm font-bold text-white tracking-tight block truncate">
                SORACH
              </span>
              <span className="text-[10px] text-slate-400 font-medium block truncate">
                Knowledge Assistant
              </span>
            </div>
          )}
        </div>

        {/* Mobile Close Button */}
        <button
          type="button"
          onClick={onCloseMobile}
          className="lg:hidden p-1 text-slate-400 hover:text-white rounded"
          aria-label="Close navigation"
        >
          <X className="w-5 h-5" />
        </button>
      </div>

      {/* New Chat Action */}
      <div className="p-3">
        <button
          type="button"
          onClick={() => {
            onSelectTab('chat');
            onSelectConversation(null);
            onCloseMobile();
          }}
          className={`w-full flex items-center gap-2.5 px-3 py-2.5 rounded-xl font-medium text-xs transition-all shadow-sm ${
            currentTab === 'chat' && !activeConversationId
              ? 'bg-primary-600 text-white shadow-primary-600/30'
              : 'bg-primary-500/15 text-primary-300 hover:bg-primary-500/25 hover:text-white border border-primary-500/30'
          } ${isCollapsed ? 'justify-center px-2' : ''}`}
          title="Start a new conversation"
        >
          <Plus className="w-4 h-4 flex-shrink-0" />
          {!isCollapsed && <span>New Chat</span>}
        </button>
      </div>

      {/* Main Navigation */}
      <div className="px-3 py-1 space-y-1">
        <button
          type="button"
          onClick={() => {
            onSelectTab('chat');
            onCloseMobile();
          }}
          className={`w-full flex items-center gap-2.5 px-3 py-2 rounded-lg text-xs font-medium transition-colors ${
            currentTab === 'chat'
              ? 'bg-sidebar-active text-white'
              : 'text-slate-400 hover:bg-sidebar-hover hover:text-slate-200'
          } ${isCollapsed ? 'justify-center px-2' : ''}`}
          title="Chat workspace"
        >
          <MessageSquare className="w-4 h-4 flex-shrink-0 text-primary-400" />
          {!isCollapsed && <span>Chat</span>}
        </button>

        <button
          type="button"
          onClick={() => {
            onSelectTab('documents');
            onCloseMobile();
          }}
          className={`w-full flex items-center gap-2.5 px-3 py-2 rounded-lg text-xs font-medium transition-colors ${
            currentTab === 'documents'
              ? 'bg-sidebar-active text-white'
              : 'text-slate-400 hover:bg-sidebar-hover hover:text-slate-200'
          } ${isCollapsed ? 'justify-center px-2' : ''}`}
          title="Documents Library"
        >
          <Files className="w-4 h-4 flex-shrink-0 text-primary-400" />
          {!isCollapsed && <span>Knowledge Documents</span>}
        </button>
      </div>

      {/* Recent Conversations List */}
      {!isCollapsed && (
        <div className="flex-1 flex flex-col min-h-0 mt-3 px-3">
          <div className="flex items-center justify-between py-2 px-1">
            <span className="text-[11px] font-semibold text-slate-500 uppercase tracking-wider">
              Recent Conversations
            </span>
            <span className="text-[10px] text-slate-500 font-mono">
              {conversations.length}
            </span>
          </div>

          <div className="flex-1 overflow-y-auto space-y-1 pr-1 custom-scroll">
            {conversations.length === 0 ? (
              <div className="px-2 py-6 text-center text-xs text-slate-500">
                No conversations yet
              </div>
            ) : (
              conversations.map((conv) => {
                const isActive = currentTab === 'chat' && activeConversationId === conv.id;
                const dateLabel = formatRelativeTime(conv.updatedAt || conv.createdAt);

                return (
                  <div
                    key={conv.id}
                    onClick={() => {
                      onSelectTab('chat');
                      onSelectConversation(conv.id);
                      onCloseMobile();
                    }}
                    className={`group relative flex items-center justify-between p-2 rounded-lg text-xs cursor-pointer transition-colors ${
                      isActive
                        ? 'bg-sidebar-active text-white font-medium border border-sidebar-border'
                        : 'text-slate-400 hover:bg-sidebar-hover hover:text-slate-200'
                    }`}
                  >
                    <div className="flex items-center gap-2 min-w-0 flex-1">
                      <MessageSquare className="w-3.5 h-3.5 flex-shrink-0 text-slate-500 group-hover:text-primary-400" />
                      <div className="min-w-0 flex-1">
                        <span
                          className="block truncate text-xs text-slate-200 group-hover:text-white font-medium"
                          title={conv.title || 'Conversation'}
                        >
                          {conv.title || (conv.messageCount > 0
                            ? `Chat (${conv.messageCount})`
                            : 'New Chat')}
                        </span>
                        <span className="block text-[10px] text-slate-500 mt-0.5">
                          {dateLabel}
                        </span>

                      </div>
                    </div>

                    <button
                      type="button"
                      onClick={(e) => {
                        e.stopPropagation();
                        setDeleteTarget(conv);
                      }}
                      className="opacity-0 group-hover:opacity-100 p-1 text-slate-500 hover:text-rose-400 rounded transition-opacity"
                      title="Delete conversation"
                      aria-label="Delete conversation"
                    >
                      <Trash2 className="w-3.5 h-3.5" />
                    </button>
                  </div>
                );
              })
            )}
          </div>
        </div>
      )}

      {/* Bottom Status & Collapse Bar */}
      <div className="p-3 border-t border-sidebar-border mt-auto space-y-2">
        {/* User info + logout */}
        {!isCollapsed && user && (
          <div className="flex items-center justify-between px-1">
            <div className="flex items-center gap-2 min-w-0">
              <div className="w-6 h-6 rounded-full bg-primary-600 flex items-center justify-center flex-shrink-0">
                <User className="w-3.5 h-3.5 text-white" />
              </div>
              <span className="text-[11px] text-slate-300 truncate font-medium">
                {user.displayName ?? user.username}
              </span>
            </div>
            <button
              type="button"
              onClick={onLogout}
              title="Sign out"
              aria-label="Sign out"
              className="p-1 text-slate-400 hover:text-rose-400 rounded transition-colors"
            >
              <LogOut className="w-3.5 h-3.5" />
            </button>
          </div>
        )}
        {isCollapsed && (
          <button
            type="button"
            onClick={onLogout}
            title="Sign out"
            aria-label="Sign out"
            className="w-full flex items-center justify-center p-1.5 text-slate-400 hover:text-rose-400 rounded transition-colors"
          >
            <LogOut className="w-3.5 h-3.5" />
          </button>
        )}

        <div className="flex items-center justify-between text-xs">
          <div
            className={`flex items-center gap-2 min-w-0 ${
              isCollapsed ? 'justify-center w-full' : ''
            }`}
            title={
              isConnected
                ? 'Backend connected and responding to requests'
                : `Backend offline: ${connectionError || 'Unable to reach ASP.NET Core API'}`
            }
          >
            <span
              className={`w-2 h-2 rounded-full flex-shrink-0 ${
                isConnected ? 'bg-emerald-500' : 'bg-rose-500 animate-pulse'
              }`}
            />
            {!isCollapsed && (
              <span className="text-[11px] text-slate-400 truncate flex items-center gap-1.5">
                {isConnected ? (
                  <>
                    <Wifi className="w-3 h-3 text-emerald-500" />
                    <span>API Online</span>
                  </>
                ) : (
                  <>
                    <WifiOff className="w-3 h-3 text-rose-500" />
                    <span>API Offline</span>
                  </>
                )}
              </span>
            )}
          </div>

          {/* Desktop collapse toggle */}
          <button
            type="button"
            onClick={onToggleCollapse}
            className="hidden lg:flex p-1 text-slate-400 hover:text-white rounded hover:bg-sidebar-hover transition-colors"
            title={isCollapsed ? 'Expand sidebar' : 'Collapse sidebar'}
            aria-label={isCollapsed ? 'Expand sidebar' : 'Collapse sidebar'}
          >
            {isCollapsed ? (
              <ChevronRight className="w-4 h-4" />
            ) : (
              <ChevronLeft className="w-4 h-4" />
            )}
          </button>
        </div>
      </div>
    </div>
  );

  return (
    <>
      {/* Desktop Persistent Sidebar */}
      <aside
        className={`hidden lg:flex flex-col bg-sidebar border-r border-sidebar-border transition-all duration-200 z-30 select-none ${
          isCollapsed ? 'w-16' : 'w-72'
        }`}
      >
        {content}
      </aside>

      {/* Mobile Drawer */}
      {isMobileOpen && (
        <div
          className="fixed inset-0 z-50 lg:hidden bg-slate-900/60 backdrop-blur-sm animate-in fade-in"
          onClick={onCloseMobile}
        >
          <div
            className="fixed inset-y-0 left-0 w-72 bg-sidebar border-r border-sidebar-border shadow-float animate-in slide-in-from-left duration-200"
            onClick={(e) => e.stopPropagation()}
          >
            {content}
          </div>
        </div>
      )}

      {/* Delete Conversation Confirmation Modal */}
      <Modal
        isOpen={deleteTarget !== null}
        onClose={() => setDeleteTarget(null)}
        title="Delete Conversation"
        description="Are you sure you want to delete this conversation?"
      >
        {deleteTarget && (
          <div className="space-y-4">
            <p className="text-xs text-slate-600 leading-relaxed">
              This will remove all associated user and assistant messages permanently from the database.
            </p>

            <div className="flex items-center justify-end gap-2.5 pt-2">
              <button
                type="button"
                onClick={() => setDeleteTarget(null)}
                className="px-3.5 py-1.5 rounded-lg border border-slate-300 text-slate-700 text-xs font-medium hover:bg-slate-50 transition-colors"
              >
                Cancel
              </button>
              <button
                type="button"
                onClick={handleDeleteConversation}
                disabled={isDeleting}
                className="inline-flex items-center gap-1.5 px-3.5 py-1.5 rounded-lg bg-rose-600 hover:bg-rose-700 text-white text-xs font-medium transition-colors disabled:opacity-60"
              >
                {isDeleting ? (
                  <>
                    <Loader2 className="w-3.5 h-3.5 animate-spin" />
                    <span>Deleting…</span>
                  </>
                ) : (
                  <>
                    <Trash2 className="w-3.5 h-3.5" />
                    <span>Confirm Delete</span>
                  </>
                )}
              </button>
            </div>
          </div>
        )}
      </Modal>
    </>
  );
};
