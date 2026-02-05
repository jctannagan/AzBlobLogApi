namespace AzBlobLogApi
{
	public class PaginatedLogsResponse
	{
		public List<LogModel> Logs { get; set; }
		public string ContinuationToken { get; set; }
		public bool HasMore { get; set; }
		public int PageSize { get; set; }
		public int ReturnedCount { get; set; }
	}

	internal class PaginationState
	{
		public string BlobName { get; set; }
		public int RecordIndex { get; set; }
	}
}
