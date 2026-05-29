using Microsoft.Extensions.DependencyInjection;
using OticaSaas.Application.Common;

namespace OticaSaas.Application.Common;

public class CommandDispatcher(IServiceProvider serviceProvider) : ICommandDispatcher
{
    public async Task<TResult> DispatchAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default) where TCommand : ICommand<TResult>
    {
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(typeof(TCommand), typeof(TResult));
        var handler = serviceProvider.GetService(handlerType);

        if (handler == null)
            throw new InvalidOperationException($"Handler não encontrado para o comando {typeof(TCommand).Name}");

        var method = handlerType.GetMethod(nameof(ICommandHandler<TCommand, TResult>.Handle));
        if (method == null)
            throw new InvalidOperationException($"Método Handle não encontrado no handler {handlerType.Name}");

        var result = (Task<TResult>)method.Invoke(handler, new object[] { command, cancellationToken })!;
        return await result;
    }
}
