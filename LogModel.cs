namespace AzBlobLogApi
{
	public class LogModel
	{
		public DateTime ProcessStartDate { get; set; }
		public DateTime ProcessEndDate { get; set; }
		public List<SalesRep>? SalesRepsAvailable { get; set; }
		public List<SalesRep>? SalesRepsNotAvailable { get; set; }
		public List<Lead>? LeadsAssigned { get; set; }
		public List<Lead>? LeadsNotAssigned { get; set; }
	}

	public class SalesRep
	{
		public Guid SalesRepId { get; set; }
		public required string Name { get; set; }
		public string? Remarks { get; set; }
	}

	public class Lead
	{
		public Guid LeadId { get; set; }
		public required string Name { get; set; }
		public string? Remarks { get; set; }
	}
}
