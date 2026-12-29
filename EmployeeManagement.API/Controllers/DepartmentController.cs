using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.API.Controllers
{
    /// <summary>
    /// Department API Controller — delegates all work to IDepartmentService.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class DepartmentController : ControllerBase
    {
        private readonly IDepartmentService _departmentService;

        public DepartmentController(IDepartmentService departmentService)
        {
            _departmentService = departmentService;
        }

        // GET: api/department
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<DepartmentResponseDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<DepartmentResponseDto>>> GetDepartments(CancellationToken cancellationToken = default)
        {
            var departments = await _departmentService.GetAllAsync(cancellationToken);
            return Ok(departments);
        }

        // GET: api/department/1
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(DepartmentResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<DepartmentResponseDto>> GetDepartmentById(int id, CancellationToken cancellationToken = default)
        {
            var dept = await _departmentService.GetByIdAsync(id, cancellationToken);

            if (dept == null)
                return NotFound(new { message = $"Department with ID {id} was not found." });

            return Ok(dept);
        }

        // POST: api/department
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(typeof(DepartmentResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<DepartmentResponseDto>> CreateDepartment([FromBody] CreateDepartmentDto dto, CancellationToken cancellationToken = default)
        {
            var response = await _departmentService.CreateAsync(dto, cancellationToken);

            return CreatedAtAction(nameof(GetDepartmentById), new { id = response.Id }, response);
        }

        // DELETE: api/department/1
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteDepartment(int id, CancellationToken cancellationToken = default)
        {
            var deleted = await _departmentService.DeleteAsync(id, cancellationToken);

            if (!deleted)
                return NotFound(new { message = $"Department with ID {id} was not found." });

            return NoContent();
        }
    }
}
