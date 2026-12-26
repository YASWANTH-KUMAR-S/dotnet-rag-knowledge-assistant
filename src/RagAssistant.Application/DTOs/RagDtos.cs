namespace RagAssistant.Application.DTOs;

public sealed record IngestDocumentRequest(string Title, string Source, string Content);

public sealed record IngestAcceptedResponse(Guid JobId, string Status, string Message);

public sealed record AskQuestionRequest(string Question, int TopK = 3);

public sealed record Citation(Guid DocumentId, string Title, string Source, int ChunkIndex, float Score, string Snippet);

public sealed record AskQuestionResponse(string Answer, string Provider, IReadOnlyList<Citation> Citations);

public sealed record DuplicateCheckRequest(string Content, float Threshold = 0.65f);

public sealed record DuplicateMatch(Guid DocumentId, string Title, string Source, float Similarity);

public sealed record DuplicateCheckResponse(bool HasPotentialDuplicate, float Threshold, IReadOnlyList<DuplicateMatch> Matches);
