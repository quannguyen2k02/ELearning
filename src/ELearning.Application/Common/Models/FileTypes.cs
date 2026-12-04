using ELearning.Domain.Enums;

namespace ELearning.Application.Common.Models;

/// <summary>Danh sách đuôi file được phép tải lên (allowlist) và content-type tương ứng.</summary>
public static class FileTypes
{
    private static readonly Dictionary<string, (DocumentKind Kind, string ContentType)> Map =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = (DocumentKind.Pdf, "application/pdf"),

            [".mp4"] = (DocumentKind.Video, "video/mp4"),
            [".webm"] = (DocumentKind.Video, "video/webm"),
            [".mov"] = (DocumentKind.Video, "video/quicktime"),
            [".mkv"] = (DocumentKind.Video, "video/x-matroska"),
            [".avi"] = (DocumentKind.Video, "video/x-msvideo"),

            [".mp3"] = (DocumentKind.Audio, "audio/mpeg"),
            [".wav"] = (DocumentKind.Audio, "audio/wav"),

            [".xls"] = (DocumentKind.Excel, "application/vnd.ms-excel"),
            [".xlsx"] = (DocumentKind.Excel, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"),
            [".xlsm"] = (DocumentKind.Excel, "application/vnd.ms-excel.sheet.macroEnabled.12"),
            [".csv"] = (DocumentKind.Excel, "text/csv"),

            [".doc"] = (DocumentKind.Word, "application/msword"),
            [".docx"] = (DocumentKind.Word, "application/vnd.openxmlformats-officedocument.wordprocessingml.document"),

            [".ppt"] = (DocumentKind.PowerPoint, "application/vnd.ms-powerpoint"),
            [".pptx"] = (DocumentKind.PowerPoint, "application/vnd.openxmlformats-officedocument.presentationml.presentation"),

            [".png"] = (DocumentKind.Image, "image/png"),
            [".jpg"] = (DocumentKind.Image, "image/jpeg"),
            [".jpeg"] = (DocumentKind.Image, "image/jpeg"),
            [".gif"] = (DocumentKind.Image, "image/gif"),

            [".txt"] = (DocumentKind.Text, "text/plain; charset=utf-8"),
            [".zip"] = (DocumentKind.Archive, "application/zip"),
        };

    public static bool TryGet(string extension, out DocumentKind kind, out string contentType)
    {
        if (Map.TryGetValue(extension, out var v))
        {
            kind = v.Kind;
            contentType = v.ContentType;
            return true;
        }
        kind = DocumentKind.Other;
        contentType = "application/octet-stream";
        return false;
    }

    public static IEnumerable<string> AllowedExtensions => Map.Keys;
}
