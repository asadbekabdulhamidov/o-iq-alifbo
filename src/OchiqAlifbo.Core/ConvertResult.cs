namespace OchiqAlifbo.Core;

public sealed record ConvertResult(string Text, Script Target, bool Changed, bool Truncated);
