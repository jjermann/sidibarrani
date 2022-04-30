namespace Sidibarrani.Application.Base;

public abstract class HandlerWithInput<TInput, TOutput> {
    public abstract TOutput Handle(TInput input);
}