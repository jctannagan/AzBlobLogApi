using AzBlobLogApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AzBlobLogApi.Controllers
{
	public class LogController : Controller
	{
		private readonly ILogService _logService;
		private readonly ILogger<LogController> _logger;

		public LogController(ILogService logService, ILogger<LogController> logger)
		{
			_logService = logService;
			_logger = logger;
		}

		[HttpGet("{clientName}")]
		public async Task<ActionResult<PaginatedLogsResponse>> GetLogs(
		string clientName,
		[FromQuery] int pageSize = 30,
		[FromQuery] string continuationToken = null,
		CancellationToken cancellationToken = default)
		{
			try
			{
				// Validate page size
				if (pageSize < 1 || pageSize > 100)
				{
					return BadRequest("Page size must be between 1 and 100");
				}

				var response = await _logService.GetLogsPaginatedAsync(
					clientName,
					pageSize,
					continuationToken,
					cancellationToken);

				return Ok(response);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error retrieving logs for client: {ClientName}", clientName);
				return StatusCode(500, "An error occurred while retrieving logs");
			}
		}
	}
}
