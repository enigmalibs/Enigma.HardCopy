namespace Enigma.HardCopy.Desktop.Services;

/// <summary>What <see cref="IBackupPdfBuilder"/> is doing.</summary>
public enum BackupStage
{
    /// <summary>The file is being compressed and cut into codes.</summary>
    Encoding,

    /// <summary>The codes are being drawn onto pages.</summary>
    Composing,
}
