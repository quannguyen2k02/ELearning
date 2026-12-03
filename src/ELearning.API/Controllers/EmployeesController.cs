using ELearning.Application.Common.Models;
using ELearning.Application.Employees;
using ELearning.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/employees")]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Manager},{AppRoles.Mentor}")]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _service;
    public EmployeesController(IEmployeeService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<PagedResult<EmployeeDto>>> List([FromQuery] EmployeeQuery query, CancellationToken ct) =>
        Ok(await _service.ListAsync(query, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EmployeeDto>> Get(int id, CancellationToken ct) =>
        Ok(await _service.GetAsync(id, ct));

    [HttpPost, Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<EmployeeDto>> Create(SaveEmployeeRequest request, CancellationToken ct) =>
        Ok(await _service.CreateAsync(request, ct));

    [HttpPut("{id:int}"), Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<EmployeeDto>> Update(int id, SaveEmployeeRequest request, CancellationToken ct) =>
        Ok(await _service.UpdateAsync(id, request, ct));

    [HttpPut("{id:int}/active"), Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> SetActive(int id, SetActiveRequest request, CancellationToken ct)
    {
        await _service.SetActiveAsync(id, request.IsActive, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/reset-password"), Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> ResetPassword(int id, ResetPasswordRequest request, CancellationToken ct)
    {
        await _service.ResetPasswordAsync(id, request.NewPassword, ct);
        return NoContent();
    }
}
