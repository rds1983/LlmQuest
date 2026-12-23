using LlmQuest.Model;

namespace LlmQuest.Data;

public sealed record SaveSlot(string Name, DateTimeOffset? SavedAt, SaveGame? Data, string? Error)
{
	public bool IsReadable => Data is not null;
}
