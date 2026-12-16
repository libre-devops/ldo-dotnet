using LibreDevOps.Ldo.Core.Secrets;

namespace LibreDevOps.Ldo.Core.Tests.Secrets;

[TestClass]
public sealed class MemorySecretStoreTests
{
    [TestMethod]
    public void A_secret_is_kept_replaced_and_forgotten()
    {
        MemorySecretStore store = new();

        Assert.IsNull(store.Read("a"));
        store.Write("a", "someone", "one");
        store.Write("a", "someone", "two");
        Assert.AreEqual("two", store.Read("a"));
        store.Delete("a");
        store.Delete("a");
        Assert.IsNull(store.Read("a"));
    }
}
