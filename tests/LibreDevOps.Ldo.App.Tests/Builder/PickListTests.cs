using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.Core.Errors;
using LibreDevOps.Ldo.MicrosoftCloud.Words;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class PickListTests
{
    [TestMethod]
    public async Task A_list_is_read_once_for_every_step_that_wants_it_and_again_on_refresh()
    {
        int reads = 0;
        int told = 0;
        PickList list = new(_ =>
        {
            reads++;
            return Task.FromResult(new PickRead([new PickOption("SOC", "SOC", "Security Operations")]));
        });
        list.Read += (_, _) => told++;

        await list.WantAsync();
        await list.WantAsync();

        Assert.AreEqual((1, 1, true, "SOC"), (reads, told, list.IsRead, list.Options.Single().Value));
        Assert.AreEqual((string.Empty, false), (list.StatusText, list.HasStatus));

        await list.RefreshCommand.ExecuteAsync(null);

        Assert.AreEqual((2, 2), (reads, told));
        Assert.HasCount(1, list.Options);
    }

    [TestMethod]
    public async Task While_it_is_read_it_says_so_and_cannot_be_read_again()
    {
        TaskCompletionSource<PickRead> answer = new();
        PickList list = new(_ => answer.Task);

        Task reading = list.WantAsync();

        Assert.AreEqual((true, "Loading...", false), (list.IsLoading, list.StatusText, list.RefreshCommand.CanExecute(null)));
        answer.SetResult(new PickRead([]));
        await reading;
        Assert.AreEqual((false, string.Empty, true), (list.IsLoading, list.StatusText, list.RefreshCommand.CanExecute(null)));
    }

    [TestMethod]
    public async Task A_list_that_cannot_be_read_says_why_and_one_read_in_part_says_what_is_missing()
    {
        PickList refused = new(_ => throw new ApiException(CloudTexts.HuntingEmpty.With()) { Api = "Microsoft Graph", Status = 403 });

        await refused.WantAsync();

        Assert.IsFalse(refused.IsRead);
        Assert.IsTrue(refused.StatusText.StartsWith("Couldn't load the list: ", StringComparison.Ordinal), refused.StatusText);

        PickList part = new(_ => Task.FromResult(new PickRead([new PickOption("x", "x", string.Empty)], "Couldn't load Azure roles: denied.")));

        await part.WantAsync();

        Assert.AreEqual((true, "Couldn't load Azure roles: denied.", true), (part.IsRead, part.ProblemText, part.HasStatus));
    }
}
