import React, { useEffect } from 'react';
import { ToastProvider } from './components/ui/Toast';
import { AppLayout } from './components/layout/AppLayout';
import { AuthPage } from './components/auth/AuthPage';
import { useAuthStore } from './stores/authStore';

export const App: React.FC = () => {
  const { isAuthenticated, isTokenExpired, clearUser } = useAuthStore();

  // On every render check if the stored token is expired.
  // This protects against the user leaving the app open overnight.
  useEffect(() => {
    if (isAuthenticated && isTokenExpired()) {
      clearUser();
    }
  }, [isAuthenticated, isTokenExpired, clearUser]);

  if (!isAuthenticated) {
    return (
      <ToastProvider>
        <AuthPage />
      </ToastProvider>
    );
  }

  return (
    <ToastProvider>
      <AppLayout />
    </ToastProvider>
  );
};

export default App;
