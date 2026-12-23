using ELearning.Application.Common.Exceptions;
using ELearning.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ELearning.API.Middleware;

/// <summary>Chuyển exception nghiệp vụ thành ProblemDetails với mã HTTP phù hợp.</summary>
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception ex, CancellationToken ct)
    {
        var (status, title) = ex switch
        {
            DomainException => (StatusCodes.Status400BadRequest, "Yêu cầu không hợp lệ"),
            BadHttpRequestException bad => (bad.StatusCode, "Yêu cầu không hợp lệ"), // vd. vượt giới hạn dung lượng, body bị ngắt giữa chừng
            IOException io when io.Message.Contains("Unexpected end of Stream", StringComparison.OrdinalIgnoreCase)
                => (StatusCodes.Status400BadRequest, "Dữ liệu tải lên bị ngắt giữa chừng (kết nối bị đóng hoặc proxy cắt request)"),
            NotFoundException => (StatusCodes.Status404NotFound, "Không tìm thấy"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Không có quyền"),
            ConflictException => (StatusCodes.Status409Conflict, "Xung đột dữ liệu"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Chưa xác thực"),
            FileNotFoundException => (StatusCodes.Status404NotFound, "Không tìm thấy file"),
            _ => (StatusCodes.Status500InternalServerError, "Lỗi máy chủ")
        };

        if (status == StatusCodes.Status500InternalServerError)
            _logger.LogError(ex, "Unhandled exception");

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = status == StatusCodes.Status500InternalServerError
                ? "Đã xảy ra lỗi không mong muốn."
                : ex.Message
        }, ct);
        return true;
    }
}
