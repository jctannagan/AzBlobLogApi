using Microsoft.Extensions.Logging.Abstractions;
using System.Text;
using System.Text.Json;

namespace AzBlobLogApi.Services
{
	public interface ILogService
	{
		Task<PaginatedLogsResponse> GetLogsPaginatedAsync(
		string clientName,
		int pageSize = 30,
		string continuationToken = null,
		CancellationToken cancellationToken = default);
	}
	public class LogService : ILogService
	{
		private readonly IBlobStorageService _blobStorage;

		public LogService(IBlobStorageService blobStorage)
		{
			_blobStorage = blobStorage;
		}

		public async Task<PaginatedLogsResponse> GetLogsPaginatedAsync(
		string clientName,
		int pageSize = 30,
		string continuationToken = null,
		CancellationToken cancellationToken = default)
		{
			var containerName = NormalizeContainerName(clientName);
			var logs = new List<LogModel>();

			// Decode continuation token
			var state = DecodeContinuationToken(continuationToken);

			// Get all blob names sorted (oldest to newest)
			var blobNames = new List<string>();
			await foreach (var blobItem in _blobStorage.ListBlobsAsync(
				containerName,
				prefix: "logs-",
				cancellationToken))
			{
				blobNames.Add(blobItem.Name);
			}

			blobNames.Sort(); // Sorts by date in filename: log-2026-01-19.log, log-2026-01-20.log, etc.

			if (blobNames.Count == 0)
			{
				return new PaginatedLogsResponse
				{
					Logs = new List<LogModel>(),
					ContinuationToken = null,
					HasMore = false,
					PageSize = pageSize,
					ReturnedCount = 0
				};
			}

			// Find starting position
			int startBlobIndex = 0;
			int startRecordIndex = 0;

			if (state != null)
			{
				startBlobIndex = blobNames.IndexOf(state.BlobName);
				if (startBlobIndex == -1)
				{
					// Blob no longer exists (maybe deleted by lifecycle policy)
					// Start from beginning
					startBlobIndex = 0;
				}
				else
				{
					startRecordIndex = state.RecordIndex;
				}
			}

			// Collect logs until we have a full page
			PaginationState nextState = null;

			for (int i = startBlobIndex; i < blobNames.Count && logs.Count < pageSize; i++)
			{
				var blobName = blobNames[i];

				// Download and parse this blob
				using var stream = await _blobStorage.DownloadAsync(
					containerName,
					blobName,
					cancellationToken);

				var blobLogs = await ParseLogEntriesFromStreamAsync(stream, cancellationToken);

				// Determine which records to take from this blob
				int skipCount = (i == startBlobIndex) ? startRecordIndex : 0;
				int takeCount = pageSize - logs.Count;

				var recordsToTake = blobLogs
					.Skip(skipCount)
					.Take(takeCount)
					.ToList();

				logs.AddRange(recordsToTake);

				// Check if we need to continue to next blob or if we're done
				if (logs.Count >= pageSize)
				{
					// Check if there are more records in this blob
					if (skipCount + recordsToTake.Count < blobLogs.Count)
					{
						// More records in current blob
						nextState = new PaginationState
						{
							BlobName = blobName,
							RecordIndex = skipCount + recordsToTake.Count
						};
					}
					else if (i + 1 < blobNames.Count)
					{
						// Move to next blob
						nextState = new PaginationState
						{
							BlobName = blobNames[i + 1],
							RecordIndex = 0
						};
					}
					// else: no more blobs, nextState stays null

					break;
				}
			}

			return new PaginatedLogsResponse
			{
				Logs = logs,
				ContinuationToken = EncodeContinuationToken(nextState),
				HasMore = nextState != null,
				PageSize = pageSize,
				ReturnedCount = logs.Count
			};
		}

		private async Task<List<LogModel>> ParseLogEntriesFromStreamAsync(
			Stream stream,
			CancellationToken cancellationToken)
		{
			var logs = new List<LogModel>();

			using var reader = new StreamReader(stream);
			string line;

			while ((line = await reader.ReadLineAsync(cancellationToken)) != null)
			{
				if (string.IsNullOrWhiteSpace(line)) continue;

				try
				{
					var entry = JsonSerializer.Deserialize<LogModel>(line.Remove(line.Length - 1));
					if (entry != null)
					{
						logs.Add(entry);
					}
				}
				catch (JsonException)
				{
					// Skip malformed lines
				}
			}

			return logs;
		}

		private string EncodeContinuationToken(PaginationState state)
		{
			if (state == null) return null;

			var json = JsonSerializer.Serialize(state);
			var bytes = Encoding.UTF8.GetBytes(json);
			return Convert.ToBase64String(bytes);
		}

		private PaginationState DecodeContinuationToken(string token)
		{
			if (string.IsNullOrEmpty(token)) return null;

			try
			{
				var bytes = Convert.FromBase64String(token);
				var json = Encoding.UTF8.GetString(bytes);
				return JsonSerializer.Deserialize<PaginationState>(json);
			}
			catch
			{
				return null; // Invalid token
			}
		}

		private static string NormalizeContainerName(string clientName)
		{
			var normalized = clientName.ToLowerInvariant()
				.Replace(" ", "-")
				.Replace("_", "-");

			normalized = new string(normalized
				.Where(c => char.IsLetterOrDigit(c) || c == '-')
				.ToArray());

			if (normalized.Length == 0 || !char.IsLetterOrDigit(normalized[0]))
			{
				normalized = "client-" + normalized;
			}

			return $"logs-{normalized}";
		}
	}
}
