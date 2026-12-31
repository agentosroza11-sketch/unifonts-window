namespace KhmerProofing.Core.Dictionary;

public enum DictEntrySource
{
    Base,
    User,
    Document
}

public sealed record DictEntry(
    string Word,
    string NormalizedWord,
    string Pos = "",
    string Pronunciation = "",
    string Definition = "",
    int Frequency = 100,
    DictEntrySource Source = DictEntrySource.Base,
    bool IsDeleted = false,
    DateTimeOffset? ModifiedAtUtc = null);
