/**
 * appStore.ts
 * Zustand store for global application state.
 * Replaces prop-drilling from AppLayout – any component can read/set state directly.
 */

import { create } from 'zustand';
import type { ConversationItem } from '../types/conversation';
import type { DocumentItem } from '../types/document';

interface AppState {
  // Navigation
  currentTab: 'chat' | 'documents';
  setCurrentTab: (tab: 'chat' | 'documents') => void;

  // Conversations
  activeConversationId: string | null;
  setActiveConversationId: (id: string | null) => void;
  conversations: ConversationItem[];
  setConversations: (conversations: ConversationItem[]) => void;

  // Documents
  documents: DocumentItem[];
  setDocuments: (documents: DocumentItem[]) => void;
  isLoadingDocs: boolean;
  setIsLoadingDocs: (loading: boolean) => void;

  // Connection health
  isConnected: boolean;
  connectionError: string | undefined;
  setConnectionStatus: (isConnected: boolean, error?: string) => void;

  // Sidebar
  isSidebarCollapsed: boolean;
  isMobileSidebarOpen: boolean;
  toggleSidebarCollapse: () => void;
  setMobileSidebarOpen: (open: boolean) => void;
}

export const useAppStore = create<AppState>()((set) => ({
  currentTab: 'chat',
  setCurrentTab: (tab) => set({ currentTab: tab }),

  activeConversationId: null,
  setActiveConversationId: (id) => set({ activeConversationId: id }),

  conversations: [],
  setConversations: (conversations) => set({ conversations }),

  documents: [],
  setDocuments: (documents) => set({ documents }),
  isLoadingDocs: false,
  setIsLoadingDocs: (loading) => set({ isLoadingDocs: loading }),

  isConnected: true,
  connectionError: undefined,
  setConnectionStatus: (isConnected, error) =>
    set({ isConnected, connectionError: error }),

  isSidebarCollapsed: false,
  isMobileSidebarOpen: false,
  toggleSidebarCollapse: () =>
    set((s) => ({ isSidebarCollapsed: !s.isSidebarCollapsed })),
  setMobileSidebarOpen: (open) => set({ isMobileSidebarOpen: open }),
}));
