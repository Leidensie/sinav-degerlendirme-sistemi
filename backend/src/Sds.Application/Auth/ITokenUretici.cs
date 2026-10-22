using Sds.Domain.Kullanicilar;

namespace Sds.Application.Auth;

public record TokenBilgisi(string Token, DateTimeOffset BitisZamani);

public interface ITokenUretici
{
    TokenBilgisi Uret(Kullanici kullanici);
}
