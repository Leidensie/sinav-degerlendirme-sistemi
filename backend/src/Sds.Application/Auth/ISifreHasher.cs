namespace Sds.Application.Auth;

public interface ISifreHasher
{
    string Hashle(string sifre);

    bool Dogrula(string hash, string sifre);
}
