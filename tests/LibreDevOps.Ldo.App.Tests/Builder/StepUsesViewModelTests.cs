using LibreDevOps.Ldo.App.Builder;
using LibreDevOps.Ldo.App.Runs;
using LibreDevOps.Ldo.App.Words;
using LibreDevOps.Ldo.Core.Words;

namespace LibreDevOps.Ldo.App.Tests.Builder;

[TestClass]
public sealed class StepUsesViewModelTests
{
    // The steps before a pivot: an alerts check, a hunt and a PIM read, which lists no rows.
    private static readonly (string Id, int Number, string Title, string Kind)[] Before =
    [
        ("alerts", 1, "Check alerts", "alerts"),
        ("seen", 2, "Seen", "hunt"),
        ("roles", 3, "List PIM roles", "pim-read"),
    ];

    [TestMethod]
    public void It_offers_each_step_before_it_that_lists_rows_the_latest_first_chosen_and_names_the_list_after_the_column()
    {
        StepUsesViewModel row = new(null, "Tip");
        row.Offer(Before);

        Assert.AreEqual(("1. Check alerts|2. Seen", "seen", true, true), (string.Join('|', row.UseSteps.Choices.Select(choice => choice.Text)), row.UseSteps.Value, row.TypesColumn, row.ShowsUses));
        Assert.IsNull(row.UseColumns, "A hunt's columns are its query's, so the column is typed.");

        row.UseColumnTyped = "Account Name";
        Assert.AreEqual("seen_Account_Name", row.UseName);

        row.UseSteps.ChooseCommand.Execute(row.UseSteps.Choices[0]);
        Assert.AreEqual(("Id", "alerts_Id", false), (row.UseColumns!.Value, row.UseName, row.TypesColumn));
        row.UseColumns.ChooseCommand.Execute(row.UseColumns.Choices.Single(choice => choice.Value == "Device"));
        Assert.AreEqual("alerts_Device", row.UseName);
        Assert.AreEqual("Tip", row.Tip);
    }

    [TestMethod]
    public void A_column_added_is_written_as_a_hunts_is_and_its_step_is_told()
    {
        StepUsesViewModel row = new(null, "Tip");
        row.Offer(Before);
        int told = 0;
        row.Changed += (_, _) => told++;
        row.UseSteps.ChooseCommand.Execute(row.UseSteps.Choices[0]);
        row.UseColumns!.ChooseCommand.Execute(row.UseColumns.Choices.Single(choice => choice.Value == "Device"));

        row.AddUseCommand.Execute(null);

        Assert.AreEqual(new HuntUse("alerts", "Device", "alerts_Device"), row.Value!.Single());
        Assert.AreEqual(("alerts_Device: Device column from 1. Check alerts", 1), (row.Uses.Single().Text, told));

        row.RemoveUseCommand.Execute(row.Uses.Single());
        row.RemoveUseCommand.Execute(null);

        Assert.AreEqual((null, 2), (row.Value, told));
    }

    // A pivot's list is named in its facts as it runs, beside what the runbook asks for: one name, once.
    [TestMethod]
    public void A_name_it_cant_take_disables_add_and_says_why()
    {
        StepUsesViewModel row = new(null, "Tip");
        row.Offer(Before);
        row.UseSteps.ChooseCommand.Execute(row.UseSteps.Choices[0]);
        row.Ask(["alerts_Id"]);

        Assert.AreEqual((AppTexts.BuilderNameTaken.Format(new TextValue("name", "alerts_Id")), false), (row.UseProblem, row.AddUseCommand.CanExecute(null)));

        row.UseName = "where";
        Assert.AreEqual((AppTexts.BuilderNameShape.Format(), true), (row.UseProblem, row.HasUseProblem));

        row.UseName = "ids";
        row.AddUseCommand.Execute(null);
        row.UseName = "ids";
        Assert.AreEqual(AppTexts.BuilderNameTaken.Format(new TextValue("name", "ids")), row.UseProblem);

        row.UseSteps.ChooseCommand.Execute(row.UseSteps.Choices[1]);
        row.UseColumnTyped = new string('c', 129);
        Assert.AreEqual(AppTexts.BuilderUseColumnLong.Format(new TextValue("count", 128)), row.UseProblem);
    }

    [TestMethod]
    public void It_takes_five_columns_at_most()
    {
        StepUsesViewModel row = new([.. Enumerable.Range(1, 5).Select(number => new HuntUse("alerts", "Id", $"ids{number}"))], "Tip");
        row.Offer(Before);

        Assert.AreEqual((AppTexts.BuilderUseFullStep.Format(new TextValue("count", 5)), false), (row.UseProblem, row.AddUseCommand.CanExecute(null)));
    }

    // A column of a step that was moved after it, or removed, can't be read: the card says so until it is removed.
    [TestMethod]
    public void A_column_of_a_step_no_longer_before_it_strays_and_shows_until_removed()
    {
        StepUsesViewModel row = new([new HuntUse("gone", "Device", "gone_Device")], "Tip");
        row.Offer([]);

        Assert.AreEqual((true, true, false), (row.Strays, row.ShowsUses, row.CanChooseUse));
        Assert.AreEqual(("gone_Device: Device column from gone", string.Empty), (row.Uses.Single().Text, row.UseProblem));

        row.Offer([("gone", 4, "Check alerts", "alerts")]);
        Assert.AreEqual((false, "gone_Device: Device column from 4. Check alerts"), (row.Strays, row.Uses.Single().Text));

        row.Offer([]);
        row.RemoveUseCommand.Execute(row.Uses.Single());
        Assert.AreEqual((false, false), (row.Strays, row.ShowsUses));
    }

    [TestMethod]
    public void It_needs_its_names_and_steps()
    {
        StepUsesViewModel row = new(null, "Tip");

        Assert.ThrowsExactly<ArgumentNullException>(() => row.Ask(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => row.Offer(null!));
    }
}
