import React, { useState } from 'react';
import type { DocumentItem, ChunkPreviewResponse } from '../../types/document';
import { DocumentStatusBadge } from './DocumentStatusBadge';
import { Modal } from '../ui/Modal';
import { documentService } from '../../services/documentService';
import { formatFileSize, formatDateTime } from '../../lib/utils';
import { useToast } from '../ui/Toast';
import {
  FileText,
  Trash2,
  RotateCw,
  RefreshCw,
  Eye,
  AlertCircle,
  Play,
  Loader2,
  Download,
} from 'lucide-react';

interface DocumentTableProps {
  documents: DocumentItem[];
  onRefresh: () => void;
  isLoading: boolean;
}

export const DocumentTable: React.FC<DocumentTableProps> = ({
  documents,
  onRefresh,
  isLoading,
}) => {
  // Modal states
  const [deleteTarget, setDeleteTarget] = useState<DocumentItem | null>(null);
  const [actionInProgress, setActionInProgress] = useState<string | null>(null);
  const [chunkPreview, setChunkPreview] = useState<ChunkPreviewResponse | null>(null);
  const [loadingChunks, setLoadingChunks] = useState(false);

  const { success: toastSuccess, error: toastError, info: toastInfo } = useToast();

  const handleDelete = async () => {
    if (!deleteTarget) return;

    setActionInProgress(deleteTarget.id);
    try {
      await documentService.deleteDocument(deleteTarget.id);
      toastSuccess('Document Deleted', `"${deleteTarget.fileName}" was removed.`);
      setDeleteTarget(null);
      onRefresh();
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Failed to delete document.';
      toastError('Delete Failed', msg);
    } finally {
      setActionInProgress(null);
    }
  };

  const handleRetry = async (doc: DocumentItem) => {
    setActionInProgress(doc.id);
    toastInfo('Processing Started', `Retrying extraction & embedding for "${doc.fileName}"…`);
    try {
      await documentService.retryProcessing(doc.id);
      toastSuccess('Processing Complete', `"${doc.fileName}" is now ready for search.`);
      onRefresh();
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Retry processing failed.';
      toastError('Retry Failed', msg);
    } finally {
      setActionInProgress(null);
    }
  };

  const handleReprocess = async (doc: DocumentItem) => {
    setActionInProgress(doc.id);
    toastInfo('Reprocessing Started', `Re-chunking and re-embedding "${doc.fileName}"…`);
    try {
      await documentService.reprocess(doc.id);
      toastSuccess('Reprocessing Complete', `"${doc.fileName}" was reprocessed successfully.`);
      onRefresh();
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Reprocessing failed.';
      toastError('Reprocess Failed', msg);
    } finally {
      setActionInProgress(null);
    }
  };

  const handleProcessUploaded = async (doc: DocumentItem) => {
    setActionInProgress(doc.id);
    toastInfo('Processing Started', `Extracting text & generating embeddings for "${doc.fileName}"…`);
    try {
      await documentService.process(doc.id);
      toastSuccess('Processing Complete', `"${doc.fileName}" is ready.`);
      onRefresh();
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Processing failed.';
      toastError('Processing Failed', msg);
    } finally {
      setActionInProgress(null);
    }
  };

  const handlePreviewChunks = async (doc: DocumentItem) => {
    setLoadingChunks(true);
    try {
      const preview = await documentService.getChunkPreview(doc.id);
      setChunkPreview(preview);
    } catch (err: unknown) {
      const msg = err instanceof Error ? err.message : 'Unable to preview chunks.';
      toastError('Preview Failed', msg);
    } finally {
      setLoadingChunks(false);
    }
  };

  if (documents.length === 0 && !isLoading) {
    return (
      <div className="p-12 text-center bg-white rounded-card border border-slate-200/90 shadow-subtle">
        <div className="w-12 h-12 rounded-xl bg-slate-100 text-slate-400 flex items-center justify-center mx-auto mb-3">
          <FileText className="w-6 h-6" />
        </div>
        <h3 className="text-base font-semibold text-slate-900">No documents found</h3>
        <p className="text-xs text-slate-500 mt-1 max-w-sm mx-auto">
          Upload a company PDF handbook, manual, or policy file above to populate the knowledge library.
        </p>
      </div>
    );
  }

  return (
    <>
      {/* Desktop Table */}
      <div className="hidden lg:block overflow-hidden bg-white rounded-card border border-slate-200/90 shadow-card">
        <table className="min-w-full divide-y divide-slate-100 text-left text-xs">
          <thead className="bg-slate-50/75 text-slate-500 font-semibold uppercase tracking-wider">
            <tr>
              <th className="py-3.5 px-4">Document</th>
              <th className="py-3.5 px-3">Size</th>
              <th className="py-3.5 px-3">Pages</th>
              <th className="py-3.5 px-3">Status</th>
              <th className="py-3.5 px-3">Uploaded</th>
              <th className="py-3.5 px-3">Processed</th>
              <th className="py-3.5 px-4 text-right">Actions</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {documents.map((doc) => {
              const isBusy = actionInProgress === doc.id;
              const normalizedStatus = doc.status.toLowerCase();

              return (
                <tr key={doc.id} className="hover:bg-slate-50/70 transition-colors">
                  {/* File Name & Error */}
                  <td className="py-3.5 px-4">
                    <div className="flex items-center gap-2.5 max-w-xs">
                      <div className="p-2 rounded-lg bg-primary-50 text-primary-600 flex-shrink-0">
                        <FileText className="w-4 h-4" />
                      </div>
                      <div className="min-w-0">
                        <p className="font-semibold text-slate-900 truncate" title={doc.fileName}>
                          {doc.fileName}
                        </p>
                        {doc.errorMessage && (
                          <p
                            className="text-[11px] text-rose-600 truncate flex items-center gap-1 mt-0.5"
                            title={doc.errorMessage}
                          >
                            <AlertCircle className="w-3 h-3 flex-shrink-0" />
                            {doc.errorMessage}
                          </p>
                        )}
                      </div>
                    </div>
                  </td>

                  {/* Size */}
                  <td className="py-3.5 px-3 text-slate-600 font-mono">
                    {formatFileSize(doc.fileSize)}
                  </td>

                  {/* Pages */}
                  <td className="py-3.5 px-3 text-slate-600">
                    {doc.pageCount !== null && doc.pageCount !== undefined ? `${doc.pageCount} pgs` : '—'}
                  </td>

                  {/* Status */}
                  <td className="py-3.5 px-3">
                    <DocumentStatusBadge status={doc.status} />
                  </td>

                  {/* Created At */}
                  <td className="py-3.5 px-3 text-slate-500">
                    {formatDateTime(doc.createdAt)}
                  </td>

                  {/* Processed At */}
                  <td className="py-3.5 px-3 text-slate-500">
                    {doc.processedAt ? formatDateTime(doc.processedAt) : '—'}
                  </td>

                  {/* Actions */}
                  <td className="py-3.5 px-4 text-right">
                    <div className="flex items-center justify-end gap-1.5">
                      {/* Download original PDF */}
                      <button
                        type="button"
                        onClick={async () => {
                          try {
                            await documentService.downloadDocument(doc.id, doc.fileName);
                          } catch {
                            toastError('Download Failed', 'Could not download PDF file.');
                          }
                        }}
                        disabled={isBusy}
                        className="p-1.5 rounded-lg text-slate-500 hover:text-primary-600 hover:bg-slate-100 transition-colors"
                        title="Download PDF"
                        aria-label="Download PDF"
                      >
                        <Download className="w-4 h-4" />
                      </button>

                      {/* Chunks Preview */}
                      <button
                        type="button"
                        onClick={() => handlePreviewChunks(doc)}
                        disabled={isBusy || loadingChunks}
                        className="p-1.5 rounded-lg text-slate-500 hover:text-slate-800 hover:bg-slate-100 transition-colors"
                        title="Preview Document Chunks"
                        aria-label="Preview Document Chunks"
                      >
                        <Eye className="w-4 h-4" />
                      </button>

                      {/* Status-specific triggers */}
                      {normalizedStatus === 'failed' && (
                        <button
                          type="button"
                          onClick={() => handleRetry(doc)}
                          disabled={isBusy}
                          className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md bg-amber-50 hover:bg-amber-100 text-amber-700 font-medium transition-colors border border-amber-200"
                          title="Retry Processing"
                        >
                          {isBusy ? (
                            <Loader2 className="w-3.5 h-3.5 animate-spin" />
                          ) : (
                            <RotateCw className="w-3.5 h-3.5" />
                          )}
                          <span>Retry</span>
                        </button>
                      )}

                      {normalizedStatus === 'ready' && (
                        <button
                          type="button"
                          onClick={() => handleReprocess(doc)}
                          disabled={isBusy}
                          className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md bg-slate-100 hover:bg-slate-200 text-slate-700 font-medium transition-colors"
                          title="Reprocess Document"
                        >
                          {isBusy ? (
                            <Loader2 className="w-3.5 h-3.5 animate-spin" />
                          ) : (
                            <RefreshCw className="w-3.5 h-3.5" />
                          )}
                          <span>Reprocess</span>
                        </button>
                      )}

                      {normalizedStatus === 'uploaded' && (
                        <button
                          type="button"
                          onClick={() => handleProcessUploaded(doc)}
                          disabled={isBusy}
                          className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md bg-primary-50 hover:bg-primary-100 text-primary-700 font-medium transition-colors border border-primary-200"
                          title="Start Indexing"
                        >
                          {isBusy ? (
                            <Loader2 className="w-3.5 h-3.5 animate-spin" />
                          ) : (
                            <Play className="w-3.5 h-3.5" />
                          )}
                          <span>Process</span>
                        </button>
                      )}

                      {/* Delete */}
                      <button
                        type="button"
                        onClick={() => setDeleteTarget(doc)}
                        disabled={isBusy}
                        className="p-1.5 rounded-lg text-slate-400 hover:text-rose-600 hover:bg-rose-50 transition-colors"
                        title="Delete Document"
                        aria-label="Delete document"
                      >
                        <Trash2 className="w-4 h-4" />
                      </button>
                    </div>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>

      {/* Mobile Card List */}
      <div className="lg:hidden space-y-3">
        {documents.map((doc) => {
          const isBusy = actionInProgress === doc.id;
          const normalizedStatus = doc.status.toLowerCase();

          return (
            <div
              key={doc.id}
              className="p-4 bg-white rounded-card border border-slate-200 shadow-sm space-y-3"
            >
              <div className="flex items-start justify-between gap-3">
                <div className="flex items-center gap-2.5 min-w-0">
                  <div className="p-2 rounded-lg bg-primary-50 text-primary-600 flex-shrink-0">
                    <FileText className="w-4 h-4" />
                  </div>
                  <div className="min-w-0">
                    <p className="font-semibold text-slate-900 text-sm truncate" title={doc.fileName}>
                      {doc.fileName}
                    </p>
                    <p className="text-xs text-slate-500 font-mono">
                      {formatFileSize(doc.fileSize)}
                      {doc.pageCount ? ` • ${doc.pageCount} pgs` : ''}
                    </p>
                  </div>
                </div>

                <DocumentStatusBadge status={doc.status} />
              </div>

              {doc.errorMessage && (
                <div className="p-2.5 rounded-lg bg-rose-50 text-rose-700 text-xs flex items-start gap-1.5">
                  <AlertCircle className="w-3.5 h-3.5 text-rose-600 flex-shrink-0 mt-0.5" />
                  <span>{doc.errorMessage}</span>
                </div>
              )}

              <div className="flex items-center justify-between pt-2 border-t border-slate-100 text-xs">
                <span className="text-slate-400">
                  {formatDateTime(doc.createdAt)}
                </span>

                <div className="flex items-center gap-1.5">
                  <button
                    type="button"
                    onClick={() => handlePreviewChunks(doc)}
                    className="p-1.5 text-slate-500 hover:text-slate-800 rounded"
                    aria-label="Preview Chunks"
                  >
                    <Eye className="w-4 h-4" />
                  </button>

                  {normalizedStatus === 'failed' && (
                    <button
                      type="button"
                      onClick={() => handleRetry(doc)}
                      className="px-2 py-1 text-xs font-medium rounded bg-amber-100 text-amber-800"
                    >
                      Retry
                    </button>
                  )}

                  {normalizedStatus === 'ready' && (
                    <button
                      type="button"
                      onClick={() => handleReprocess(doc)}
                      className="px-2 py-1 text-xs font-medium rounded bg-slate-100 text-slate-800"
                    >
                      Reprocess
                    </button>
                  )}

                  {normalizedStatus === 'uploaded' && (
                    <button
                      type="button"
                      onClick={() => handleProcessUploaded(doc)}
                      className="px-2 py-1 text-xs font-medium rounded bg-primary-100 text-primary-800"
                    >
                      Process
                    </button>
                  )}

                  <button
                    type="button"
                    onClick={() => setDeleteTarget(doc)}
                    className="p-1.5 text-slate-400 hover:text-rose-600 rounded"
                    aria-label="Delete Document"
                  >
                    <Trash2 className="w-4 h-4" />
                  </button>
                </div>
              </div>
            </div>
          );
        })}
      </div>

      {/* Delete Confirmation Modal */}
      <Modal
        isOpen={deleteTarget !== null}
        onClose={() => setDeleteTarget(null)}
        title="Delete Document"
        description="Are you sure you want to remove this document from the knowledge base?"
      >
        {deleteTarget && (
          <div className="space-y-4">
            <p className="text-xs text-slate-600 leading-relaxed">
              This action will permanently delete <strong className="text-slate-900">{deleteTarget.fileName}</strong>,
              its text chunks, and embedding vectors from the SQL database. This cannot be undone.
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
                onClick={handleDelete}
                disabled={actionInProgress === deleteTarget.id}
                className="inline-flex items-center gap-1.5 px-3.5 py-1.5 rounded-lg bg-rose-600 hover:bg-rose-700 text-white text-xs font-medium transition-colors disabled:opacity-60"
              >
                {actionInProgress === deleteTarget.id ? (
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

      {/* Chunks Preview Modal */}
      <Modal
        isOpen={chunkPreview !== null}
        onClose={() => setChunkPreview(null)}
        title={chunkPreview ? `Chunks Preview: ${chunkPreview.documentName}` : 'Chunks Preview'}
        description={
          chunkPreview
            ? `${chunkPreview.chunkCount} text chunks extracted across ${chunkPreview.pageCount} pages`
            : ''
        }
        maxWidth="2xl"
      >
        {chunkPreview && (
          <div className="space-y-3 max-h-[60vh] overflow-y-auto pr-1">
            {chunkPreview.chunks.map((chunk, i) => (
              <div
                key={i}
                className="p-3.5 rounded-xl bg-slate-50 border border-slate-200/80 text-xs space-y-1.5"
              >
                <div className="flex items-center justify-between text-[11px] text-slate-500 font-mono">
                  <span className="font-semibold text-primary-700">
                    Chunk #{chunk.chunkIndex !== undefined ? chunk.chunkIndex + 1 : i + 1}
                  </span>
                  <span>
                    {chunk.startPageNumber
                      ? `Page ${chunk.startPageNumber}${
                          chunk.endPageNumber && chunk.endPageNumber !== chunk.startPageNumber
                            ? `–${chunk.endPageNumber}`
                            : ''
                        }`
                      : ''}
                  </span>
                </div>
                <p className="text-slate-700 leading-relaxed whitespace-pre-wrap font-sans text-xs bg-white p-2.5 rounded border border-slate-200/60">
                  {chunk.text}
                </p>
              </div>
            ))}
          </div>
        )}
      </Modal>
    </>
  );
};
