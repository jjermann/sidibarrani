namespace Sidibarrani.Application.Base;

public abstract class HandlerWithoutInput<TOutput> {
    public abstract TOutput Handle();
}