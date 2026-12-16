namespace Gareth.Api.Tests.TestModels;

public record TestQuestFinishRequestViewModel
{
    public long MasterQuestChapterId { get; set; }

    public bool? IsCleared { get; set; }

    public int? ClearTime { get; set; }

    public bool? IsIgnoreExp { get; set; }

    public string? Hdr { get; set; }
}
