namespace OticaSaas.Application.Common;

public interface ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<TResult> Handle(TCommand command, CancellationToken cancellationToken);
}

public interface ICommandHandler<TCommand> : ICommandHandler<TCommand, Result>
    where TCommand : ICommand
{
}
