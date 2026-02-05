using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using System.Runtime.CompilerServices;

namespace AzBlobLogApi.Services
{
	public interface IBlobStorageService 
	{
		Task<Stream> DownloadAsync(
		string containerName,
		string blobName,
		CancellationToken cancellationToken = default);

		Task<bool> ExistsAsync(
		string containerName,
		string blobName,
		CancellationToken cancellationToken = default);

		IAsyncEnumerable<BlobItem> ListBlobsAsync(
		string containerName,
		string prefix = null,
		CancellationToken cancellationToken = default);

		Task<BlobContainerClient> GetContainerClientAsync(
		string containerName,
		bool ensureExists = true,
		CancellationToken cancellationToken = default);
	}
	public class BlobStorageService : IBlobStorageService
	{
		private readonly BlobServiceClient _blobServiceClient;

		public BlobStorageService(BlobServiceClient blobServiceClient)
		{
			_blobServiceClient = blobServiceClient;
		}

		public async Task<Stream> DownloadAsync(string containerName, string blobName, CancellationToken cancellationToken = default)
		{
			var containerClient = await GetContainerClientAsync(
			containerName, ensureExists: false, cancellationToken);
			var blobClient = containerClient.GetBlobClient(blobName);

			var response = await blobClient.OpenReadAsync(
				new BlobOpenReadOptions(false),
				cancellationToken);

			return response;
		}

		public async Task<bool> ExistsAsync(string containerName, string blobName, CancellationToken cancellationToken = default)
		{
			var containerClient = await GetContainerClientAsync(
			containerName, ensureExists: false, cancellationToken);
			var blobClient = containerClient.GetBlobClient(blobName);

			return await blobClient.ExistsAsync(cancellationToken);
		}

		public async Task<BlobContainerClient> GetContainerClientAsync(
		string containerName,
		bool ensureExists = true,
		CancellationToken cancellationToken = default)
		{
			var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);

			if (ensureExists)
			{
				await containerClient.CreateIfNotExistsAsync(
					PublicAccessType.None,
					cancellationToken: cancellationToken);
			}

			return containerClient;
		}

		public async IAsyncEnumerable<BlobItem> ListBlobsAsync(
		string containerName,
		string prefix = null,
		[EnumeratorCancellation] CancellationToken cancellationToken = default)
		{
			var containerClient = await GetContainerClientAsync(
				containerName, ensureExists: false, cancellationToken);

			if (!await containerClient.ExistsAsync(cancellationToken))
			{
				yield break;
			}

			await foreach (var blobItem in containerClient.GetBlobsAsync(cancellationToken: cancellationToken))
			{
				yield return blobItem;
			}
		}
	}
}
