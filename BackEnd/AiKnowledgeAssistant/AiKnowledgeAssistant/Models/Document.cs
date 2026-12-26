using AiKnowledgeAssistant.Models;

namespace AiKnowledgeAssistant.Domains
{
	public class Document
	{
		public Guid Id { get; set; }

		public string FileName { get; set; } = null!;

		public byte[] FileContent { get; set; } = null!;

		public long FileSize { get; set; }

		public string ContentType { get; set; } = null!;

		public int? PageCount { get; set; }

		public DocumentStatus Status { get; set; }

		public string? ErrorMessage { get; set; }

		public string? FileHash { get; set; }

		public DateTime CreatedAt { get; set; }

		public DateTime? UpdatedAt { get; set; }

		public DateTime? ProcessedAt { get; set; }

		public string? UserId { get; set; }
		public AppUser? User { get; set; }

		public ICollection<DocumentChunk> Chunks { get; set; }
			= new List<DocumentChunk>();
	}
}
