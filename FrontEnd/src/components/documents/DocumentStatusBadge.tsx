import React from 'react';
import type { DocumentStatus } from '../../types/document';
import { CheckCircle2, AlertCircle, Loader2, FileClock } from 'lucide-react';
import { cn } from '../../lib/utils';

interface DocumentStatusBadgeProps {
  status: DocumentStatus | string;
  className?: string;
  showIcon?: boolean;
}

export const DocumentStatusBadge: React.FC<DocumentStatusBadgeProps> = ({
  status,
  className,
  showIcon = true,
}) => {
  const normalizedStatus = (status || '').toString().toLowerCase();

  switch (normalizedStatus) {
    case 'ready':
      return (
        <span
          className={cn(
            'inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-medium bg-emerald-50 text-emerald-700 border border-emerald-200',
            className
          )}
        >
          {showIcon && <CheckCircle2 className="w-3.5 h-3.5 text-emerald-600" />}
          Ready
        </span>
      );

    case 'processing':
      return (
        <span
          className={cn(
            'inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-medium bg-amber-50 text-amber-700 border border-amber-200',
            className
          )}
        >
          {showIcon && <Loader2 className="w-3.5 h-3.5 text-amber-600 animate-spin" />}
          Processing
        </span>
      );

    case 'failed':
      return (
        <span
          className={cn(
            'inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-medium bg-rose-50 text-rose-700 border border-rose-200',
            className
          )}
        >
          {showIcon && <AlertCircle className="w-3.5 h-3.5 text-rose-600" />}
          Failed
        </span>
      );

    case 'uploaded':
    default:
      return (
        <span
          className={cn(
            'inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-medium bg-slate-100 text-slate-700 border border-slate-200',
            className
          )}
        >
          {showIcon && <FileClock className="w-3.5 h-3.5 text-slate-500" />}
          Uploaded
        </span>
      );
  }
};
