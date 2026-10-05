using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Common;

namespace OticaSaas.Infrastructure.Security;

public class S3StorageProvider : IBackupStorageProvider
{
    private readonly IConfiguration _configuration;
    private readonly string _bucketName;
    private readonly AmazonS3Client _s3Client;

    public string ProviderName => "s3";

    public S3StorageProvider(IConfiguration configuration)
    {
        _configuration = configuration;
        _bucketName = Environment.GetEnvironmentVariable("AWS_S3_BUCKET_NAME") 
            ?? _configuration["Backup:S3:BucketName"] 
            ?? "oticasaas-backups";

        var accessKey = Environment.GetEnvironmentVariable("AWS_ACCESS_KEY_ID") ?? _configuration["Backup:S3:AccessKey"];
        var secretKey = Environment.GetEnvironmentVariable("AWS_SECRET_ACCESS_KEY") ?? _configuration["Backup:S3:SecretKey"];
        var serviceUrl = Environment.GetEnvironmentVariable("AWS_S3_SERVICE_URL") ?? _configuration["Backup:S3:ServiceUrl"];
        var regionName = Environment.GetEnvironmentVariable("AWS_S3_REGION") ?? _configuration["Backup:S3:Region"] ?? "us-east-1";

        var config = new AmazonS3Config();
        if (!string.IsNullOrEmpty(serviceUrl))
        {
            config.ServiceURL = serviceUrl;
            config.ForcePathStyle = true;
        }
        else
        {
            config.RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(regionName);
        }

        if (!string.IsNullOrEmpty(accessKey) && !string.IsNullOrEmpty(secretKey))
        {
            _s3Client = new AmazonS3Client(accessKey, secretKey, config);
        }
        else
        {
            _s3Client = new AmazonS3Client("placeholder", "placeholder", config);
        }
    }

    public async Task UploadAsync(string fileName, Stream contentStream, CancellationToken cancellationToken)
    {
        var request = new PutObjectRequest
        {
            BucketName = _bucketName,
            Key = fileName,
            InputStream = contentStream
        };
        await _s3Client.PutObjectAsync(request, cancellationToken);
    }

    public async Task<Stream> DownloadAsync(string fileName, CancellationToken cancellationToken)
    {
        var request = new GetObjectRequest
        {
            BucketName = _bucketName,
            Key = fileName
        };
        var response = await _s3Client.GetObjectAsync(request, cancellationToken);
        return response.ResponseStream;
    }

    public async Task DeleteAsync(string fileName, CancellationToken cancellationToken)
    {
        var request = new DeleteObjectRequest
        {
            BucketName = _bucketName,
            Key = fileName
        };
        await _s3Client.DeleteObjectAsync(request, cancellationToken);
    }

    public async Task<IEnumerable<string>> ListAsync(CancellationToken cancellationToken)
    {
        try
        {
            var request = new ListObjectsV2Request
            {
                BucketName = _bucketName
            };
            var response = await _s3Client.ListObjectsV2Async(request, cancellationToken);
            return response.S3Objects.Select(o => o.Key);
        }
        catch
        {
            return Enumerable.Empty<string>();
        }
    }
}
