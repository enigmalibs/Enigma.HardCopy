using System;
using System.Collections.Generic;
using ZXing;
using ZXing.Common;
using ZXing.Multi.QrCode.Internal;
using ZXing.QrCode.Internal;

namespace Enigma.HardCopy.Core;

/// <summary>
/// Reads every QR symbol of a picture, including those whose size ZXing.Net measures slightly wrong.
/// </summary>
/// <remarks>
/// <para>
/// ZXing.Net locates the three corner marks of a symbol, measures how wide one module is, and derives from it how many
/// modules the symbol has. It then reads the picture on a grid of that size, once, or not at all when no symbol has that
/// size. The symbols of a backup are large, up to 153 modules, and there an error of one per cent is enough: at 600 dpi a
/// perfect scan measures 151. Whether a page reads would depend on its resolution.
/// </para>
/// <para>
/// So this type keeps ZXing.Net's search for the marks, and tries the few sizes nearest to the measured one. Trying is safe:
/// a symbol states its own size and carries its own error correction, so on a wrong grid it does not read at all.
/// </para>
/// </remarks>
internal sealed class SymbolReader : Detector
{
    /// <summary>
    /// How many sizes are tried. A fourth and a fifth found next to nothing more in scans and camera frames, and every one
    /// costs time for each group of marks that is no symbol.
    /// </summary>
    private const int SizesTried = 3;

    private const int MaxVersion = 40;
    private const int ModulesPerVersion = 4;

    /// <summary>A symbol of version <c>v</c> has <c>17 + 4v</c> modules on a side.</summary>
    private const int ModulesBeforeVersion1 = 17;

    /// <summary>From the middle of one corner mark to the middle of the next, a symbol is this much smaller than its side.</summary>
    private const int ModulesOutsideMarks = 7;

    /// <summary>From a symbol's edge to the middle of a corner mark.</summary>
    private const float MarkCentre = 3.5f;

    /// <summary>From the middle of the missing fourth corner mark, along each axis, to the alignment mark near it.</summary>
    private const float AlignmentOffset = 3f;

    private static readonly Dictionary<DecodeHintType, object> _thorough = new() { [DecodeHintType.TRY_HARDER] = true };

    private readonly BitMatrix _picture;
    private readonly Decoder _decoder = new();
    private FinderPatternInfo? _bestMarks;

    private SymbolReader(BitMatrix picture)
        : base(picture)
    {
        _picture = picture;
    }

    /// <summary>Reads every symbol of a picture.</summary>
    /// <param name="source">The picture.</param>
    /// <returns>The text of each symbol, in the order they were found; empty when there is none.</returns>
    /// <remarks>
    /// When no symbol is read, the picture may be a close-up of one that ZXing.Net's search for several does not locate. Its
    /// search for a single one, which settles for the three likeliest marks, then gets a turn.
    /// </remarks>
    internal static IReadOnlyList<string> ReadAll(LuminanceSource source)
    {
        BitMatrix? picture = new HybridBinarizer(source).BlackMatrix;
        if (picture is null)
        {
            return [];
        }

        SymbolReader reader = new(picture);
        IReadOnlyList<string> texts = reader.ReadSeveral();

        return texts.Count == 0 && reader.ReadOne() is { } text ? [text] : texts;
    }

    /// <summary>Takes the marks the search for a single symbol has settled for.</summary>
    /// <returns><see langword="null"/>, because the marks are all that is wanted: ZXing.Net would go on to one size only.</returns>
    protected override DetectorResult? processFinderPatternInfo(FinderPatternInfo info)
    {
        _bestMarks = info;

        return null;
    }

    private string? ReadOne()
    {
        _bestMarks = null;
        detect(_thorough);

        return _bestMarks is null ? null : Read(_bestMarks);
    }

