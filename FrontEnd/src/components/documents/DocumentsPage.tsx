import React, { useState } from 'react';
import type { DocumentItem } from '../../types/document';
import { DocumentTable } from './DocumentTable';
import { UploadDropzone } from './UploadDropzone';
import { Modal } from '../ui/Modal';
import { Skeleton } from '../ui/Skeleton';
import {
  Upload,
  Search,
  RefreshCw,
  FileText,
  CheckCircle2,
  AlertCircle,
  Clock,
} from 'lucide-react';

interface DocumentsPageProps {
  documents: DocumentItem[];
  isLoading: boolean;
  onRefresh: () => void;
}

export const DocumentsPage: React.FC<DocumentsPageProps> = ({
  documents,
  isLoading,
  onRefresh,
}) => {
  const [searchQuery, setSearchQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState<string>('all');
  const [isUploadModalOpen, setIsUploadModalOpen] = useState(false);

  // Statistics
  const totalCount = documents.length;
  const readyCount = documents.filter((d) => d.status.toLowerCase() === 'ready').length;
  const processingCount = documents.filter((d) => d.status.toLowerCase() === 'processing').length;
  const failedCount = documents.filter((d) => d.status.toLowerCase() === 'failed').length;

  // Filtered documents
  const filteredDocuments = documents.filter((doc) => {
    const matchesSearch =
      doc.fileName.toLowerCase().includes(searchQuery.toLowerCase()) ||
      (doc.errorMessage && doc.errorMessage.toLowerCase().includes(searchQuery.toLowerCase()));

    const matchesStatus =
      statusFilter === 'all' || doc.status.toLowerCase() === statusFilter.toLowerCase();

    return matchesSearch && matchesStatus;
  });

  return (
    <div className="max-w-6xl mx-auto px-4 sm:px-8 py-8 space-y-8 animate-in fade-in duration-300">
      {/* Top Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900">
            Knowledge Library
          </h1>
          <p className="text-sm text-slate-500 mt-1">
            Manage the PDF documents and policy manuals that ground your AI assistant.
          </p>
        </div>

        <div className="flex items-center gap-2.5">
          <button
            type="button"
            onClick={onRefresh}
            disabled={isLoading}
            className="p-2 rounded-xl bg-white border border-slate-200 text-slate-600 hover:text-slate-900 shadow-subtle hover:bg-slate-50 transition-colors"
            title="Refresh documents list"
            aria-label="Refresh documents list"
          >
            <RefreshCw className={`w-4 h-4 ${isLoading ? 'animate-spin text-primary-600' : ''}`} />
          </button>

          <button
            type="button"
            onClick={() => setIsUploadModalOpen(true)}
            className="inline-flex items-center gap-2 px-4 py-2 rounded-xl bg-primary-600 hover:bg-primary-700 text-white text-xs font-semibold shadow-sm transition-all hover:shadow hover:scale-[1.01]"
          >
            <Upload className="w-4 h-4" />
            <span>Upload PDF</span>
          </button>
        </div>
      </div>

      {/* Metrics Stat Cards */}
      <div className="grid grid-cols-2 sm:grid-cols-4 gap-3.5">
        <div className="p-4 rounded-card bg-white border border-slate-200/90 shadow-subtle flex items-center gap-3">
          <div className="p-2.5 rounded-xl bg-primary-50 text-primary-600">
            <FileText className="w-5 h-5" />
          </div>
          <div>
            <p className="text-xs text-slate-500 font-medium">Total Docs</p>
            <p className="text-lg font-bold text-slate-900">{totalCount}</p>
          </div>
        </div>

        <div className="p-4 rounded-card bg-white border border-slate-200/90 shadow-subtle flex items-center gap-3">
          <div className="p-2.5 rounded-xl bg-emerald-50 text-emerald-600">
            <CheckCircle2 className="w-5 h-5" />
          </div>
          <div>
            <p className="text-xs text-slate-500 font-medium">Ready & Indexed</p>
            <p className="text-lg font-bold text-emerald-700">{readyCount}</p>
          </div>
        </div>

        <div className="p-4 rounded-card bg-white border border-slate-200/90 shadow-subtle flex items-center gap-3">
          <div className="p-2.5 rounded-xl bg-amber-50 text-amber-600">
            <Clock className="w-5 h-5" />
          </div>
          <div>
            <p className="text-xs text-slate-500 font-medium">In Progress</p>
            <p className="text-lg font-bold text-amber-700">{processingCount}</p>
          </div>
        </div>

        <div className="p-4 rounded-card bg-white border border-slate-200/90 shadow-subtle flex items-center gap-3">
          <div className="p-2.5 rounded-xl bg-rose-50 text-rose-600">
            <AlertCircle className="w-5 h-5" />
          </div>
          <div>
            <p className="text-xs text-slate-500 font-medium">Needs Attention</p>
            <p className="text-lg font-bold text-rose-700">{failedCount}</p>
          </div>
        </div>
      </div>

      {/* Search & Filter Bar */}
      <div className="flex flex-col sm:flex-row items-center justify-between gap-3 bg-white p-3 rounded-card border border-slate-200/90 shadow-subtle">
        <div className="relative w-full sm:w-72">
          <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="Search documents…"
            className="w-full pl-9 pr-3 py-1.5 text-xs text-slate-800 placeholder:text-slate-400 bg-slate-50 rounded-lg border border-slate-200 focus:outline-none focus:border-primary-500 focus:bg-white transition-colors"
          />
        </div>

        <div className="flex items-center gap-1.5 w-full sm:w-auto overflow-x-auto pb-1 sm:pb-0">
          {['all', 'ready', 'uploaded', 'failed'].map((st) => (
            <button
              key={st}
              type="button"
              onClick={() => setStatusFilter(st)}
              className={`px-3 py-1 rounded-lg text-xs font-medium capitalize transition-colors flex-shrink-0 ${
                statusFilter === st
                  ? 'bg-slate-900 text-white'
                  : 'bg-slate-100 text-slate-600 hover:bg-slate-200'
              }`}
            >
              {st === 'all' ? 'All Documents' : st}
            </button>
          ))}
        </div>
      </div>

      {/* Documents Table or Skeleton */}
      {isLoading && documents.length === 0 ? (
        <div className="space-y-3">
          <Skeleton className="h-12 w-full rounded-card" />
          <Skeleton className="h-16 w-full rounded-card" />
          <Skeleton className="h-16 w-full rounded-card" />
          <Skeleton className="h-16 w-full rounded-card" />
        </div>
      ) : (
        <DocumentTable
          documents={filteredDocuments}
          onRefresh={onRefresh}
          isLoading={isLoading}
        />
      )}

      {/* Upload Modal */}
      <Modal
        isOpen={isUploadModalOpen}
        onClose={() => setIsUploadModalOpen(false)}
        title="Upload Document to Knowledge Base"
        description="Select a PDF to extract text and generate BGE-M3 vector embeddings."
        maxWidth="lg"
      >
        <UploadDropzone
          onUploadSuccess={() => {
            onRefresh();
            setIsUploadModalOpen(false);
          }}
          onClose={() => setIsUploadModalOpen(false)}
        />
      </Modal>
    </div>
  );
};
