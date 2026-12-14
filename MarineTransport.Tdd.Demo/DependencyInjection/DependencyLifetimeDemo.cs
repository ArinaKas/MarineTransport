
namespace MarineTransport.Tdd.Demo.DependencyInjection;

// Сервис с жизненным циклом Transient.
public class TransientProbe
{
    public Guid InstanceId { get; } = Guid.NewGuid();
}

// Сервис с жизненным циклом Scoped.
public class ScopedProbe
{
    public Guid InstanceId { get; } = Guid.NewGuid();
}

// Сервис с жизненным циклом Singleton.
public class SingletonProbe
{
    public Guid InstanceId { get; } = Guid.NewGuid();
}

// Сервис, демонстрирующий освобождение ресурсов.
public class DisposableProbe : IDisposable
{
    public bool IsDisposed { get; private set; }

    public void Dispose()
    {
        IsDisposed = true;

        Console.WriteLine(
            "DisposableProbe: ресурсы освобождены."
        );
    }
}
