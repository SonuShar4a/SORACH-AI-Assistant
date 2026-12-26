using System.Text.RegularExpressions;

namespace AiKnowledgeAssistant.Services
{
	public static class ConversationTitleHelper
	{
		private static readonly Regex PrefixRegex = new(
			@"^(can you (please )?(tell me|explain|clarify)|could you (please )?(tell me|explain)|please (tell me|explain)|what (is|are|was|were) (the|a|an)?|how (do|does|can|could|to) (i|we|one|a user)?|how often (do|does|should) (employees|we|i)?|where (is|are|can i find)|tell me about|explain (the|a|an)?|what about|i want to know|is there any|do we have (a|an)?|hi|hello|hey)\s+",
			RegexOptions.IgnoreCase | RegexOptions.Compiled);

		public static string GenerateTitle(string? question)
		{
			if (string.IsNullOrWhiteSpace(question))
			{
				return "New Conversation";
			}

			// Clean whitespace and common markdown/punctuation
			var clean = question.Trim();

			// Strip code block markers if any
			clean = Regex.Replace(clean, @"```[\s\S]*?```", "", RegexOptions.Compiled);
			clean = Regex.Replace(clean, @"[`#*_~\[\]\(\)\{\}]", "", RegexOptions.Compiled);
			clean = Regex.Replace(clean, @"\s+", " ", RegexOptions.Compiled).Trim();

			// Remove conversational filler prefixes
			var stripped = PrefixRegex.Replace(clean, "").Trim();
			if (!string.IsNullOrWhiteSpace(stripped) && stripped.Length >= 4)
			{
				clean = stripped;
			}

			// Remove trailing punctuation
			clean = clean.TrimEnd('?', '.', '!', ':', ';', ',');

			if (string.IsNullOrWhiteSpace(clean))
			{
				return "New Conversation";
			}

			// Truncate to max 50 characters at word boundary
			if (clean.Length > 50)
			{
				var cut = clean[..50];
				var lastSpace = cut.LastIndexOf(' ');
				clean = (lastSpace > 15 ? cut[..lastSpace] : cut).Trim();
			}

			// Capitalize first letter of words
			clean = ToTitleCase(clean);

			return string.IsNullOrWhiteSpace(clean) ? "New Conversation" : clean;
		}

		private static string ToTitleCase(string text)
		{
			var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
			for (var i = 0; i < words.Length; i++)
			{
				var word = words[i];
				if (word.Length == 1)
				{
					words[i] = word.ToUpperInvariant();
				}
				else
				{
					words[i] = char.ToUpperInvariant(word[0]) + word[1..];
				}
			}
			return string.Join(" ", words);
		}
	}
}
