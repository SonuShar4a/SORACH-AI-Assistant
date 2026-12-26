export type DocumentStatus = 'Uploaded' | 'Processing' | 'Ready' | 'Failed';

export interface DocumentItem {
  id: string;
  fileName: string;
  fileSize: number;
  contentType: string;
  pageCount: number | null;
  status: DocumentStatus;
  errorMessage: string | null;
  createdAt: string;
  updatedAt: string | null;
  processedAt: string | null;
}

export interface UploadResponse {
  id: string;
  fileName: string;
  fileSize: number;
  status: string;
  createdAt: string;
}

export interface DocumentOperationResult {
  message: string;
  id: string;
}

export interface ChunkPreviewResponse {
  documentId: string;
  documentName: string;
  pageCount: number;
  chunkCount: number;
  chunks: Array<{
    id?: string;
    documentId?: string;
    chunkIndex: number;
    text: string;
    startPageNumber?: number;
    endPageNumber?: number;
    tokenCount?: number;
  }>;
}
