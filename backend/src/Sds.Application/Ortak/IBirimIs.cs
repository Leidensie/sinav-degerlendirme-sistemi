namespace Sds.Application.Ortak;

/// <summary>Depolarda yapılan değişiklikleri tek işlemde kalıcılaştırır.</summary>
public interface IBirimIs
{
    Task KaydetAsync(CancellationToken ct = default);
}
