import React, { useState, useMemo } from 'react';
import type { ChatSource } from '../../types/chat';
import { FileText, Bookmark, ChevronRight, Eye, Sparkles } from 'lucide-react';
import { Modal } from '../ui/Modal';

interface SourceListProps {
  sources: ChatSource[];
  answerText?: string;
}

export const SourceList: React.FC<SourceListProps> = ({ sources, answerText = '' }) => {
  const [selectedSource, setSelectedSource] = useState<ChatSource | null>(null);

  // Filter sources to prioritize and show only the relevant ones from which the answer was derived
  const filteredSources = useMemo(() => {
    if (!sources || sources.length === 0) return [];

    // 1. If we have answer text, check if the answer indicates no relevant info was found
    const lowerAnswer = answerText.toLowerCase();
    const noAnswerPhrases = [
      'does not specify',
      'does not contain',
      'no specific answer',
      'does not directly relate',
      'not mentioned in',
      'not found in',
      'cannot be answered',
      'not provide enough information',
      'no information available',
      "couldn't find that information",
    ];
    if (noAnswerPhrases.some((phrase) => lowerAnswer.includes(phrase))) {
      return [];
    }

    // Check if pages are mentioned (e.g. "page 9", "pages 9-12", "section ...")
    const pageRegex = /pages?\s*(\d+)(?:[–-](\d+))?/gi;
    const mentionedPages = new Set<number>();
    let match: RegExpExecArray | null;
    while ((match = pageRegex.exec(lowerAnswer)) !== null) {
      const p1 = parseInt(match[1], 10);
      if (!isNaN(p1)) mentionedPages.add(p1);
      if (match[2]) {
        const p2 = parseInt(match[2], 10);
        if (!isNaN(p2)) {
          for (let p = Math.min(p1, p2); p <= Math.max(p1, p2); p++) {
            mentionedPages.add(p);
          }
        }
      }
    }

    // Score sources by answer grounding
    const scored = sources.map((s) => {
      let groundScore = s.similarity || 0;

      // Bonus if page is explicitly mentioned in the answer
      if (s.startPageNumber && mentionedPages.has(s.startPageNumber)) {
        groundScore += 0.5;
      }
      if (s.endPageNumber && mentionedPages.has(s.endPageNumber)) {
        groundScore += 0.5;
      }

      // Bonus if section title is mentioned
      if (s.sectionTitle && lowerAnswer.includes(s.sectionTitle.toLowerCase().trim())) {
        groundScore += 0.4;
      }

      // Check text chunk overlap with answer sentences
      if (s.text && s.text.length > 30) {
        // Sample distinct key phrases or sentences from chunk
        const chunkWords = s.text.toLowerCase().match(/\b[a-z]{4,}\b/g) || [];
        const uniqueChunkWords = Array.from(new Set(chunkWords));
        if (uniqueChunkWords.length > 0) {
          let hits = 0;
          for (const w of uniqueChunkWords) {
            if (lowerAnswer.includes(w)) hits++;
          }
          const overlap = hits / Math.min(uniqueChunkWords.length, 50);
          groundScore += overlap * 0.4;
        }
      }

      return { source: s, groundScore };
    });

    // Sort descending by calculated grounding score
    scored.sort((a, b) => b.groundScore - a.groundScore);

    // Show only the top-grounded source that the answer was derived from
    return scored.length > 0 ? [scored[0].source] : [];
  }, [sources, answerText]);

  if (!filteredSources || filteredSources.length === 0) return null;

  return (
    <>
      <div className="mt-4 pt-3.5 border-t border-slate-100/90">
        <div className="flex items-center justify-between mb-2.5">
          <div className="flex items-center gap-1.5 text-xs font-semibold uppercase tracking-wider text-slate-500">
            <Bookmark className="w-3.5 h-3.5 text-primary-500" />
            <span>Answer Sources ({filteredSources.length})</span>
          </div>
          <span className="text-[11px] text-slate-400 flex items-center gap-1">
            <Sparkles className="w-3 h-3 text-amber-500" /> Click source to view excerpt
          </span>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
          {filteredSources.map((source, idx) => {
            const hasPage = source.startPageNumber !== null && source.startPageNumber !== undefined;
            const isPageRange =
              hasPage &&
              source.endPageNumber !== null &&
              source.endPageNumber !== undefined &&
              source.endPageNumber !== source.startPageNumber;

            const similarityPercent =
              source.similarity > 0
                ? `${Math.round(source.similarity * 100)}% match`
                : null;

            return (
              <button
                type="button"
                key={`${source.documentId}-${idx}`}
                onClick={() => setSelectedSource(source)}
                className="group flex items-start gap-2.5 p-2.5 rounded-lg bg-slate-50/90 hover:bg-primary-50/60 border border-slate-200/80 hover:border-primary-300 text-xs text-left transition-all duration-150 shadow-sm hover:shadow"
              >
                <div className="p-1.5 rounded bg-white text-primary-600 group-hover:bg-primary-600 group-hover:text-white shadow-sm border border-slate-100 flex-shrink-0 mt-0.5 transition-colors">
                  <FileText className="w-3.5 h-3.5" />
                </div>

                <div className="flex-1 min-w-0">
                  <p
                    className="font-medium text-slate-800 group-hover:text-primary-900 truncate"
                    title={source.fileName}
                  >
                    {source.fileName || 'Document'}
                  </p>

                  {source.sectionTitle && (
                    <p className="text-[11px] text-slate-500 truncate mt-0.5">
                      {source.sectionTitle}
                    </p>
                  )}

                  <div className="flex items-center gap-2 mt-1 text-[11px] text-slate-500">
                    {hasPage && (
                      <span className="font-medium text-slate-600 bg-white px-1.5 py-0.5 rounded border border-slate-200/60">
                        {isPageRange
                          ? `Pages ${source.startPageNumber}–${source.endPageNumber}`
                          : `Page ${source.startPageNumber}`}
                      </span>
                    )}

                    {similarityPercent && (
                      <span className="text-primary-600 font-medium">
                        {similarityPercent}
                      </span>
                    )}
                  </div>
                </div>

                <ChevronRight className="w-4 h-4 text-slate-400 group-hover:text-primary-600 group-hover:translate-x-0.5 transition-all flex-shrink-0 mt-1" />
              </button>
            );
          })}
        </div>
      </div>

      {/* Source Detail Modal */}
      {selectedSource && (
        <Modal
          isOpen={selectedSource !== null}
          onClose={() => setSelectedSource(null)}
          title={selectedSource.fileName || 'Source Document Excerpt'}
          description={
            selectedSource.startPageNumber
              ? selectedSource.endPageNumber &&
                selectedSource.endPageNumber !== selectedSource.startPageNumber
                ? `Pages ${selectedSource.startPageNumber}–${selectedSource.endPageNumber}`
                : `Page ${selectedSource.startPageNumber}`
              : 'Grounded Passage'
          }
          maxWidth="2xl"
        >
          <div className="space-y-4">
            {selectedSource.sectionTitle && (
              <div className="p-2.5 rounded-lg bg-primary-50/80 border border-primary-100 text-xs">
                <span className="font-semibold text-primary-900">Section: </span>
                <span className="text-primary-800">{selectedSource.sectionTitle}</span>
              </div>
            )}

            <div>
              <div className="flex items-center justify-between mb-1.5 text-xs text-slate-500">
                <span className="font-medium flex items-center gap-1.5">
                  <Eye className="w-3.5 h-3.5 text-primary-600" />
                  Exact Context Excerpt Used For Answer
                </span>
                {selectedSource.similarity > 0 && (
                  <span className="font-mono text-primary-600">
                    {Math.round(selectedSource.similarity * 100)}% relevance match
                  </span>
                )}
              </div>

              <div className="p-4 rounded-xl bg-slate-50 border border-slate-200/90 font-mono text-xs text-slate-800 leading-relaxed max-h-[50vh] overflow-y-auto whitespace-pre-wrap select-text">
                {selectedSource.text ||
                  'Content was extracted from the referenced pages of this document.'}
              </div>
            </div>

            <div className="flex justify-end pt-2">
              <button
                type="button"
                onClick={() => setSelectedSource(null)}
                className="px-4 py-1.5 rounded-lg bg-slate-900 hover:bg-slate-800 text-white text-xs font-medium transition-colors"
              >
                Close
              </button>
            </div>
          </div>
        </Modal>
      )}
    </>
  );
};
