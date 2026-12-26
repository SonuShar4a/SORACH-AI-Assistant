import { request } from './api';
import type { 
  DocumentItem, 
  UploadResponse, 
  DocumentOperationResult, 
  ChunkPreviewResponse 
} from '../types/document';

export const documentService = {
  /**
   * Retrieves list of all documents stored in the database.
   */
  async getDocuments(): Promise<DocumentItem[]> {
    const res = await request<DocumentItem[] | { documents: DocumentItem[] }>('/api/documents', {
      method: 'GET',
    });

    if (Array.isArray(res)) {
      return res;
    }
    if (res && Array.isArray(res.documents)) {
      return res.documents;
    }
    return [];
  },

  /**
   * Retrieves single document metadata by GUID.
   */
  async getDocumentById(id: string): Promise<DocumentItem> {
    return await request<DocumentItem>(`/api/documents/${id}`, {
      method: 'GET',
    });
  },

  /**
   * Downloads original PDF binary for authorized user.
   */
  async downloadDocument(id: string, fileName: string): Promise<void> {
    const response = await fetch(`/api/documents/${id}/download`, {
      method: 'GET',
      headers: {
        Authorization: `Bearer ${localStorage.getItem('jarvis-auth') ? JSON.parse(localStorage.getItem('jarvis-auth')!).state?.user?.token : ''}`,
      },
    });

    if (!response.ok) {
      throw new Error(`Failed to download file: ${response.statusText}`);
    }

    const blob = await response.blob();
    const url = window.URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    window.URL.revokeObjectURL(url);
    document.body.removeChild(a);
  },

  /**
   * Uploads a PDF file using multipart/form-data.
   * Form field name must match backend DTO: 'File'.
   */
  async upload(file: File): Promise<UploadResponse> {
    const formData = new FormData();
    formData.append('File', file, file.name);

    return await request<UploadResponse>('/api/documents', {
      method: 'POST',
      body: formData,
      timeoutMs: 120000,
    });
  },

  /**
   * Deletes a document and its chunks.
   */
  async deleteDocument(id: string): Promise<DocumentOperationResult> {
    return await request<DocumentOperationResult>(`/api/documents/${id}`, {
      method: 'DELETE',
    });
  },

  /**
   * Retries processing for a failed document.
   */
  async retryProcessing(id: string): Promise<DocumentOperationResult> {
    return await request<DocumentOperationResult>(`/api/documents/${id}/retry`, {
      method: 'POST',
      timeoutMs: 300000, // Processing embedding can take time
    });
  },

  /**
   * Reprocesses an already ready document.
   */
  async reprocess(id: string): Promise<DocumentOperationResult> {
    return await request<DocumentOperationResult>(`/api/documents/${id}/reprocess`, {
      method: 'POST',
      timeoutMs: 300000,
    });
  },

  /**
   * Triggers processing for an uploaded document if not yet indexed.
   */
  async process(id: string): Promise<{ documentId: string; status: string }> {
    return await request<{ documentId: string; status: string }>(`/api/document-processing/${id}`, {
      method: 'POST',
      timeoutMs: 300000,
    });
  },

  /**
   * Fetches text chunks preview for a document.
   */
  async getChunkPreview(id: string): Promise<ChunkPreviewResponse> {
    return await request<ChunkPreviewResponse>(`/api/documents/${id}/chunks/preview`, {
      method: 'GET',
    });
  },
};
