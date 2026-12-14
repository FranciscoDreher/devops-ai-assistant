namespace DevOpsAI.Rag.Application.Configuration;

public sealed class RunbookChatOptions
{
    public const string SectionName = "RunbookChat";

    public int MaxQuestionCharacters { get; init; } = 4_000;

    public void Validate()
    {
        if (MaxQuestionCharacters <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaxQuestionCharacters),
                "The maximum question length must be greater than zero.");
        }
    }
}
