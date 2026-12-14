using MatchArenaApp.Main;
using MatchArenaApp.Services;
using MatchArenaApp.Dao;
using MatchArenaApp.Entity;

namespace MatchArena.Tests.Main;

[TestFixture]
public sealed class IdSelectionPromptTests
{
    private static DataRow Row(int id, string name) => new(id.ToString(), new Dictionary<string, string> { ["Username"] = name, ["Region"] = "Asia" }, false);

    [Test]
    public void DisplaysRecordsBeforeAskingAndReturnsListedId()
    {
        var writer = new StringWriter();
        var picker = new IdSelectionPrompt(new StringReader("2\n"), writer);
        Assert.That(picker.SelectRecords([Row(2, "Nora")], "Player ID"), Is.EqualTo("2"));
        string text = writer.ToString();
        Assert.That(text.IndexOf("Nora", StringComparison.Ordinal), Is.LessThan(text.IndexOf("Player ID", StringComparison.Ordinal)));
    }

    [Test]
    public void RejectsUnknownIdThenAcceptsListedId()
    {
        var writer = new StringWriter();
        var picker = new IdSelectionPrompt(new StringReader("9\n2\n"), writer);
        Assert.That(picker.SelectRecords([Row(2, "Nora")], "Player ID"), Is.EqualTo("2"));
        Assert.That(writer.ToString(), Does.Contain("not in the displayed list"));
    }

    [Test]
    public void CancelReturnsNoIdAndEmptyRecordsDoNotPrompt()
    {
        var writer = new StringWriter();
        Assert.That(new IdSelectionPrompt(new StringReader("0\n"), writer).SelectRecords([Row(1, "A")], "ID"), Is.Null);
        var emptyWriter = new StringWriter();
        Assert.That(new IdSelectionPrompt(new StringReader(""), emptyWriter).SelectRecords([], "ID"), Is.Null);
        Assert.That(emptyWriter.ToString(), Does.Contain("No valid records"));
        Assert.That(emptyWriter.ToString(), Does.Not.Contain("Enter"));
    }

    [Test]
    public void PagesAndSearchFilterRecords()
    {
        var records = Enumerable.Range(1, 21).Select(i => Row(i, i == 21 ? "Needle" : $"Player{i}")).ToArray();
        var writer = new StringWriter();
        var picker = new IdSelectionPrompt(new StringReader("N\n21\nS\nNeedle\n21\n"), writer);
        Assert.That(picker.SelectRecords(records, "ID"), Is.EqualTo("21"));
        Assert.That(writer.ToString(), Does.Contain("Page 2 of 2"));
        Assert.That(writer.ToString(), Does.Contain("Needle"));
    }

    [Test]
    public void DequeuePickerRecordsContainOnlyWaitingQueueEntries()
    {
        var service = new InMemoryMatchArenaService();
        service.AddPlayer(new Player(1, "Alpha", "Asia", 1000, "Active", DateTime.UtcNow));
        service.AddPlayer(new Player(2, "Bravo", "Asia", 1100, "Active", DateTime.UtcNow));
        long waiting = service.EnqueuePlayer(1, "Asia");
        long dequeued = service.EnqueuePlayer(2, "Asia");
        service.DequeuePlayer(dequeued);
        Assert.That(service.GetSelectableRecords(IdSelectionKind.WaitingQueueEntry).Select(row => row.Key), Is.EqualTo(new[] { waiting.ToString() }));
    }

    [Test]
    public void BanAndUnbanPickersRespectCurrentPlayerStatus()
    {
        var service = new InMemoryMatchArenaService();
        service.AddPlayer(new Player(1, "ActiveOne", "Asia", 1000, "Active", DateTime.UtcNow));
        service.AddPlayer(new Player(2, "BannedOne", "Asia", 900, "Banned", DateTime.UtcNow));
        Assert.That(service.GetSelectableRecords(IdSelectionKind.BannablePlayer).Select(row => row.Key), Does.Contain("1").And.Not.Contain("2"));
        Assert.That(service.GetSelectableRecords(IdSelectionKind.BannedPlayer).Select(row => row.Key), Is.EqualTo(new[] { "2" }));
    }
}
