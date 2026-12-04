using ELearning.Application.Departments;
using ELearning.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/departments")]
[Authorize(Roles = AppRoles.Admin)]
public class DepartmentsController : ControllerBase
{
    private readonly IDepartmentService _service;
    public DepartmentsController(IDepartmentService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<List<DepartmentDto>>> List(CancellationToken ct) =>
        Ok(await _service.ListAsync(ct));

    [HttpPost, Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<DepartmentDto>> Create(SaveDepartmentRequest request, CancellationToken ct) =>
        Ok(await _service.CreateAsync(request, ct));

    [HttpPut("{id:int}"), Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<DepartmentDto>> Update(int id, SaveDepartmentRequest request, CancellationToken ct) =>
        Ok(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:int}"), Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
