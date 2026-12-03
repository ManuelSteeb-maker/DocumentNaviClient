using MudBlazor;
using Razor.Components.DocumentViewer;
using Razor.Components.HighlightedTextView;
using System.Buffers;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using DocumentNavi.Models.Crm.DocumentExtraction;

namespace DocumentNavi.Models.Crm.DocumentReview;

/// <summary>Pure adapter between backend layout data and domain-independent framework controls.</summary>
public static class DocumentReviewMapping
{
    private static readonly ConcurrentDictionary<string, Regex> PathMatchRegexCache = new(StringComparer.Ordinal);

    /// <summary>Returns a collision-free field identity shared by all three selection controls.</summary>
    public static string Key(ReadDocumentExtractedFieldDto field) => field.Id.ToString("D");

    /// <summary>Resolves per-field definitions before exact and wildcard extraction-wide paths.</summary>
    public static ReadDocumentFieldDefinitionDto? Definition(ReadDocumentExtractionDto extraction, ReadDocumentExtractedFieldDto field)
    {
        if (field.Definition is { } directDefinition)
        {
            return directDefinition;
        }

        var fieldKey = field.FieldKey;
        var definitions = extraction.FieldDefinitions;

        for (var i = 0; i < definitions.Count; i++)
        {
            var candidate = definitions[i];
            if (candidate.FieldKey.Equals(fieldKey, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        ReadDocumentFieldDefinitionDto? best = null;
        var bestWildcardCount = int.MaxValue;
        var bestLength = -1;
        var canonicalFieldKey = CanonicalPath(fieldKey);

        for (var i = 0; i < definitions.Count; i++)
        {
            var candidate = definitions[i];
            var candidateFieldKey = candidate.FieldKey;
            if (!MatchesPath(candidateFieldKey, canonicalFieldKey, isCanonicalPath: true))
            {
                continue;
            }

            var wildcardCount = CountWildcards(candidateFieldKey);
            if (wildcardCount > bestWildcardCount)
            {
                continue;
            }

            var candidateLength = candidateFieldKey.Length;
            if (wildcardCount < bestWildcardCount || candidateLength > bestLength)
            {
                best = candidate;
                bestWildcardCount = wildcardCount;
                bestLength = candidateLength;
            }
        }

        return best;
    }

    private static int CountWildcards(string value)
    {
        var count = 0;
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '*')
            {
                count++;
            }
        }

        return count;
    }

    private static bool MatchesPath(string definition, string path) =>
        MatchesPath(definition, CanonicalPath(path), isCanonicalPath: true);

    private static bool MatchesPath(string definition, string path, bool isCanonicalPath)
    {
        var regex = PathMatchRegexCache.GetOrAdd(definition, key =>
        {
            var pattern = Regex.Escape(CanonicalPath(key)).Replace(@"\*", @"[^.]+", StringComparison.Ordinal);
            return new Regex($@"\A{pattern}\z", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
        });

        return regex.IsMatch(isCanonicalPath ? path : CanonicalPath(path));
    }

    private static string CanonicalPath(string value)
    {
        if (string.IsNullOrEmpty(value) || value.IndexOf('[', StringComparison.Ordinal) < 0)
        {
            return value;
        }

        var pool = ArrayPool<char>.Shared;
        var buffer = pool.Rent(value.Length + 8);
        var length = 0;

        try
        {
            void EnsureCapacity(int requiredLength)
            {
                if (requiredLength <= buffer.Length)
                {
                    return;
                }

                var expanded = pool.Rent(Math.Max(requiredLength, buffer.Length * 2));
                buffer.AsSpan(0, length).CopyTo(expanded);
                pool.Return(buffer);
                buffer = expanded;
            }

            for (var i = 0; i < value.Length; i++)
            {
                if (value[i] != '[')
                {
                    EnsureCapacity(length + 1);
                    buffer[length++] = value[i];
                    continue;
                }

                var end = value.IndexOf(']', i + 1);
                if (end < 0)
                {
                    var remainingLength = value.Length - i;
                    EnsureCapacity(length + remainingLength);
                    value.AsSpan(i).CopyTo(buffer.AsSpan(length));
                    length += remainingLength;
                    break;
                }

                EnsureCapacity(length + 1);
                buffer[length++] = '.';
                if (end == i + 1)
                {
                    EnsureCapacity(length + 1);
                    buffer[length++] = '*';
                }
                else
                {
                    var segmentLength = end - i - 1;
                    EnsureCapacity(length + segmentLength);
                    value.AsSpan(i + 1, segmentLength).CopyTo(buffer.AsSpan(length));
                    length += segmentLength;
                }
                i = end;
            }

            return new string(buffer, 0, length);
        }
        finally
        {
            pool.Return(buffer);
        }
    }

    /// <summary>Uses backend label keys rather than introducing a field-name translation catalogue.</summary>
    public static string Label(ReadDocumentExtractionDto extraction, ReadDocumentExtractedFieldDto field) =>
        field.LabelKey ?? Definition(extraction, field)?.LabelKey ?? field.FieldKey;

    /// <summary>Combines field hints with matching extraction-wide hints.</summary>
    public static IEnumerable<DocumentReviewHint> Hints(ReadDocumentExtractionDto extraction, ReadDocumentExtractedFieldDto field) =>
        field.Hints.Concat(extraction.Hints.Where(h => h.FieldKey == field.FieldKey));

    /// <summary>Errors and warnings override confirmed/high-confidence styling; unknown confidence needs review.</summary>
    public static Severity Severity(ReadDocumentExtractionDto extraction, ReadDocumentExtractedFieldDto field, decimal threshold = .85m)
    {
        var hints = Hints(extraction, field).ToArray();
        if (hints.Any(h => h.Severity == DocumentReviewHintSeverity.Error)) return MudBlazor.Severity.Error;
        if (hints.Any(h => h.Severity == DocumentReviewHintSeverity.Warning)) return MudBlazor.Severity.Warning;
        return field.IsEdited || field.IsConfirmed || field.Confidence >= threshold ? MudBlazor.Severity.Success : MudBlazor.Severity.Warning;
    }

    /// <summary>Normalizes polygons using actual page sizes, allowing any backend unit without guessing inches.</summary>
    public static IReadOnlyList<DocumentOverlay> Overlays(ReadDocumentExtractionDto extraction, decimal threshold = .85m)
    {
        var overlays = new List<(DocumentOverlay Overlay, double Area, int Index)>();
        var pages = extraction.Pages ?? [];
        var index = 0;

        foreach (var field in extraction.Fields)
            foreach (var region in field.Regions ?? [])
            {
                var page = pages.FirstOrDefault(p => p.PageNumber == region.PageNumber);
                if (page is null || page.PageNumber < 1 || !double.IsFinite(page.Width) || !double.IsFinite(page.Height)
                    || page.Width <= 0 || page.Height <= 0 || region.Polygon.Count < 6 || region.Polygon.Count % 2 != 0
                    || region.Polygon.Any(p => !double.IsFinite(p))) continue;
                var points = Enumerable.Range(0, region.Polygon.Count / 2)
                    .Select(i => new DocumentPoint(region.Polygon[i * 2] / page.Width, region.Polygon[i * 2 + 1] / page.Height)).ToArray();
                if (points.Any(p => p.X is < 0 or > 1 || p.Y is < 0 or > 1)) continue;

                overlays.Add((new DocumentOverlay
                {
                    Key = Key(field),
                    PageNumber = region.PageNumber,
                    PageWidth = 1,
                    PageHeight = 1,
                    Unit = DocumentOverlayUnit.Pixel,
                    Polygon = points,
                    Label = Label(extraction, field),
                    Severity = Severity(extraction, field, threshold) switch
                    {
                        MudBlazor.Severity.Error => DocumentOverlaySeverity.Error,
                        MudBlazor.Severity.Warning => DocumentOverlaySeverity.Warning,
                        MudBlazor.Severity.Success => DocumentOverlaySeverity.Success,
                        _ => DocumentOverlaySeverity.Info
                    }
                }, PolygonArea(points), index++));
            }

        return [.. overlays.OrderByDescending(item => item.Area).ThenBy(item => item.Index).Select(item => item.Overlay)];
    }

    private static double PolygonArea(DocumentPoint[] points)
    {
        if (points.Length < 3)
        {
            return 0;
        }

        var area = 0d;
        for (var i = 0; i < points.Length; i++)
        {
            var next = (i + 1) % points.Length;
            area += points[i].X * points[next].Y - points[next].X * points[i].Y;
        }

        return Math.Abs(area) * 0.5d;
    }

    /// <summary>Maps valid spans into unmodified AnalysisContent; OCR fallback text cannot be used with these offsets.</summary>
    public static IReadOnlyList<TextHighlight> Highlights(ReadDocumentExtractionDto extraction, decimal threshold = .85m)
    {
        var contentLength = extraction.AnalysisContent?.Length ?? 0;

        return [.. extraction.Fields
            .SelectMany(field => ValidSpans(field, contentLength)
                .Select(span => new TextHighlight(
                    Key(field),
                    span.Offset,
                    span.Length,
                    Severity(extraction, field, threshold),
                    Label(extraction, field))))];
    }

    private static IEnumerable<DocumentFieldSpanDto> ValidSpans(ReadDocumentExtractedFieldDto field, int contentLength)
    {
        if (field.Spans is { Count: > 0 })
        {
            return field.Spans.Where(span => span.Offset >= 0 && span.Length > 0 && span.Offset < contentLength);
        }

        if (field.SpanOffset is >= 0 && field.SpanLength is > 0 && field.SpanOffset < contentLength)
        {
            return [new DocumentFieldSpanDto { Offset = field.SpanOffset.Value, Length = field.SpanLength.Value }];
        }

        return [];
    }

    /// <summary>Builds parent relationships from IDs first and paths second while rejecting cyclic data.</summary>
    public static IReadOnlyDictionary<Guid, Guid?> Parents(ReadDocumentExtractionDto extraction)
    {
        var fields = extraction.Fields.ToDictionary(f => f.Id);
        var result = new Dictionary<Guid, Guid?>();
        foreach (var field in fields.Values)
        {
            var parent = field.ParentFieldId is { } id && fields.ContainsKey(id) ? id :
                extraction.Fields.FirstOrDefault(f => f.FieldKey == field.ParentPath
                    || f.Path == field.ParentPath)?.Id;
            var visited = new HashSet<Guid> { field.Id };
            for (var current = parent; current is { } key && fields.TryGetValue(key, out var ancestor); current = ancestor.ParentFieldId)
            {
                if (!visited.Add(key)) { parent = null; break; }
            }
            result[field.Id] = parent;
        }

        foreach (var root in extraction.Fields)
        {
            LinkChildren(root, root.Id);
        }

        void LinkChildren(ReadDocumentExtractedFieldDto parent, Guid parentId)
        {
            foreach (var child in parent.Children)
            {
                if (fields.ContainsKey(child.Id))
                {
                    if (!result.TryGetValue(child.Id, out Guid? value1) || value1 is null)
                        result[child.Id] = parentId;
                }
                LinkChildren(child, child.Id);
            }
        }

        // Path-only cycles also need to be broken before passing the hierarchy to TreeList.
        foreach (var id in result.Keys.ToArray())
        {
            var seen = new HashSet<Guid> { id };
            for (var parent = result[id]; parent is { } key; parent = result.GetValueOrDefault(key))
                if (!seen.Add(key)) { result[id] = null; break; }
        }
        return result;
    }
}
