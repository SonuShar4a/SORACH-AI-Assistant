import React, { useEffect, useCallback } from 'react';
import { useAppStore } from '../../stores/appStore';
import { useAuthStore } from '../../stores/authStore';
import { Sidebar } from './Sidebar';
import { Topbar } from './Topbar';
import { ChatPage } from '../chat/ChatPage';
import { DocumentsPage } from '../documents/DocumentsPage';
import { conversationService } from '../../services/conversationService';
import { documentService } from '../../services/documentService';
import { checkBackendConnection } from '../../services/api';

export const AppLayout: React.FC = () => {
  const {
    currentTab,
    setCurrentTab,
    activeConversationId,
    setActiveConversationId,
    conversations,
    setConversations,
    documents,
    setDocuments,
    isLoadingDocs,
    setIsLoadingDocs,
    isConnected,
    connectionError,
    setConnectionStatus,
    isSidebarCollapsed,
    isMobileSidebarOpen,
    toggleSidebarCollapse,
    setMobileSidebarOpen,
  } = useAppStore();

  const { clearUser } = useAuthStore();

  // Listen for 401 Unauthorized events from the API client → auto-logout
  useEffect(() => {
    const handler = () => {
      clearUser();
    };
    window.addEventListener('auth:unauthorized', handler);
    return () => window.removeEventListener('auth:unauthorized', handler);
  }, [clearUser]);

  const fetchConversations = useCallback(async () => {
    try {
      const data = await conversationService.getConversations();
      setConversations(data);
    } catch {
      // connection error captured by verifyConnection
    }
  }, [setConversations]);

  const fetchDocuments = useCallback(async (isBackground = false) => {
    if (!isBackground) {
      setIsLoadingDocs(true);
    }
    try {
      const data = await documentService.getDocuments();
      setDocuments(data);
    } catch {
      // connection handled
    } finally {
      if (!isBackground) {
        setIsLoadingDocs(false);
      }
    }
  }, [setDocuments, setIsLoadingDocs]);

  const verifyConnection = useCallback(async () => {
    const status = await checkBackendConnection();
    setConnectionStatus(status.isConnected, status.error);
  }, [setConnectionStatus]);

  // Initial load
  useEffect(() => {
    verifyConnection();
    fetchConversations();
    fetchDocuments();

    // Poll health every 30 seconds
    const interval = setInterval(() => verifyConnection(), 30000);
    return () => clearInterval(interval);
  }, [verifyConnection, fetchConversations, fetchDocuments]);

  // Re-fetch documents when switching to the documents tab
  useEffect(() => {
    if (currentTab === 'documents') {
      fetchDocuments();
    }
  }, [currentTab, fetchDocuments]);

  // Smart polling: actively poll in background every 3s whenever any document is processing or uploaded
  useEffect(() => {
    if (!isConnected) return;

    const hasActiveProcessing = Array.isArray(documents) && documents.some((d) => {
      const s = (d.status || '').toLowerCase();
      return s === 'processing' || s === 'uploaded';
    });

    if (!hasActiveProcessing) return;

    const pollInterval = setInterval(() => {
      fetchDocuments(true);
    }, 6000);

    return () => clearInterval(pollInterval);
  }, [documents, isConnected, fetchDocuments]);

  const handleConversationCreated = useCallback(
    (id: string) => {
      setActiveConversationId(id);
      fetchConversations();
    },
    [setActiveConversationId, fetchConversations]
  );

  return (
    <div className="flex h-screen w-screen overflow-hidden bg-canvas">
      {/* Sidebar */}
      <Sidebar
        currentTab={currentTab}
        onSelectTab={setCurrentTab}
        conversations={conversations}
        activeConversationId={activeConversationId}
        onSelectConversation={(id) => {
          setActiveConversationId(id);
          setCurrentTab('chat');
        }}
        onRefreshConversations={fetchConversations}
        isConnected={isConnected}
        connectionError={connectionError}
        isCollapsed={isSidebarCollapsed}
        onToggleCollapse={toggleSidebarCollapse}
        isMobileOpen={isMobileSidebarOpen}
        onCloseMobile={() => setMobileSidebarOpen(false)}
        onLogout={clearUser}
      />

      {/* Main Workspace Area */}
      <div className="flex-1 flex flex-col min-w-0 h-full overflow-hidden">
        <Topbar
          currentTab={currentTab}
          activeConversationId={activeConversationId}
          activeConversationTitle={Array.isArray(conversations) ? conversations.find((c) => c.id === activeConversationId)?.title : undefined}
          documentCount={Array.isArray(documents) ? documents.length : 0}
          onOpenMobile={() => setMobileSidebarOpen(true)}
          isConnected={isConnected}
        />

        {/* Tab Content with State Preservation */}
        <main className="flex-1 overflow-hidden relative">
          <div className={`h-full w-full ${currentTab === 'chat' ? 'block' : 'hidden'}`}>
            <ChatPage
              activeConversationId={activeConversationId}
              onConversationCreated={handleConversationCreated}
              onRefreshConversations={fetchConversations}
              documentCount={documents.length}
              onNavigateToDocuments={() => setCurrentTab('documents')}
            />
          </div>

          <div className={`h-full w-full overflow-y-auto ${currentTab === 'documents' ? 'block' : 'hidden'}`}>
            <DocumentsPage
              documents={documents}
              isLoading={isLoadingDocs}
              onRefresh={() => {
                fetchDocuments();
                verifyConnection();
              }}
            />
          </div>
        </main>
      </div>
    </div>
  );
};
