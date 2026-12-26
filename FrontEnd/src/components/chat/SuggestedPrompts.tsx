import React from 'react';
import { Sparkles, ArrowRight, UploadCloud, BookOpen } from 'lucide-react';

interface SuggestedPromptsProps {
  onSelectPrompt: (prompt: string) => void;
  documentCount: number;
  onNavigateToDocuments: () => void;
}

export const SuggestedPrompts: React.FC<SuggestedPromptsProps> = ({
  onSelectPrompt,
  documentCount,
  onNavigateToDocuments,
}) => {
  const suggestions = [
    {
      title: 'Company Policies',
      prompt: 'What are the key company policies described in the documents?',
    },
    {
      title: 'Reimbursement Guidelines',
      prompt: 'Summarize the reimbursement and expense guidelines.',
    },
    {
      title: 'Employee Benefits',
      prompt: 'Who is eligible for employee benefits and what are the terms?',
    },
    {
      title: 'Compliance & Requirements',
      prompt: 'What are the important compliance requirements in the documents?',
    },
  ];

  return (
    <div className="flex flex-col items-center justify-center max-w-2xl mx-auto px-4 py-8 text-center animate-in fade-in duration-500">
      {/* Decorative Brand Emblem */}
      <div className="relative mb-6">
        <div className="w-16 h-16 rounded-2xl bg-gradient-to-tr from-primary-600 via-primary-500 to-indigo-400 flex items-center justify-center text-white shadow-float shadow-primary-500/20">
          <Sparkles className="w-8 h-8" />
        </div>
        <div className="absolute -bottom-1 -right-1 w-6 h-6 rounded-full bg-white border-2 border-canvas flex items-center justify-center text-primary-600 shadow-sm">
          <BookOpen className="w-3 h-3" />
        </div>
      </div>

      <h1 className="text-2xl sm:text-3xl font-bold tracking-tight text-slate-900 mb-2">
        Your knowledge, connected.
      </h1>

      <p className="text-slate-500 text-sm sm:text-base max-w-md mx-auto mb-8 leading-relaxed">
        Ask questions about your uploaded documents and get accurate answers grounded strictly in your knowledge base.
      </p>

      {documentCount === 0 ? (
        <div className="w-full p-6 rounded-card bg-white border border-slate-200/90 shadow-card text-left">
          <div className="flex items-start gap-4">
            <div className="p-3 rounded-xl bg-primary-50 text-primary-600">
              <UploadCloud className="w-6 h-6" />
            </div>
            <div className="flex-1">
              <h3 className="text-sm font-semibold text-slate-900">
                Knowledge base is currently empty
              </h3>
              <p className="text-xs text-slate-500 mt-1 leading-relaxed">
                Upload your policy manuals, employee handbooks, or PDF reports in the Documents library so SORACH can index and retrieve information.
              </p>
              <button
                type="button"
                onClick={onNavigateToDocuments}
                className="mt-3.5 inline-flex items-center gap-1.5 px-3.5 py-1.5 rounded-lg bg-primary-600 hover:bg-primary-700 text-white text-xs font-medium transition-colors shadow-sm"
              >
                <span>Go to Knowledge Library</span>
                <ArrowRight className="w-3.5 h-3.5" />
              </button>
            </div>
          </div>
        </div>
      ) : (
        <div className="w-full">
          <div className="flex items-center justify-between mb-3 px-1 text-left">
            <span className="text-xs font-semibold text-slate-500 uppercase tracking-wider">
              Suggested Questions
            </span>
            <span className="text-xs text-slate-400">
              {documentCount} document{documentCount > 1 ? 's' : ''} indexed
            </span>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-left">
            {suggestions.map((item, index) => (
              <button
                key={index}
                type="button"
                onClick={() => onSelectPrompt(item.prompt)}
                className="group p-3.5 rounded-card bg-white hover:bg-slate-50 border border-slate-200/80 hover:border-primary-200 shadow-subtle hover:shadow-card text-left transition-all duration-200 flex flex-col justify-between"
              >
                <span className="text-xs font-semibold text-slate-900 group-hover:text-primary-700 transition-colors">
                  {item.title}
                </span>
                <p className="text-xs text-slate-500 mt-1 line-clamp-2 leading-relaxed">
                  "{item.prompt}"
                </p>
                <div className="mt-2.5 flex items-center gap-1 text-[11px] font-medium text-primary-600 opacity-0 group-hover:opacity-100 transition-opacity">
                  <span>Ask this</span>
                  <ArrowRight className="w-3 h-3 group-hover:translate-x-0.5 transition-transform" />
                </div>
              </button>
            ))}
          </div>
        </div>
      )}
    </div>
  );
};
