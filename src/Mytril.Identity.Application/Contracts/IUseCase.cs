namespace Mytril.Identity.Application.Contracts;

public interface IUseCase<TCommand, TResult>
{
    Task<TResult> ExecuteAsync(TCommand command, CancellationToken ct = default);
}

public interface IUseCase<TCommand>
{
    Task ExecuteAsync(TCommand command, CancellationToken ct = default);
}
