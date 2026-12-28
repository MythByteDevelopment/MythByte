namespace MythByte.Application.Accounts;

public interface ILoginLockout
{
    bool TryStart(string login);
    bool Fail(string login);
    void Reset(string login);
}
