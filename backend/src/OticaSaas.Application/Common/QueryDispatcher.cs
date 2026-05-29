using Microsoft.Extensions.DependencyInjection;
using OticaSaas.Application.Common;

namespace OticaSaas.Application.Common;

public class QueryDispatcher(IServiceProvider serviceProvider) : IQueryDispatcher
{
    public async Task<TResult> DispatchAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default) where TQuery : IQuery<TResult>
    {
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(typeof(TQuery), typeof(TResult));
        var handler = serviceProvider.GetService(handlerType);

        if (handler == null)
            throw new InvalidOperationException($"Handler não encontrado para a query {typeof(TQuery).Name}");

        var method = handlerType.GetMethod(nameof(IQueryHandler<TQuery, TResult>.Handle));
        if (method == null)
            throw new InvalidOperationException($"Método Handle não encontrado no handler {handlerType.Name}");

        var result = (Task<TResult>)method.Invoke(handler, new object[] { query, cancellationToken })!;
        return await result;
    }
}
