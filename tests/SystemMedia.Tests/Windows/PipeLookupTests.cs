using System.IO.Pipes;
using NUnit.Framework;
using SystemMedia.Players;

namespace SystemMedia.Tests.Windows;

[TestFixture]
public sealed class PipeLookupTests
{
	[Test]
	public void An_open_pipe_is_found_by_its_exact_name_and_by_a_pattern()
	{
		var name = "sm-test-" + Guid.NewGuid().ToString("N");
		using var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);

		Assert.That(LocalSockets.Find([name.ToUpperInvariant()]), Is.EqualTo(new[] { name.ToUpperInvariant() }));
		Assert.That(LocalSockets.Find([@"\\.\pipe\" + name]), Is.EqualTo(new[] { name }));
		Assert.That(LocalSockets.Find([name[..^4] + "*"]), Is.EqualTo(new[] { name }));
	}

	[Test]
	public void A_pipe_named_like_a_path_is_found_by_a_pattern_for_its_last_segment()
	{
		var id = Guid.NewGuid().ToString("N");
		var name = $@"C:\Users\someone\AppData\Local\Temp\sm-test-mpv-{id}";
		using var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);

		Assert.That(LocalSockets.Find(["sm-test-mpv-" + id[..8] + "*"]), Is.EqualTo(new[] { name }));
		Assert.That(LocalSockets.Find(["sm-test-mpv-" + id]), Is.Empty);
	}
}
