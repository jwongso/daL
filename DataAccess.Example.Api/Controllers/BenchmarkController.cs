using DataAccess.Example.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DataAccess.Example.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BenchmarkController : ControllerBase
{
    private readonly IBenchmarkService _benchmarkService;
    private readonly ILogger<BenchmarkController> _logger;

    public BenchmarkController(
        IBenchmarkService benchmarkService,
        ILogger<BenchmarkController> logger)
    {
        _benchmarkService = benchmarkService;
        _logger = logger;
    }

    [HttpPost("run")]
    public async Task<ActionResult> RunBenchmark([FromQuery] int recordCount = 1000)
    {
        try
        {
            _logger.LogInformation("Starting benchmark with {RecordCount} records", recordCount);
            var session = await _benchmarkService.RunCompleteBenchmarkAsync(recordCount);

            // Format response to match frontend expectations
            var response = new
            {
                sessionId = session.SessionId.ToString(),
                startedAt = session.StartedAt,
                isComplete = session.IsComplete,
                results = session.Results.Select(r => new
                {
                    databaseProvider = r.DatabaseProvider,
                    operation = r.Operation,
                    recordCount = r.RecordCount,
                    elapsedMilliseconds = r.ElapsedMilliseconds,
                    averageMillisecondsPerRecord = r.AverageMillisecondsPerRecord,
                    executedAt = r.ExecutedAt,
                    success = r.Success,
                    errorMessage = r.ErrorMessage
                })
            };

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Benchmark failed");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpPost("run/{provider}")]
    public async Task<ActionResult> RunProviderBenchmark(
        string provider,
        [FromQuery] int recordCount = 1000)
    {
        try
        {
            await _benchmarkService.InitializeBenchmarkDatabaseAsync(provider);

            var results = new List<object>
            {
                await _benchmarkService.RunInsertBenchmarkAsync(provider, recordCount),
                await _benchmarkService.RunQueryBenchmarkAsync(provider, recordCount),
                await _benchmarkService.RunUpdateBenchmarkAsync(provider, recordCount),
                await _benchmarkService.RunDeleteBenchmarkAsync(provider, recordCount)
            };

            await _benchmarkService.CleanupBenchmarkDatabaseAsync(provider);

            return Ok(results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Benchmark failed for {Provider}", provider);
            return StatusCode(500, new { error = ex.Message });
        }
    }
}
