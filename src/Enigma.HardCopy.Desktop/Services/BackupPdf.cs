namespace Enigma.HardCopy.Desktop.Services;

/// <summary>A backup, ready to be written and printed.</summary>
/// <param name="Content">The PDF file's bytes.</param>
/// <param name="CodeCount">How many codes are in it, the metadata code included.</param>
/// <param name="PageCount">How many pages it has.</param>
public sealed record BackupPdf(byte[] Content, int CodeCount, int PageCount);
