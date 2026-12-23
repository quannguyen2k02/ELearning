using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ELearning.API.Filters;

/// <summary>
/// Tắt các value provider đọc form của MVC. Nếu không, MVC sẽ đọc (buffer) toàn bộ body multipart trước khi action chạy
/// (do action có tham số như CancellationToken), khiến action tự đọc luồng bằng MultipartReader chỉ thấy body rỗng
/// ("Unexpected end of Stream"). Dùng cho action nhận file dạng stream.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class DisableFormValueModelBindingAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var factories = context.ValueProviderFactories;
        factories.RemoveType<FormValueProviderFactory>();
        factories.RemoveType<FormFileValueProviderFactory>();
        factories.RemoveType<JQueryFormValueProviderFactory>();
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}