    private IReadOnlyList<string> ReadSeveral()
    {
        List<string> texts = [];

        // Any three marks that could be a symbol are a candidate, so on a full page most of them belong to several symbols.
        // Once a symbol has been read, its marks are spoken for.
        HashSet<ResultPoint> taken = [];
        foreach (FinderPatternInfo marks in new MultiFinderPatternFinder(_picture, null).findMulti(_thorough) ?? [])
        {
            if (taken.Contains(marks.TopLeft) || taken.Contains(marks.TopRight) || taken.Contains(marks.BottomLeft))
            {
                continue;
            }

            if (Read(marks) is { } text)
            {
                texts.Add(text);
                taken.Add(marks.TopLeft);
                taken.Add(marks.TopRight);
                taken.Add(marks.BottomLeft);
            }
        }

        return texts;
    }

    private string? Read(FinderPatternInfo marks)
    {
        float moduleSize = calculateModuleSize(marks.TopLeft, marks.TopRight, marks.BottomLeft);

        // Written this way round because it may be NaN.
        if (!(moduleSize >= 1))
        {
            return null;
        }

        float distance = (ResultPoint.distance(marks.TopLeft, marks.TopRight)
            + ResultPoint.distance(marks.TopLeft, marks.BottomLeft)) / 2;
        float version = ((distance / moduleSize) + ModulesOutsideMarks - ModulesBeforeVersion1) / ModulesPerVersion;
        int nearest = (int)Math.Round(Math.Clamp(version, 1, MaxVersion));
        int towards = version < nearest ? -1 : 1;

        // The nearest one, then its neighbours, beginning on the side the measured size lies.
        for (int attempt = 0; attempt < SizesTried; attempt++)
        {
            int steps = (attempt + 1) / 2;
            int candidate = nearest + (attempt % 2 == 1 ? steps * towards : -steps * towards);
            if (candidate is >= 1 and <= MaxVersion && ReadAs(candidate, marks, distance) is { } text)
            {
                return text;
            }
        }

        return null;
    }

    /// <summary>Reads the picture on the grid a symbol of one version would have between these marks.</summary>
    private string? ReadAs(int version, FinderPatternInfo marks, float distance)
    {
        ResultPoint topLeft = marks.TopLeft;
        ResultPoint topRight = marks.TopRight;
        ResultPoint bottomLeft = marks.BottomLeft;

        int size = ModulesBeforeVersion1 + (ModulesPerVersion * version);
        int modulesBetweenMarks = size - ModulesOutsideMarks;

        // The fourth corner has no mark. It is where a parallelogram puts it, unless the smaller alignment mark near it, which
        // every version but the first has, is found and tells better.
        float cornerX = topRight.X - topLeft.X + bottomLeft.X;
        float cornerY = topRight.Y - topLeft.Y + bottomLeft.Y;
        float cornerOnGrid = size - MarkCentre;
        if (version > 1)
        {
            float share = 1 - (AlignmentOffset / modulesBetweenMarks);
            AlignmentPattern? alignment = FindAlignment(
                distance / modulesBetweenMarks,
                (int)(topLeft.X + (share * (cornerX - topLeft.X))),
                (int)(topLeft.Y + (share * (cornerY - topLeft.Y))));
            if (alignment is not null)
            {
                cornerX = alignment.X;
                cornerY = alignment.Y;
                cornerOnGrid -= AlignmentOffset;
            }
        }

        float farMark = size - MarkCentre;
        PerspectiveTransform grid = PerspectiveTransform.quadrilateralToQuadrilateral(
            MarkCentre, MarkCentre, farMark, MarkCentre, cornerOnGrid, cornerOnGrid, MarkCentre, farMark,
            topLeft.X, topLeft.Y, topRight.X, topRight.Y, cornerX, cornerY, bottomLeft.X, bottomLeft.Y);

        // Null where the grid leaves the picture.
        BitMatrix? modules = GridSampler.Instance.sampleGrid(_picture, size, size, grid);

        return modules is null ? null : _decoder.decode(modules, null)?.Text;
    }

    /// <summary>Looks for the alignment mark around the place it should be, in ever larger surroundings.</summary>
    private AlignmentPattern? FindAlignment(float moduleSize, int x, int y)
    {
        for (int modulesAround = 4; modulesAround <= 16; modulesAround *= 2)
        {
            if (findAlignmentInRegion(moduleSize, x, y, modulesAround) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
