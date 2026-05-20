using Grpc.Core;
using Platform.BuildingBlocks.Responses;

namespace Platform.Identity.API.Infrastructure.Integrations;

public static class GrpcIntegrationExecutor
{
    public static async Task<IntegrationResult<TValue>> ExecuteAsync<TResponse, TValue>(
        string integrationName,
        Func<CancellationToken, Task<TResponse>> operation,
        Func<TResponse, IntegrationResult<TValue>> mapResponse,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await operation(cancellationToken);
            return mapResponse(response);
        }
        catch (Exception ex)
        {
            if (ex is RpcException rpcException)
            {
                return rpcException.StatusCode switch
                {
                    StatusCode.Unavailable => IntegrationResult<TValue>.Failure(IntegrationErrorType.Unavailable, $"{integrationName} service is unavailable."),
                    StatusCode.Unauthenticated or StatusCode.PermissionDenied => IntegrationResult<TValue>.Failure(IntegrationErrorType.Unauthorized, $"{integrationName} service rejected the request."),
                    _ => IntegrationResult<TValue>.Failure(IntegrationErrorType.Unknown, $"{integrationName} integration failed.")
                };
            }

            return IntegrationResult<TValue>.Failure(IntegrationErrorType.Unknown, $"{integrationName} integration failed.");
        }
    }
}
