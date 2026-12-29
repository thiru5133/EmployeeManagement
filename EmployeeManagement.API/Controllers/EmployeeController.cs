using EmployeeManagement.API.DTOs;
using EmployeeManagement.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagement.API.Controllers
{
    /// <summary>
    /// Employee API Controller — thin HTTP layer delegating to IEmployeeService and IBlobStorageService.
    /// ASP.NET Core binds HttpContext.RequestAborted to CancellationToken automatically.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class EmployeeController : ControllerBase
    {
        private readonly IEmployeeService _employeeService;
        private readonly IBlobStorageService _blobStorageService;

        public EmployeeController(
            IEmployeeService employeeService,
            IBlobStorageService blobStorageService)
        {
            _employeeService = employeeService;
            _blobStorageService = blobStorageService;
        }

        // GET: api/employee
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<EmployeeResponseDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<EmployeeResponseDto>>> GetEmployees(CancellationToken cancellationToken = default)
        {
            var employees = await _employeeService.GetAllAsync(cancellationToken);
            return Ok(employees);
        }

        // GET: api/employee/paged?page=1&pageSize=10&department=IT&sortBy=salary&isDescending=true
        [HttpGet("paged")]
        [ProducesResponseType(typeof(PagedResult<EmployeeResponseDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<EmployeeResponseDto>>> GetPagedEmployees([FromQuery] EmployeeQueryParameters parameters, CancellationToken cancellationToken = default)
        {
            var result = await _employeeService.GetPagedAsync(parameters, cancellationToken);
            return Ok(result);
        }

        // GET: api/employee/1
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(EmployeeResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<EmployeeResponseDto>> GetEmployeeById(int id, CancellationToken cancellationToken = default)
        {
            var employee = await _employeeService.GetByIdAsync(id, cancellationToken);

            if (employee == null)
                return NotFound(new { message = $"Employee with ID {id} was not found." });

            return Ok(employee);
        }

        // POST: api/employee
        [HttpPost]
        [Authorize]
        [ProducesResponseType(typeof(EmployeeResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<EmployeeResponseDto>> CreateEmployee([FromBody] CreateEmployeeDto dto, CancellationToken cancellationToken = default)
        {
            var created = await _employeeService.CreateAsync(dto, cancellationToken);

            return CreatedAtAction(nameof(GetEmployeeById), new { id = created.Id }, created);
        }

        // PUT: api/employee/1
        [HttpPut("{id:int}")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateEmployee(int id, [FromBody] UpdateEmployeeDto dto, CancellationToken cancellationToken = default)
        {
            var updated = await _employeeService.UpdateAsync(id, dto, cancellationToken);

            if (!updated)
                return NotFound(new { message = $"Employee with ID {id} was not found." });

            return NoContent();
        }

        // DELETE: api/employee/1
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteEmployee(int id, CancellationToken cancellationToken = default)
        {
            var deleted = await _employeeService.DeleteAsync(id, cancellationToken);

            if (!deleted)
                return NotFound(new { message = $"Employee with ID {id} was not found." });

            return NoContent();
        }

        // ── Azure Blob Storage Avatar Endpoints ──────────────────────────────────

        // POST: api/employee/1/avatar
        [HttpPost("{id:int}/avatar")]
        [Authorize]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(BlobStorageService.MaxAvatarSizeBytes + 1024 * 1024)]
        [ProducesResponseType(typeof(AvatarUploadResult), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AvatarUploadResult>> UploadAvatar(
            int id,
            IFormFile file,
            CancellationToken cancellationToken = default)
        {
            var employee = await _employeeService.GetByIdAsync(id, cancellationToken);
            if (employee is null)
                return NotFound(new { message = $"Employee with ID {id} was not found." });

            if (file is null || file.Length == 0)
                return BadRequest(new { message = "Please select a non-empty image file." });

            await using var stream = file.OpenReadStream();
            var result = await _blobStorageService.UploadEmployeeAvatarAsync(
                id,
                stream,
                file.ContentType,
                file.Length,
                cancellationToken);

            return Ok(result);
        }

        // GET: api/employee/1/avatar
        [HttpGet("{id:int}/avatar")]
        [Produces("image/jpeg", "image/png", "image/webp", "application/json")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetAvatar(int id, CancellationToken cancellationToken = default)
        {
            var avatar = await _blobStorageService.DownloadEmployeeAvatarAsync(id, cancellationToken);
            if (avatar is null)
                return NotFound(new { message = $"No avatar found for employee {id}." });

            return File(avatar.Content, avatar.ContentType, avatar.FileName);
        }

        // DELETE: api/employee/1/avatar
        [HttpDelete("{id:int}/avatar")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteAvatar(int id, CancellationToken cancellationToken = default)
        {
            var deleted = await _blobStorageService.DeleteEmployeeAvatarAsync(id, cancellationToken);
            if (!deleted)
                return NotFound(new { message = $"No avatar found for employee {id}." });

            return NoContent();
        }
    }
}
